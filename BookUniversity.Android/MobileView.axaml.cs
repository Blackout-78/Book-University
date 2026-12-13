using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Styling;
using Avalonia.VisualTree;
using PDFtoImage;
using SkiaSharp;

namespace BookUniversity;

internal sealed record LibraryRow(string Id, string Title, string Subtitle, double Percent, string PctText, Bitmap? Cover, bool NoCover, IBrush Tint, string TypeLabel);

public partial class MobileView : UserControl
{
    private const string ReleasesUrl = "https://github.com/Blackout-78/book-university/releases";
    private static IBrush Active = new SolidColorBrush(Color.Parse("#F2F2F2"));
    private static IBrush Idle = new SolidColorBrush(Color.Parse("#9A9A9A"));
    private static IBrush Brush(string hex) => new SolidColorBrush(Color.Parse(hex));

    private readonly LibraryStore _store = new();
    private readonly BookmarkStore _bookmarks = new();
    private readonly ReaderSettings _settings = ReaderSettings.Default();
    private LibraryEntry? _entry;
    private byte[]? _pdf;
    private string _key = "";
    private int _page;
    private int _pageCount;
    private int _zoom = 100;
    private List<int> _resultPages = new();
    private List<(string Id, int Page)> _allBookmarks = new();
    private int _added, _duplicates, _failed;

    private readonly Control _libraryRoot, _bookmarksRoot, _settingsRoot, _readerRoot, _navBar;
    private readonly Control _zoomPanel, _searchPanel;
    private readonly Button _tabLibrary, _tabBookmarks, _tabSettings, _bookmarkButton;
    private readonly TextBox _zoomBox, _searchBox, _libSearch;
    private readonly TextBlock _pageText, _pageNum, _pageTotal, _bookmarkLabel, _statusText, _titleText, _libStatus, _bookmarksEmpty;
    private readonly Image _image;
    private readonly ScrollViewer _scroll;
    private readonly Border _pinchBadge;
    private readonly TextBlock _pinchText;
    private int _pinchBase, _pinchZoom;
    private readonly ToggleButton _lock, _invert, _keepOn;
    private readonly Slider _slider, _brightness;
    private readonly Control _displaySheet, _sheetScrim;
    private readonly Border _dim;
    private readonly Button _themeNight, _themeLight, _displayButton;
    private readonly Button _prevArrow, _nextArrow, _pillPrev, _pillNext, _sliderPrev, _sliderNext, _setNight, _setLight, _historyToggle;
    private readonly Button[] _arrowBtns = new Button[5], _sizeBtns = new Button[3];
    private readonly ToggleButton _tapEdges, _volKeys, _setKeepOn;
    private readonly Control _pill;
    private readonly TextBlock _pillText, _historyText;
    private readonly ListBox _resultsList, _allBookmarksList;
    private readonly ItemsControl _libList;
    private readonly Button _continueCard, _chipAll, _chipReading, _chipFinished, _chipUnread;
    private readonly TextBlock _continueTitle, _continueSub, _continuePct;
    private readonly ProgressBar _continueBar;
    private readonly Image _continueCover;
    private string? _continueId;
    private int _filter; // 0 All, 1 Reading, 2 Finished, 3 Unread
    private readonly HashSet<string> _thumbTried = new();
    private static readonly IBrush[] Tints =
    {
        new SolidColorBrush(Color.Parse("#1F2C52")), new SolidColorBrush(Color.Parse("#2A2146")),
        new SolidColorBrush(Color.Parse("#17353A")), new SolidColorBrush(Color.Parse("#3A2A1C")),
        new SolidColorBrush(Color.Parse("#1F3A24")), new SolidColorBrush(Color.Parse("#3A1F2A"))
    };

