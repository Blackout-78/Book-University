using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace BookUniversity;

// EPUB reading and the library type chips. Uses the same reader page as PDFs.
public partial class MobileView
{
    private BookKind _kind = BookKind.Pdf;
    private EpubBook? _epub;
    private ScrollViewer _epubScroll = null!;
    private StackPanel _epubPanel = null!;
    private Control _invertRow = null!, _epubSheetRows = null!, _zoomIcon = null!, _chaptersIcon = null!;
    private TextBlock _zoomLabel = null!, _sizeValue = null!;
    private Button _sizeMinus = null!, _sizePlus = null!, _fontSerif = null!, _fontSans = null!;
    private Button _chipTypeAll = null!, _chipTypePdf = null!, _chipTypeEpub = null!, _chipTypeAudio = null!;
    private TextBlock _continueType = null!;
    private int _typeFilter; // 0 All, 1 PDF, 2 EPUB, 3 Audio
    private Control _topBar = null!;
    private Button _topSearch = null!, _filterButton = null!;
    private TextBlock _filterLabel = null!;
    private Border[] _tabLines = null!;
    private DateTime _epubSaved = DateTime.MinValue;

    private void InitBooks()
    {
        _topBar = this.FindControl<Control>("TopBar")!;
        _topSearch = this.FindControl<Button>("TopSearch")!;
        _filterButton = this.FindControl<Button>("FilterButton")!;
        _filterLabel = this.FindControl<TextBlock>("FilterLabel")!;
        _tabLines = new[] { this.FindControl<Border>("TabLibraryLine")!, this.FindControl<Border>("TabBookmarksLine")!, this.FindControl<Border>("TabSettingsLine")! };
        _topSearch.Click += (_, _) =>
        {
            _libSearch.IsVisible = !_libSearch.IsVisible;
            if (_libSearch.IsVisible) _libSearch.Focus(); else _libSearch.Text = "";
        };
        _chipTypeAll = this.FindControl<Button>("ChipTypeAll")!;
        _chipTypePdf = this.FindControl<Button>("ChipTypePdf")!;
        _chipTypeEpub = this.FindControl<Button>("ChipTypeEpub")!;
        _chipTypeAudio = this.FindControl<Button>("ChipTypeAudio")!;
        _continueType = this.FindControl<TextBlock>("ContinueType")!;
        _chipTypeAll.Click += (_, _) => SetTypeFilter(0);
        _chipTypePdf.Click += (_, _) => SetTypeFilter(1);
        _chipTypeEpub.Click += (_, _) => SetTypeFilter(2);
        _chipTypeAudio.Click += (_, _) => SetTypeFilter(3);

        _epubScroll = this.FindControl<ScrollViewer>("EpubScroll")!;
        _epubPanel = this.FindControl<StackPanel>("EpubPanel")!;
        _invertRow = this.FindControl<Control>("InvertRow")!;
        _epubSheetRows = this.FindControl<Control>("EpubSheetRows")!;
        _zoomIcon = this.FindControl<Control>("ZoomIcon")!;
        _chaptersIcon = this.FindControl<Control>("ChaptersIcon")!;
        _zoomLabel = this.FindControl<TextBlock>("ZoomLabel")!;
        _sizeValue = this.FindControl<TextBlock>("SizeValue")!;
        _sizeMinus = this.FindControl<Button>("SizeMinus")!;
        _sizePlus = this.FindControl<Button>("SizePlus")!;
        _fontSerif = this.FindControl<Button>("FontSerif")!;
        _fontSans = this.FindControl<Button>("FontSans")!;
        _sizeMinus.Click += async (_, _) => await ChangeEpubTextAsync(size: _settings.EpubFontSize - 2);
        _sizePlus.Click += async (_, _) => await ChangeEpubTextAsync(size: _settings.EpubFontSize + 2);
        _fontSerif.Click += async (_, _) => await ChangeEpubTextAsync(serif: true);
        _fontSans.Click += async (_, _) => await ChangeEpubTextAsync(serif: false);
        _epubScroll.ScrollChanged += (_, _) =>
        {
            if (_epub == null || _entry == null) return;
            _entry.ScrollFraction = EpubFraction();
            if ((DateTime.UtcNow - _epubSaved).TotalSeconds < 3) return;
            _epubSaved = DateTime.UtcNow;
            _store.Touch(_entry);
            UpdateLabels();
        };
        _epubScroll.Tapped += async (_, e) =>
        {
            if (_epub == null || HighlightTap(e)) return;
            var z = _settings.TapEdges ? PageNav.EdgeZone(e.GetPosition(_epubScroll).X, _epubScroll.Bounds.Width) : 0;
            if (z != 0) await EpubTurnAsync(z); else SetChrome(!_chrome);
        };
        InitAudio();
        InitHighlights();
    }

    private void SetTypeFilter(int f)
    {
        _typeFilter = f;
        RefreshLibrary();
    }

    // Show the controls that fit the open book: PDF (page image, zoom) or EPUB (text, chapters).
    private void ApplyReaderKind()
    {
        var epub = _kind == BookKind.Epub;
        _scroll.IsVisible = !epub;
        _epubScroll.IsVisible = epub;
        _lock.IsVisible = !epub;
        _zoomIcon.IsVisible = !epub;
        _chaptersIcon.IsVisible = epub;
        _zoomLabel.Text = epub ? "Chapters" : "Zoom";
        _invertRow.IsVisible = !epub;
        _epubSheetRows.IsVisible = epub;
        _zoomPanel.IsVisible = false;
        HideHighlightUi();
    }