    public MobileView()
    {
        AvaloniaXamlLoader.Load(this);
        _libraryRoot = this.FindControl<Control>("LibraryRoot")!;
        _bookmarksRoot = this.FindControl<Control>("BookmarksRoot")!;
        _settingsRoot = this.FindControl<Control>("SettingsRoot")!;
        _readerRoot = this.FindControl<Control>("ReaderRoot")!;
        _navBar = this.FindControl<Control>("NavBar")!;
        _zoomPanel = this.FindControl<Control>("ZoomPanel")!;
        _searchPanel = this.FindControl<Control>("SearchPanel")!;
        _tabLibrary = this.FindControl<Button>("TabLibrary")!;
        _tabBookmarks = this.FindControl<Button>("TabBookmarks")!;
        _tabSettings = this.FindControl<Button>("TabSettings")!;
        _bookmarkButton = this.FindControl<Button>("BookmarkButton")!;
        _zoomBox = this.FindControl<TextBox>("ZoomBox")!;
        _searchBox = this.FindControl<TextBox>("SearchBox")!;
        _libSearch = this.FindControl<TextBox>("LibSearchBox")!;
        _pageText = this.FindControl<TextBlock>("PageText")!;
        _pageNum = this.FindControl<TextBlock>("PageNum")!;
        _pageTotal = this.FindControl<TextBlock>("PageTotal")!;
        _bookmarkLabel = this.FindControl<TextBlock>("BookmarkLabel")!;
        _statusText = this.FindControl<TextBlock>("StatusText")!;
        _titleText = this.FindControl<TextBlock>("TitleText")!;
        _libStatus = this.FindControl<TextBlock>("LibStatus")!;
        _bookmarksEmpty = this.FindControl<TextBlock>("BookmarksEmpty")!;
        _image = this.FindControl<Image>("PageImage")!;
        _scroll = this.FindControl<ScrollViewer>("PageScroll")!;
        _pinchBadge = this.FindControl<Border>("PinchBadge")!;
        _pinchText = this.FindControl<TextBlock>("PinchText")!;
        _lock = this.FindControl<ToggleButton>("ZoomLockButton")!;
        _invert = this.FindControl<ToggleButton>("InvertSwitch")!;
        _keepOn = this.FindControl<ToggleButton>("KeepOnSwitch")!;
        _slider = this.FindControl<Slider>("PageSlider")!;
        _brightness = this.FindControl<Slider>("BrightnessSlider")!;
        _displaySheet = this.FindControl<Control>("DisplaySheet")!;
        _sheetScrim = this.FindControl<Control>("SheetScrim")!;
        _dim = this.FindControl<Border>("DimOverlay")!;
        _themeNight = this.FindControl<Button>("ThemeNightButton")!;
        _themeLight = this.FindControl<Button>("ThemeLightButton")!;
        _displayButton = this.FindControl<Button>("DisplayButton")!;
        _prevArrow = this.FindControl<Button>("PrevArrow")!;
        _nextArrow = this.FindControl<Button>("NextArrow")!;
        _pillPrev = this.FindControl<Button>("PillPrev")!;
        _pillNext = this.FindControl<Button>("PillNext")!;
        _sliderPrev = this.FindControl<Button>("SliderPrev")!;
        _sliderNext = this.FindControl<Button>("SliderNext")!;
        _pill = this.FindControl<Control>("PillPanel")!;
        _pillText = this.FindControl<TextBlock>("PillText")!;
        _setNight = this.FindControl<Button>("SetNight")!;
        _setLight = this.FindControl<Button>("SetLight")!;
        _historyToggle = this.FindControl<Button>("HistoryToggle")!;
        _historyText = this.FindControl<TextBlock>("HistoryText")!;
        _tapEdges = this.FindControl<ToggleButton>("TapEdgesSwitch")!;
        _volKeys = this.FindControl<ToggleButton>("VolumeKeysSwitch")!;
        _setKeepOn = this.FindControl<ToggleButton>("SetKeepOn")!;
        for (var i = 0; i < _arrowBtns.Length; i++) _arrowBtns[i] = this.FindControl<Button>("SetArrow" + i)!;
        for (var i = 0; i < _sizeBtns.Length; i++) _sizeBtns[i] = this.FindControl<Button>("SizeBtn" + i)!;
        _resultsList = this.FindControl<ListBox>("ResultsList")!;
        _libList = this.FindControl<ItemsControl>("LibList")!;
        _continueCard = this.FindControl<Button>("ContinueCard")!;
        _chipAll = this.FindControl<Button>("ChipAll")!;
        _chipReading = this.FindControl<Button>("ChipReading")!;
        _chipFinished = this.FindControl<Button>("ChipFinished")!;
        _chipUnread = this.FindControl<Button>("ChipUnread")!;
        _continueTitle = this.FindControl<TextBlock>("ContinueTitle")!;
        _continueSub = this.FindControl<TextBlock>("ContinueSub")!;
        _continuePct = this.FindControl<TextBlock>("ContinuePct")!;
        _continueBar = this.FindControl<ProgressBar>("ContinueBar")!;
        _continueCover = this.FindControl<Image>("ContinueCover")!;
        _allBookmarksList = this.FindControl<ListBox>("AllBookmarksList")!;

        this.FindControl<TextBlock>("StampText")!.Text = AppInfo.Stamp;
        this.FindControl<TextBlock>("VersionText")!.Text = AppInfo.Stamp;

        // Tabs
        _tabLibrary.Click += (_, _) => ShowTab(_libraryRoot);
        _tabBookmarks.Click += (_, _) => ShowTab(_bookmarksRoot);
        _tabSettings.Click += (_, _) => ShowTab(_settingsRoot);
        this.FindControl<Button>("ReleasesButton")!.Click += async (_, _) => await OpenReleasesAsync();

        // Library
        this.FindControl<MenuItem>("AddFilesItem")!.Click += async (_, _) => await AddFilesAsync();
        this.FindControl<MenuItem>("AddFolderItem")!.Click += async (_, _) => await AddFolderAsync();
        _chipAll.Click += (_, _) => SetFilter(0);
        _chipReading.Click += (_, _) => SetFilter(1);
        _chipFinished.Click += (_, _) => SetFilter(2);
        _chipUnread.Click += (_, _) => SetFilter(3);
        _continueCard.Click += async (_, _) => { if (_continueId != null) await OpenAsync(_continueId); };
        _libSearch.TextChanged += (_, _) => RefreshLibrary();
        _libList.AddHandler(Button.ClickEvent, OnRowButton);
        _allBookmarksList.SelectionChanged += async (_, _) =>
        {
            var i = _allBookmarksList.SelectedIndex;
            if (i < 0 || i >= _allBookmarks.Count) return;
            var (id, page) = _allBookmarks[i];
            _allBookmarksList.SelectedIndex = -1;
            await OpenAsync(id, page);
        };

        // Reader
        this.FindControl<Button>("BackButton")!.Click += (_, _) => ShowTab(_libraryRoot);
        this.FindControl<Button>("ZoomInButton")!.Click += async (_, _) => await SetZoomAsync(_zoom + 25);
        this.FindControl<Button>("ZoomOutButton")!.Click += async (_, _) => await SetZoomAsync(_zoom - 25);
        this.FindControl<Button>("ZoomToggle")!.Click += (_, _) => { if (_kind == BookKind.Epub) ShowEpubChapters(); else _zoomPanel.IsVisible = !_zoomPanel.IsVisible; };
        this.FindControl<Button>("SearchToggle")!.Click += (_, _) => _searchPanel.IsVisible = !_searchPanel.IsVisible;
        this.FindControl<Button>("SearchGo")!.Click += async (_, _) => await SearchAsync();
        _searchBox.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await SearchAsync(); };
        _zoomBox.KeyDown += async (_, e) => { if (e.Key == Key.Enter) await ApplyZoomBoxAsync(); };
        _zoomBox.LostFocus += async (_, _) => await ApplyZoomBoxAsync();
        _bookmarkButton.Click += (_, _) => ToggleBookmark();
        this.FindControl<MenuItem>("CloseBookItem")!.Click += (_, _) => ShowTab(_libraryRoot);
        _displayButton.Click += (_, _) => SetSheet(!_displaySheet.IsVisible);
        foreach (var b in new[] { _prevArrow, _pillPrev, _sliderPrev }) b.Click += async (_, _) => await TurnAsync(-1);
        foreach (var b in new[] { _nextArrow, _pillNext, _sliderNext }) b.Click += async (_, _) => await TurnAsync(1);
        for (var i = 0; i < _arrowBtns.Length; i++) { var v = (PageArrows)i; _arrowBtns[i].Click += (_, _) => { _settings.Arrows = v; _settings.Save(); ApplyArrows(); RefreshSettingsUi(); }; }
        for (var i = 0; i < _sizeBtns.Length; i++) { var v = (ArrowSize)i; _sizeBtns[i].Click += (_, _) => { _settings.Size = v; _settings.Save(); ApplyArrows(); RefreshSettingsUi(); }; }
        _tapEdges.IsCheckedChanged += (_, _) => { if (_syncing) return; _settings.TapEdges = _tapEdges.IsChecked == true; _settings.Save(); RefreshSettingsUi(); };
        _volKeys.IsCheckedChanged += (_, _) => { if (_syncing) return; _settings.VolumeKeys = _volKeys.IsChecked == true; _settings.Save(); RefreshSettingsUi(); };
        _setKeepOn.IsCheckedChanged += (_, _) => SetKeepOnValue(_setKeepOn.IsChecked == true);
        _setNight.Click += async (_, _) => await SetThemeAsync(AppTheme.Night);
        _setLight.Click += async (_, _) => await SetThemeAsync(AppTheme.Light);
        _historyToggle.Click += (_, _) => { _historyText.IsVisible = !_historyText.IsVisible; };
        _historyText.Text = string.Join("\n", VersionHistory.Lines);
        _scroll.Tapped += async (_, e) =>
        {
            if (_pdf == null || HighlightTap(e)) return;
            var z = _settings.TapEdges ? PageNav.EdgeZone(e.GetPosition(_scroll).X, _scroll.Bounds.Width) : 0;
            if (z != 0) await TurnAsync(z); else SetChrome(!_chrome);
        };
        PlatformHooks.VolumeKey = (next, turn) =>
        {
            if (!_readerRoot.IsVisible || !_settings.VolumeKeys) return false;
            if (turn) _ = TurnAsync(next ? 1 : -1);
            return true;
        };
        _sheetScrim.PointerPressed += (_, _) => SetSheet(false);
        _themeNight.Click += async (_, _) => await SetThemeAsync(AppTheme.Night);
        _themeLight.Click += async (_, _) => await SetThemeAsync(AppTheme.Light);
        _invert.IsCheckedChanged += async (_, _) =>
        {
            if (_syncing) return;
            _settings.SetInvert(_key, _invert.IsChecked == true);
            _settings.Save();
            _invert.Content = _invert.IsChecked == true ? "On" : "Off";
            if (_pdf != null) await RenderAsync(keepScroll: true);
        };
        _brightness.ValueChanged += (_, _) =>
        {
            if (_syncing) return;
            _settings.Brightness = (int)_brightness.Value;
            _settings.Save();
            ApplyBrightness();
        };
        _keepOn.IsCheckedChanged += (_, _) => SetKeepOnValue(_keepOn.IsChecked == true);
        _slider.ValueChanged += (_, _) => { if (!_syncing) _pageNum.Text = ((int)_slider.Value).ToString(); };
        _slider.AddHandler(PointerReleasedEvent, async (_, _) =>
        {
            if (_syncing || !BookOpen) return;
            await GoToAsync((int)Math.Round(_slider.Value) - 1);
        }, handledEventsToo: true);
        _scroll.SizeChanged += (_, _) => ApplyImageWidth();
        // Pinch zoom: scale the shown page live, then redraw sharp when the fingers lift.
        _scroll.GestureRecognizers.Add(new PinchGestureRecognizer());
        Gestures.AddPinchHandler(_scroll, (_, e) =>
        {
            if (_pdf == null) return;
            if (_pinchBase == 0) _pinchBase = _zoom;
            _pinchZoom = Math.Clamp((int)Math.Round(_pinchBase * e.Scale), 25, 400);
            var w = _scroll.Bounds.Width > 0 ? _scroll.Bounds.Width : 360;
            _image.Width = w * _pinchZoom / 100.0;
            _pinchText.Text = _pinchZoom + "%";
            _pinchBadge.IsVisible = true;
            e.Handled = true;
        });
        Gestures.AddPinchEndedHandler(_scroll, async (_, _) =>
        {
            _pinchBadge.IsVisible = false;
            var z = _pinchZoom;
            _pinchBase = 0;
            _pinchZoom = 0;
            if (_pdf != null && z != 0 && z != _zoom) await SetZoomAsync(z);
        });
        _resultsList.SelectionChanged += async (_, _) =>
        {
            var i = _resultsList.SelectedIndex;
            if (i < 0 || i >= _resultPages.Count) return;
            _searchPanel.IsVisible = false;
            await GoToAsync(_resultPages[i]);
        };

        InitBooks();
        InitChrome();
        ApplyTheme();
        ApplyArrows();
        ShowTab(_libraryRoot);
        UpdateLabels();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        var top = TopLevel.GetTopLevel(this);
        if (top == null) return;
        top.BackRequested += (_, args) =>
        {
            if (_audioChaptersPanel.IsVisible) { _audioChaptersPanel.IsVisible = false; args.Handled = true; }
            else if (_displaySheet.IsVisible) { SetSheet(false); args.Handled = true; }
            else if (_readerRoot.IsVisible) { ShowTab(_libraryRoot); args.Handled = true; }
            else if (!_libraryRoot.IsVisible) { ShowTab(_libraryRoot); args.Handled = true; }
        };
        if (top.InsetsManager is { } insets)
        {
            Padding = insets.SafeAreaPadding;
            insets.SafeAreaChanged += (_, _) => Padding = insets.SafeAreaPadding;
        }
    }

    // ---------- Navigation ----------

    private void ShowTab(Control page)
    {
        if (_audioRoot.IsVisible && !ReferenceEquals(page, _audioRoot)) SaveAudioPosition();
        if (_readerRoot.IsVisible && !ReferenceEquals(page, _readerRoot) && _kind == BookKind.Epub && _entry != null) _store.Touch(_entry);
        foreach (var p in new[] { _libraryRoot, _bookmarksRoot, _settingsRoot, _readerRoot, _audioRoot }) p.IsVisible = ReferenceEquals(p, page);
        _navBar.IsVisible = ReferenceEquals(page, _libraryRoot);
        _topBar.IsVisible = ReferenceEquals(page, _libraryRoot) || ReferenceEquals(page, _bookmarksRoot) || ReferenceEquals(page, _settingsRoot);
        _topSearch.IsVisible = ReferenceEquals(page, _libraryRoot);
        var line = Brush(Palettes.For(_settings.Theme).Fill);
        var none = Brush("#00000000");
        _tabLines[0].Background = ReferenceEquals(page, _libraryRoot) ? line : none;
        _tabLines[1].Background = ReferenceEquals(page, _bookmarksRoot) ? line : none;
        _tabLines[2].Background = ReferenceEquals(page, _settingsRoot) ? line : none;
        SetSheet(false);
        PlatformHooks.KeepScreenOn(ReferenceEquals(page, _readerRoot) && _settings.KeepScreenOn);
        if (ReferenceEquals(page, _readerRoot) && !_readerWasOpen) SetChrome(false);
        _readerWasOpen = ReferenceEquals(page, _readerRoot);
        _tabLibrary.Foreground = ReferenceEquals(page, _libraryRoot) ? Active : Idle;
        _tabBookmarks.Foreground = ReferenceEquals(page, _bookmarksRoot) ? Active : Idle;
        _tabSettings.Foreground = ReferenceEquals(page, _settingsRoot) ? Active : Idle;
        if (ReferenceEquals(page, _libraryRoot)) RefreshLibrary();
        if (ReferenceEquals(page, _bookmarksRoot)) RefreshAllBookmarks();
    }

    private async Task OpenReleasesAsync()
    {
        try
        {
            var launcher = TopLevel.GetTopLevel(this)?.Launcher;
            if (launcher != null) await launcher.LaunchUriAsync(new Uri(ReleasesUrl));
        }
        catch (Exception) { }
    }

    // ---------- Library ----------

    private static double Percent(LibraryEntry e) =>
        e.LastOpened == DateTime.MinValue ? 0 : e.Kind switch
        {
            BookKind.Audio => e.DurationMs <= 0 ? 0 : Math.Round(Math.Min(100.0, e.PositionMs * 100.0 / e.DurationMs)),
            BookKind.Epub => e.Pages <= 0 ? 0 : Math.Round(Math.Clamp((e.LastPage + e.ScrollFraction) * 100.0 / e.Pages, 0, 100)),
            _ => e.Pages <= 0 ? 0 : Math.Round((e.LastPage + 1) * 100.0 / e.Pages)
        };

    private static bool Started(LibraryEntry e) => e.LastOpened != DateTime.MinValue;

    private static bool Finished(LibraryEntry e) => Started(e) && e.Kind switch
    {
        BookKind.Audio => e.DurationMs > 0 && e.PositionMs >= e.DurationMs - 1500,
        BookKind.Epub => e.Pages > 0 && e.LastPage + 1 >= e.Pages && e.ScrollFraction > 0.9,
        _ => e.Pages > 0 && e.LastPage + 1 >= e.Pages
    };

    private void SetFilter(int f)
    {
        _filter = f;
        _filterButton.Flyout?.Hide();
        RefreshLibrary();
    }

    private void StyleChips()
    {
        var p = Palettes.For(_settings.Theme);
        var chips = new[] { _chipAll, _chipReading, _chipFinished, _chipUnread };
        for (var i = 0; i < chips.Length; i++)
        {
            var on = i == _filter;
            chips[i].Background = Brush(on ? p.Sel : p.Chip);
            chips[i].Foreground = Brush(on ? "#FFFFFF" : p.Tx);
        }
        _filterButton.Background = Brush(_filter != 0 ? p.Sel : p.Chip);
        _filterButton.Foreground = Brush(_filter != 0 ? "#FFFFFF" : p.Tx);
        _filterLabel.Text = _filter switch { 1 => "Reading", 2 => "Finished", 3 => "Unread", _ => "Filter" };
        var types = new[] { _chipTypeAll, _chipTypePdf, _chipTypeEpub, _chipTypeAudio };
        for (var i = 0; i < types.Length; i++)
        {
            var on = i == _typeFilter;
            types[i].Background = Brush(on ? p.Sel : p.Chip);
            types[i].Foreground = Brush(on ? "#FFFFFF" : p.Tx);
        }
    }

    private Bitmap? LoadCover(LibraryEntry e)
    {
        try
        {
            var tp = _store.ThumbPath(e);
            return File.Exists(tp) ? new Bitmap(tp) : null;
        }
        catch (Exception) { return null; }
    }

    private static string SubOf(LibraryEntry e) =>
        Finished(e) ? "Finished" : !Started(e) ? "Not started" : e.Kind switch
        {
            BookKind.Audio => $"{AudioTimeline.Format(e.PositionMs)} of {AudioTimeline.Format(e.DurationMs)}",
            BookKind.Epub => $"Chapter {e.LastPage + 1} of {e.Pages}",
            _ => $"Page {e.LastPage + 1} of {e.Pages}"
        };

    private void RefreshLibrary()
    {
        StyleChips();
        IEnumerable<LibraryEntry> q = _store.Entries;
        var text = _libSearch.Text?.Trim();
        if (!string.IsNullOrEmpty(text))
            q = q.Where(e => e.Title.Contains(text, StringComparison.OrdinalIgnoreCase));
        if (_typeFilter != 0) q = q.Where(e => (int)e.Kind == _typeFilter - 1);
        q = _filter switch
        {
            1 => q.Where(e => Started(e) && !Finished(e)),
            2 => q.Where(Finished),
            3 => q.Where(e => !Started(e)),
            _ => q
        };
        q = q.OrderByDescending(e => e.LastOpened).ThenByDescending(e => e.Added);
        var rows = q.Select(e =>
        {
            var pct = Percent(e);
            var cover = LoadCover(e);
            var tint = Tints[e.Title.Sum(c => c) % Tints.Length];
            return new LibraryRow(e.Id, e.Title, SubOf(e), pct, pct + "%", cover, cover == null, tint, BookKinds.Label(e.Kind));
        }).ToList();
        _libList.ItemsSource = rows;

        var cont = _store.Entries.Where(e => Started(e) && !Finished(e)).OrderByDescending(e => e.LastOpened).FirstOrDefault();
        _continueCard.IsVisible = cont != null;
        _continueId = cont?.Id;
        if (cont != null)
        {
            _continueTitle.Text = cont.Title;
            _continueSub.Text = SubOf(cont);
            _continueType.Text = BookKinds.Label(cont.Kind);
            _continuePct.Text = Percent(cont) + "% complete";
            _continueBar.Value = Percent(cont);
            _continueCover.Source = LoadCover(cont);
        }

        if (_added + _duplicates + _failed == 0)
            _libStatus.Text = _store.Entries.Count == 0
                ? "No books yet. Tap + to add PDFs, EPUBs or audiobooks."
                : $"{rows.Count} of {_store.Entries.Count} books. Tap one to open it.";
        _ = MakeThumbsAsync();
    }

    private async Task MakeThumbsAsync()
    {
        var any = false;
        foreach (var e in _store.Entries.ToList())
        {
            if (_thumbTried.Contains(e.Id) || File.Exists(_store.ThumbPath(e))) continue;
            _thumbTried.Add(e.Id);
            if (await _store.MakeThumbAsync(e)) any = true;
        }
        if (any && _libraryRoot.IsVisible) RefreshLibrary();
    }

    private void OnRowButton(object? sender, RoutedEventArgs e)
    {
        if (e.Source is not Button b || b.Tag is not string id) return;
        e.Handled = true;
        if (b.Name == "OpenBtn") { _ = OpenAsync(id); return; }
        var entry = _store.Entries.FirstOrDefault(x => x.Id == id);
        if (entry == null) return;
        if (entry.Kind == BookKind.Audio && AudioEngine.BookId == entry.Id) { AudioEngine.Stop(); _timeline = null; _audioEntry = null; }
        _store.Remove(entry);
        _libStatus.Text = $"Removed {entry.Title} from the library. Your original file is untouched.";
        _added = _duplicates = _failed = 1;
        RefreshLibrary();
        _added = _duplicates = _failed = 0;
    }

    private void Tally(AddResult r)
    {
        if (r == AddResult.Added) _added++;
        else if (r == AddResult.Duplicate) _duplicates++;
        else _failed++;
    }

    private void Report()
    {
        _libStatus.Text = $"Added {_added}, already in library {_duplicates}, could not read {_failed}.";
        RefreshLibrary();
        _added = _duplicates = _failed = 0;
    }

    private async Task AddFilesAsync()
    {
        var sp = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (sp == null) return;
        var files = await sp.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Add books",
            AllowMultiple = true,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("Books and audiobooks")
                {
                    Patterns = new[] { "*.pdf", "*.epub", "*.m4b", "*.mp3", "*.m4a" },
                    MimeTypes = new[] { "application/pdf", "application/epub+zip", "audio/*" }
                }
            }
        });
        if (files.Count == 0) return;
        _libStatus.Text = "Adding...";
        foreach (var f in files) await AddFileAsync(f);
        Report();
    }

    private async Task AddFolderAsync()
    {
        var sp = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (sp == null) return;
        var folders = await sp.OpenFolderPickerAsync(new FolderPickerOpenOptions { Title = "Add a whole folder" });
        if (folders.Count == 0) return;
        _libStatus.Text = "Adding...";
        await AddFolderItemsAsync(folders[0]);
        Report();
    }

    private async Task AddFolderItemsAsync(IStorageFolder folder)
    {
        try
        {
            // Audio files in one folder become one audiobook. PDFs and EPUBs are added one by one.
            var audio = new List<IStorageFile>();
            var subs = new List<IStorageFolder>();
            await foreach (var item in folder.GetItemsAsync())
            {
                if (item is IStorageFile f)
                {
                    var k = BookKinds.FromFileName(f.Name);
                    if (k == BookKind.Audio) audio.Add(f);
                    else if (k != null) await AddFileAsync(f);
                }
                else if (item is IStorageFolder sub) subs.Add(sub);
            }
            if (audio.Count > 0)
                Tally(await _store.AddAudioAsync(folder.Name,
                    audio.Select(a => (a.Name, (Func<Task<Stream>>)(() => a.OpenReadAsync()))).ToList(),
                    AudioMeta.DurationMs, AudioMeta.Cover));
            foreach (var sub in subs) await AddFolderItemsAsync(sub);
        }
        catch (Exception) { _failed++; }
    }

    private async Task AddFileAsync(IStorageFile f)
    {
        try
        {
            var kind = BookKinds.FromFileName(f.Name);
            if (kind == BookKind.Audio)
            {
                Tally(await _store.AddAudioAsync(Path.GetFileNameWithoutExtension(f.Name),
                    new List<(string Name, Func<Task<Stream>> Open)> { (f.Name, () => f.OpenReadAsync()) },
                    AudioMeta.DurationMs, AudioMeta.Cover));
                return;
            }
            await using var s = await f.OpenReadAsync();
            if (kind == BookKind.Epub) Tally(await _store.AddEpubAsync(f.Name, s));
            else if (kind == BookKind.Pdf) Tally(await _store.AddAsync(f.Name, s));
            else _failed++;
        }
        catch (Exception) { _failed++; }
    }

    // ---------- Bookmarks tab ----------

    private void RefreshAllBookmarks()
    {
        _allBookmarks = new List<(string, int)>();
        var lines = new List<string>();
        foreach (var e in _store.Entries.OrderBy(x => x.Title, StringComparer.OrdinalIgnoreCase))
            foreach (var p in _bookmarks.Get(e.Id))
            {
                _allBookmarks.Add((e.Id, p));
                lines.Add(e.Kind switch
                {
                    BookKind.Audio => $"{e.Title} · {AudioTimeline.Format(p * 1000L)}",
                    BookKind.Epub => $"{e.Title} · Chapter {p + 1}",
                    _ => $"{e.Title} · Page {p + 1}"
                });
            }
        _allBookmarksList.ItemsSource = lines;
        _bookmarksEmpty.IsVisible = lines.Count == 0;
    }

    // ---------- Reader ----------

    private async Task OpenAsync(string id, int? startPage = null)
    {
        var entry = _store.Entries.FirstOrDefault(e => e.Id == id);
        if (entry == null) return;
        if (entry.Kind == BookKind.Audio) { await OpenAudioAsync(entry, startPage); return; }
        if (entry.Kind == BookKind.Epub) { await OpenEpubAsync(entry, startPage); return; }
        try
        {
            var bytes = await File.ReadAllBytesAsync(_store.PathOf(entry));
            var count = await Task.Run(() => { using var m = new MemoryStream(bytes); return Conversion.GetPageCount(m); });
            _entry = entry;
            _pdf = bytes;
            _epub = null;
            _kind = BookKind.Pdf;
            ApplyReaderKind();
            _pageCount = count;
            _page = Math.Clamp(startPage ?? entry.LastPage, 0, count - 1);
            _zoom = 100;
            _key = entry.Id;
            RefreshSheet();
            _titleText.Text = entry.Title;
            _resultPages = new List<int>();
            _resultsList.ItemsSource = new List<string>();
            _searchPanel.IsVisible = false;
            _zoomPanel.IsVisible = false;
            _store.MarkOpened(entry, _page);
            ShowTab(_readerRoot);
            await RenderAsync();
        }
        catch (Exception ex)
        {
            ShowTab(_libraryRoot);
            _libStatus.Text = "Could not open this PDF: " + ex.Message;
        }
    }

    // Zoom lock on: keep the zoom. Off: each page resets to 100%. Every new page starts at the top.
    private Task TurnAsync(int dir) =>
        _kind == BookKind.Epub ? EpubTurnAsync(dir) : GoToAsync(PageNav.Target(_page, dir, _pageCount));

    private async Task GoToAsync(int page, bool fromEnd = false)
    {
        if (_kind == BookKind.Epub)
        {
            if (_epub == null || page < 0 || page >= _pageCount || page == _page) return;
            _page = page;
            if (_entry != null) { _entry.ScrollFraction = 0; _store.MarkOpened(_entry, _page); }
            await RenderEpubChapterAsync(fromEnd ? 1 : 0);
            return;
        }
        if (_pdf == null || page < 0 || page >= _pageCount || page == _page) return;
        _page = page;
        if (_lock.IsChecked != true) _zoom = 100;
        if (_entry != null) _store.MarkOpened(_entry, _page);
        await RenderAsync();
    }

    private async Task SetZoomAsync(int value)
    {
        _zoom = Math.Clamp(value, 25, 400);
        if (_pdf != null) await RenderAsync(keepScroll: true);
        else UpdateLabels();
    }

    // Typed zoom: whole numbers, snapped to 25-400. Anything else restores the old zoom.
    private async Task ApplyZoomBoxAsync()
    {
        var t = _zoomBox.Text?.Trim().TrimEnd('%').Trim();
        if (int.TryParse(t, out var v) && Math.Clamp(v, 25, 400) != _zoom) await SetZoomAsync(v);
        else UpdateLabels();
    }

    private async Task SearchAsync()
    {
        var query = _searchBox.Text?.Trim();
        if (_epub != null && !string.IsNullOrEmpty(query)) { SearchEpub(query); return; }
        if (_pdf == null || string.IsNullOrEmpty(query)) return;
        var bytes = _pdf;
        try
        {
            _statusText.Text = "Searching...";
            var hits = await Task.Run(() => PdfSearch.Find(bytes, query));
            _resultPages = hits.Select(h => h.Page).ToList();
            _resultsList.ItemsSource = hits.Select(h => $"Page {h.Page + 1}: {h.Snippet}").ToList();
            _statusText.Text = hits.Count == 0 ? "No matches for \"" + query + "\"." : "";
        }
        catch (Exception ex)
        {
            _statusText.Text = "Search failed: " + ex.Message;
        }
    }

    private void ToggleBookmark()
    {
        if (!BookOpen) return;
        if (!_bookmarks.Toggle(_key, _page)) _statusText.Text = "Could not save the bookmark.";
        UpdateLabels();
    }

    private void ApplyImageWidth()
    {
        var w = _scroll.Bounds.Width > 0 ? _scroll.Bounds.Width : 360;
        _image.Width = w * _zoom / 100.0;
    }

    private async Task RenderAsync(bool keepScroll = false)
    {
        if (_pdf == null) return;
        var bytes = _pdf;
        var page = _page;
        var invert = ReaderTheme.ShouldInvertPage(_settings.Theme, _settings.GetInvert(_key));
        // Sharp enough for the phone screen, capped so big zooms do not run out of memory.
        var dpi = Math.Min(300, 150 * _zoom / 100);
        try
        {
            var bmp = await Task.Run(() =>
            {
                using var m = new MemoryStream(bytes);
                using var sk = Conversion.ToImage(m, page: page, options: new PDFtoImage.RenderOptions { Dpi = dpi });
                using var surface = SKSurface.Create(new SKImageInfo(sk.Width, sk.Height));
                surface.Canvas.DrawBitmap(sk, 0, 0);
                if (invert) surface.Canvas.DrawColor(SKColors.White, SKBlendMode.Difference);
                using var img = surface.Snapshot();
                using var data = img.Encode(SKEncodedImageFormat.Jpeg, 92);
                using var jpg = new MemoryStream(data.ToArray());
                return new Bitmap(jpg);
            });
            _image.Source = bmp;
            _statusText.Text = "";
            ApplyImageWidth();
            if (!keepScroll) _scroll.Offset = new Vector(0, 0);
            _ = RefreshPdfHighlightsAsync();
        }
        catch (Exception ex)
        {
            _statusText.Text = "Could not draw this page: " + ex.Message;
        }
        UpdateLabels();
    }

    private void UpdateLabels()
    {
        _zoomBox.Text = _zoom.ToString();
        _syncing = true;
        if (!BookOpen)
        {
            _pageText.Text = "No book open";
            _pageNum.Text = "";
            _pageTotal.Text = "";
            _slider.IsEnabled = false;
            _syncing = false;
            return;
        }
        var epub = _kind == BookKind.Epub;
        var pct = epub
            ? Math.Round(Math.Clamp((_page + (_entry?.ScrollFraction ?? 0)) * 100.0 / _pageCount, 0, 100))
            : Math.Round((_page + 1) * 100.0 / _pageCount);
        _pageText.Text = epub ? $"Chapter {_page + 1} of {_pageCount} · {pct}%" : $"Page {_page + 1} of {_pageCount} · {pct}%";
        _pageNum.Text = (_page + 1).ToString();
        _pageTotal.Text = _pageCount.ToString();
        _slider.Maximum = Math.Max(2, _pageCount);
        _slider.IsEnabled = _pageCount > 1;
        _slider.Value = _page + 1;
        _syncing = false;
        _pillText.Text = $"{_page + 1} / {_pageCount}";
        var hasPrev = _page > 0 || epub;
        var hasNext = _page < _pageCount - 1 || epub;
        foreach (var b in new[] { _prevArrow, _pillPrev, _sliderPrev, _ovPrev }) b.IsEnabled = hasPrev;
        foreach (var b in new[] { _nextArrow, _pillNext, _sliderNext, _ovNext }) b.IsEnabled = hasNext;
        _ovLine.Value = epub ? pct : (_pageCount > 1 ? _page * 100.0 / (_pageCount - 1) : 0);
        var has = _bookmarks.Has(_key, _page);
        _bookmarkLabel.Text = has ? "Saved" : "Bookmark";
        _bookmarkLabel.Foreground = has ? Active : Idle;
    }

    // ---------- Theme and Display sheet ----------

    private bool _syncing;
    private bool BookOpen => _pdf != null || _epub != null;

    private void ApplyTheme()
    {
        var p = Palettes.For(_settings.Theme);
        if (Application.Current is { } app)
        {
            var r = app.Resources;
            r["BuBg"] = Brush(p.Bg); r["BuBar"] = Brush(p.Bar); r["BuSheet"] = Brush(p.Sheet);
            r["BuTx"] = Brush(p.Tx); r["BuMu"] = Brush(p.Mu); r["BuLn"] = Brush(p.Ln);
            r["BuChip"] = Brush(p.Chip); r["BuSel"] = Brush(p.Sel); r["BuFill"] = Brush(p.Fill);
            foreach (var k in new[] { "SliderThumbBackground", "SliderThumbBackgroundPointerOver", "SliderThumbBackgroundPressed" }) r[k] = Brush(p.Tx);
            foreach (var k in new[] { "SliderTrackValueFill", "SliderTrackValueFillPointerOver", "SliderTrackValueFillPressed" }) r[k] = Brush(p.Fill);
            foreach (var k in new[] { "SliderTrackFill", "SliderTrackFillPointerOver", "SliderTrackFillPressed" }) r[k] = Brush(p.Chip);
            foreach (var k in new[] { "ToggleSwitchFillOn", "ToggleSwitchFillOnPointerOver", "ToggleSwitchFillOnPressed", "ToggleSwitchStrokeOn", "ToggleSwitchStrokeOnPointerOver", "ToggleSwitchStrokeOnPressed" }) r[k] = Brush(p.Sel);
            foreach (var k in new[] { "ToggleSwitchFillOff", "ToggleSwitchFillOffPointerOver", "ToggleSwitchFillOffPressed" }) r[k] = Brush(p.Chip);
            foreach (var k in new[] { "ToggleSwitchStrokeOff", "ToggleSwitchStrokeOffPointerOver", "ToggleSwitchStrokeOffPressed" }) r[k] = Brush(p.Ln);
            foreach (var k in new[] { "ToggleSwitchKnobFillOn", "ToggleSwitchKnobFillOnPointerOver", "ToggleSwitchKnobFillOnPressed" }) r[k] = Brush("#FFFFFF");
            foreach (var k in new[] { "ToggleSwitchKnobFillOff", "ToggleSwitchKnobFillOffPointerOver", "ToggleSwitchKnobFillOffPressed" }) r[k] = Brush(p.Mu);
            app.RequestedThemeVariant = _settings.Theme == AppTheme.Light ? ThemeVariant.Light : ThemeVariant.Dark;
        }
        Active = Brush(p.Tx);
        Idle = Brush(p.Mu);
        _themeNight.Background = Brush(_settings.Theme == AppTheme.Night ? p.Sel : p.Chip);
        _themeNight.Foreground = Brush(_settings.Theme == AppTheme.Night ? "#FFFFFF" : p.Tx);
        _themeLight.Background = Brush(_settings.Theme == AppTheme.Light ? p.Sel : p.Chip);
        _themeLight.Foreground = Brush(_settings.Theme == AppTheme.Light ? "#FFFFFF" : p.Tx);
        StyleChips();
        _syncing = true;
        _brightness.Value = _settings.Brightness;
        _syncing = false;
        RefreshSettingsUi();
        ApplyBrightness();
    }

    private void SetKeepOnValue(bool on)
    {
        if (_syncing) return;
        _settings.KeepScreenOn = on;
        _settings.Save();
        RefreshSettingsUi();
        PlatformHooks.KeepScreenOn(_readerRoot.IsVisible && on);
    }

    private void RefreshSettingsUi()
    {
        var p = Palettes.For(_settings.Theme);
        void Seg(Button[] bs, int sel)
        {
            for (var i = 0; i < bs.Length; i++)
            {
                bs[i].Background = Brush(i == sel ? p.Sel : p.Chip);
                bs[i].Foreground = Brush(i == sel ? "#FFFFFF" : p.Tx);
            }
        }
        Seg(_arrowBtns, (int)_settings.Arrows);
        Seg(_sizeBtns, (int)_settings.Size);
        Seg(new[] { _fontSerif, _fontSans }, _settings.EpubSerif ? 0 : 1);
        _sizeMinus.Background = _sizePlus.Background = Brush(p.Chip);
        _sizeMinus.Foreground = _sizePlus.Foreground = Brush(p.Tx);
        _sizeValue.Text = _settings.EpubFontSize.ToString();
        foreach (var b in new[] { _setNight, _themeNight }) { var on = _settings.Theme == AppTheme.Night; b.Background = Brush(on ? p.Sel : p.Chip); b.Foreground = Brush(on ? "#FFFFFF" : p.Tx); }
        foreach (var b in new[] { _setLight, _themeLight }) { var on = _settings.Theme == AppTheme.Light; b.Background = Brush(on ? p.Sel : p.Chip); b.Foreground = Brush(on ? "#FFFFFF" : p.Tx); }
        _syncing = true;
        _tapEdges.IsChecked = _settings.TapEdges;
        _volKeys.IsChecked = _settings.VolumeKeys;
        _setKeepOn.IsChecked = _settings.KeepScreenOn;
        _keepOn.IsChecked = _settings.KeepScreenOn;
        _keepOn.Content = _settings.KeepScreenOn ? "On" : "Off";
        _syncing = false;
        UpdatePreview();
    }

    private void ApplyArrows()
    {
        var st = _settings.Arrows;
        var px = PageNav.ArrowPx(_settings.Size);
        var overlay = st == PageArrows.Edges || st == PageArrows.Corners;
        _prevArrow.IsVisible = _nextArrow.IsVisible = overlay;
        _pill.IsVisible = st == PageArrows.Pill;
        _sliderPrev.IsVisible = _sliderNext.IsVisible = st == PageArrows.Slider;
        _overlayRow.IsVisible = st == PageArrows.Slider && !_chrome;
        var edge = st == PageArrows.Edges;
        foreach (var (b, left) in new[] { (_prevArrow, true), (_nextArrow, false) })
        {
            b.Width = edge ? px * 0.8 : px;
            b.Height = edge ? px * 2 : px;
            b.FontSize = px * 0.55;
            b.HorizontalAlignment = left ? Avalonia.Layout.HorizontalAlignment.Left : Avalonia.Layout.HorizontalAlignment.Right;
            b.VerticalAlignment = edge ? Avalonia.Layout.VerticalAlignment.Center : Avalonia.Layout.VerticalAlignment.Bottom;
            b.Margin = edge ? new Thickness(0) : new Thickness(8);
            b.Opacity = 1;
            b.Background = Seethrough();
            b.CornerRadius = edge ? (left ? new CornerRadius(0, 12, 12, 0) : new CornerRadius(12, 0, 0, 12)) : new CornerRadius(12);
            b.BorderThickness = edge ? (left ? new Thickness(0, 1, 1, 1) : new Thickness(1, 1, 0, 1)) : new Thickness(1);
        }
        foreach (var b in new[] { _pillPrev, _pillNext }) { b.Width = b.Height = px; b.FontSize = px * 0.55; }
        if (_pill is Border pb) { pb.Background = Seethrough(); pb.Opacity = 1; }
        foreach (var b in new[] { _ovPrev, _ovNext }) { b.Width = b.Height = px; b.FontSize = px * 0.55; b.Background = Seethrough(); }
    }

    private void ApplyBrightness() => _dim.Opacity = (100 - _settings.Brightness) / 100.0 * 0.8;

    private void RefreshSheet()
    {
        _syncing = true;
        var on = _settings.GetInvert(_key);
        _invert.IsChecked = on;
        _invert.Content = on ? "On" : "Off";
        _syncing = false;
    }

    private void SetSheet(bool open)
    {
        _displaySheet.IsVisible = open;
        _sheetScrim.IsVisible = open;
        _displayButton.Background = open ? Brush(Palettes.For(_settings.Theme).Sel) : Brushes.Transparent;
    }

    private async Task SetThemeAsync(AppTheme t)
    {
        if (_settings.Theme == t) return;
        var invertBefore = ReaderTheme.ShouldInvertPage(_settings.Theme, _settings.GetInvert(_key));
        _settings.Theme = t;
        _settings.Save();
        ApplyTheme();
        UpdateLabels();
        var invertAfter = ReaderTheme.ShouldInvertPage(t, _settings.GetInvert(_key));
        if (_pdf != null && invertBefore != invertAfter) await RenderAsync(keepScroll: true);
        if (_kind == BookKind.Epub && _epub != null && _readerRoot.IsVisible) await RenderEpubChapterAsync(EpubFraction());
    }
}