    private async Task OpenEpubAsync(LibraryEntry entry, int? startChapter)
    {
        try
        {
            var path = _store.PathOf(entry);
            var book = await Task.Run(() => { using var s = File.OpenRead(path); return EpubBook.Open(s); });
            _pdf = null;
            _epub = book;
            _kind = BookKind.Epub;
            _entry = entry;
            _key = entry.Id;
            _pageCount = book.Chapters.Count;
            _page = Math.Clamp(startChapter ?? entry.LastPage, 0, _pageCount - 1);
            var frac = startChapter == null && _page == entry.LastPage ? entry.ScrollFraction : 0;
            _titleText.Text = entry.Title;
            _resultPages = new List<int>();
            _resultsList.ItemsSource = new List<string>();
            _searchPanel.IsVisible = false;
            entry.ScrollFraction = frac;
            _store.MarkOpened(entry, _page);
            ApplyReaderKind();
            RefreshSheet();
            ShowTab(_readerRoot);
            await RenderEpubChapterAsync(frac);
        }
        catch (Exception ex)
        {
            ShowTab(_libraryRoot);
            _libStatus.Text = "Could not open this EPUB: " + ex.Message;
        }
    }

    private double EpubFraction()
    {
        var max = _epubScroll.Extent.Height - _epubScroll.Viewport.Height;
        return max <= 0 ? 0 : Math.Clamp(_epubScroll.Offset.Y / max, 0, 1);
    }

    private void BuildEpubContent()
    {
        if (_epub == null) return;
        var p = Palettes.For(_settings.Theme);
        var fg = Brush(p.Tx);
        double size = _settings.EpubFontSize;
        var font = _settings.EpubSerif ? new FontFamily("Noto Serif") : null;
        DropSelection();
        _epubPanel.Children.Clear();
        var bi = 0;
        foreach (var b in _epub.Chapters[_page].Blocks)
        {
            var tb = new TextBlock
            {
                Text = b.Text,
                Foreground = fg,
                TextWrapping = TextWrapping.Wrap,
                FontSize = b.Heading ? size * 1.35 : size,
                LineHeight = b.Heading ? size * 1.7 : size * 1.6,
                FontWeight = b.Heading ? FontWeight.SemiBold : FontWeight.Normal,
                Margin = b.Heading ? new Thickness(0, 12, 0, 4) : new Thickness(0)
            };
            if (font != null) tb.FontFamily = font;
            DecorateBlock(tb, bi++, b.Text);
            _epubPanel.Children.Add(tb);
        }
    }

    // frac: 0 = top of the chapter, 1 = bottom.
    private async Task RenderEpubChapterAsync(double frac = 0)
    {
        if (_epub == null) return;
        BuildEpubContent();
        UpdateLabels();
        await Task.Delay(80);
        var max = _epubScroll.Extent.Height - _epubScroll.Viewport.Height;
        _epubScroll.Offset = new Vector(0, frac * Math.Max(0, max));
    }

    // One screen at a time; past the end of a chapter, go to the next one.
    private async Task EpubTurnAsync(int dir)
    {
        if (_epub == null) return;
        var vp = _epubScroll.Viewport.Height;
        var off = _epubScroll.Offset.Y;
        var max = _epubScroll.Extent.Height - vp;
        if (dir > 0)
        {
            if (off < max - 4) { _epubScroll.Offset = new Vector(0, Math.Min(max, off + vp * 0.9)); return; }
            await GoToAsync(_page + 1);
        }
        else
        {
            if (off > 4) { _epubScroll.Offset = new Vector(0, Math.Max(0, off - vp * 0.9)); return; }
            await GoToAsync(_page - 1, fromEnd: true);
        }
    }

    private async Task ChangeEpubTextAsync(int? size = null, bool? serif = null)
    {
        if (size != null) _settings.EpubFontSize = size.Value;
        if (serif != null) _settings.EpubSerif = serif.Value;
        _settings.Save();
        RefreshSettingsUi();
        if (_epub != null) await RenderEpubChapterAsync(EpubFraction());
    }

    private void ShowEpubChapters()
    {
        if (_epub == null) return;
        _resultPages = Enumerable.Range(0, _epub.Chapters.Count).ToList();
        _resultsList.ItemsSource = _epub.Chapters.Select((c, i) => $"{i + 1} · {c.Title}").ToList();
        _searchPanel.IsVisible = !_searchPanel.IsVisible;
    }

    private void SearchEpub(string query)
    {
        if (_epub == null) return;
        var pages = new List<int>();
        var lines = new List<string>();
        for (var i = 0; i < _epub.Chapters.Count; i++)
        {
            foreach (var b in _epub.Chapters[i].Blocks)
            {
                var at = b.Text.IndexOf(query, StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                var from = Math.Max(0, at - 30);
                var snip = b.Text.Substring(from, Math.Min(b.Text.Length - from, query.Length + 70));
                pages.Add(i);
                lines.Add($"{_epub.Chapters[i].Title}: {snip}");
                break;
            }
        }
        _resultPages = pages;
        _resultsList.ItemsSource = lines.Count == 0 ? new List<string> { "No matches for \"" + query + "\"." } : lines;
    }
}
