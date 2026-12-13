using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using UglyToad.PdfPig;

namespace BookUniversity;

// Highlights and notes for PDFs and EPUBs (v0.11.0).
// Press and hold a word, drag to the last word, let go: the highlight toolbar shows.
public partial class MobileView
{
    private sealed record PdfWord(string Text, double L, double T, double R, double B); // PDF points, top-left origin

    private readonly HighlightStore _highlights = new();
    private Border _hlToolbar = null!, _noteSheet = null!, _hlPanel = null!;
    private Canvas _hlCanvas = null!;
    private TextBox _noteBox = null!;
    private TextBlock _noteQuote = null!, _hlCount = null!;
    private StackPanel _hlList = null!;
    private Button _hlDelete = null!;
    private Button[] _hlFilterBtns = null!;
    private int _hlFilter;

    private DispatcherTimer? _holdTimer;
    private Control? _holdTarget;
    private IPointer? _holdPointer;
    private Point _holdStart;
    private bool _selecting, _hasSel;
    private DateTime _selEndedAt = DateTime.MinValue;
    private int _selBlock = -1, _selAnchor, _selA, _selB; // EPUB letters or PDF words; _selB is exclusive
    private string _selText = "";
    private Highlight? _editing;

    private List<PdfWord>? _words;
    private int _wordsPage = -1;
    private byte[]? _wordsPdf;
    private double _pageW, _pageH;

    private void InitHighlights()
    {
        _hlToolbar = this.FindControl<Border>("HlToolbar")!;
        _noteSheet = this.FindControl<Border>("NoteSheet")!;
        _hlPanel = this.FindControl<Border>("HlPanel")!;
        _hlCanvas = this.FindControl<Canvas>("HlCanvas")!;
        _noteBox = this.FindControl<TextBox>("NoteBox")!;
        _noteQuote = this.FindControl<TextBlock>("NoteQuote")!;
        _hlCount = this.FindControl<TextBlock>("HlCount")!;
        _hlList = this.FindControl<StackPanel>("HlList")!;
        _hlDelete = this.FindControl<Button>("HlDeleteButton")!;
        _hlFilterBtns = new[] { this.FindControl<Button>("HlFilterAll")!, this.FindControl<Button>("HlFilterHighlights")!, this.FindControl<Button>("HlFilterNotes")! };

        var colors = new[] { this.FindControl<Button>("HlColor0")!, this.FindControl<Button>("HlColor1")!, this.FindControl<Button>("HlColor2")!, this.FindControl<Button>("HlColor3")! };
        for (var i = 0; i < colors.Length; i++) { var c = i; colors[i].Click += (_, _) => ApplyColor(c); }
        this.FindControl<Button>("HlNoteButton")!.Click += (_, _) => OpenNote();
        this.FindControl<Button>("HlCopyButton")!.Click += async (_, _) =>
        {
            var text = _editing?.Text ?? _selText;
            var clip = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clip != null && text.Length > 0) await clip.SetTextAsync(text);
            CloseToolbar();
        };
        _hlDelete.Click += (_, _) =>
        {
            if (_editing != null) _highlights.Remove(_key, _editing.Id);
            CloseToolbar();
        };
        this.FindControl<Button>("HlCloseButton")!.Click += (_, _) => CloseToolbar();
        this.FindControl<Button>("NoteCancel")!.Click += (_, _) => { _noteSheet.IsVisible = false; CloseToolbar(); };
        this.FindControl<Button>("NoteSave")!.Click += (_, _) =>
        {
            if (_editing != null)
            {
                _editing.Note = _noteBox.Text?.Trim() ?? "";
                if (!_highlights.Save()) _statusText.Text = "Could not save the note.";
            }
            _noteSheet.IsVisible = false;
            CloseToolbar();
        };
        this.FindControl<Button>("HighlightsButton")!.Click += (_, _) => OpenHighlightsPanel();
        this.FindControl<Button>("HlBack")!.Click += (_, _) => _hlPanel.IsVisible = false;
        for (var i = 0; i < _hlFilterBtns.Length; i++) { var f = i; _hlFilterBtns[i].Click += (_, _) => { _hlFilter = f; BuildHighlightsList(); }; }

        // PDF: hold on the page picture.
        _image.PointerPressed += (_, e) => { if (_kind == BookKind.Pdf) StartHold(_image, e, BeginPdfSelection); };
        _image.PointerMoved += (_, e) => MoveHold(e, p => ExtendPdfSelection(p));
        _image.PointerReleased += (_, e) => EndHold(e);
        _image.PointerCaptureLost += (_, _) => FinishSelection();
        _image.SizeChanged += (_, _) => DrawPdfHighlights();
    }

    // ---------- Hold and drag ----------

    private void StartHold(Control target, PointerPressedEventArgs e, Action<Point> begin)
    {
        CancelHold();
        if (_hlPanel.IsVisible || _noteSheet.IsVisible) return;
        _holdTarget = target;
        _holdPointer = e.Pointer;
        _holdStart = e.GetPosition(target);
        _holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _holdTimer.Tick += (_, _) =>
        {
            var t = _holdTarget;
            var p = _holdPointer;
            CancelHold();
            if (t == null) return;
            ClearSelection();
            begin(_holdStart);
            if (_selecting) p?.Capture(t);
        };
        _holdTimer.Start();
    }

    private void CancelHold()
    {
        _holdTimer?.Stop();
        _holdTimer = null;
    }

    private void MoveHold(PointerEventArgs e, Action<Point> extend)
    {
        if (_holdTimer != null && _holdTarget != null)
        {
            var d = e.GetPosition(_holdTarget) - _holdStart;
            if (Math.Abs(d.X) > 12 || Math.Abs(d.Y) > 12) CancelHold(); // it is a scroll, not a hold
            return;
        }
        if (!_selecting || _holdTarget == null) return;
        extend(e.GetPosition(_holdTarget));
        e.Handled = true;
        e.PreventGestureRecognition(); // stop the page's scroll gesture taking the finger mid-drag
    }

    private void EndHold(PointerReleasedEventArgs e)
    {
        CancelHold();
        if (!_selecting) return;
        e.Handled = true;
        e.PreventGestureRecognition();
        e.Pointer.Capture(null);
        FinishSelection();
    }

    private void FinishSelection()
    {
        if (!_selecting) return;
        _selecting = false;
        _selEndedAt = DateTime.UtcNow;
        if (_hasSel) ShowToolbar(null);
    }

    private void ClearSelection()
    {
        _hasSel = false;
        _selecting = false;
        _selText = "";
        _selBlock = -1;
    }

    // ---------- EPUB ----------

    // Called for each paragraph when a chapter is drawn.
    private void DecorateBlock(TextBlock tb, int block, string text)
    {
        tb.Tag = block;
        tb.Background = Brushes.Transparent; // so a press anywhere on the paragraph is felt
        tb.PointerPressed += (_, e) => StartHold(tb, e, p => BeginEpubSelection(tb, block, text, p));
        tb.PointerMoved += (_, e) => MoveHold(e, p => ExtendEpubSelection(tb, text, p));
        tb.PointerReleased += (_, e) => EndHold(e);
        tb.PointerCaptureLost += (_, _) => FinishSelection();
        PaintBlock(tb, block, text);
    }

    private static int LetterAt(TextBlock tb, Point p) => tb.TextLayout.HitTestPoint(p).TextPosition;

    private void BeginEpubSelection(TextBlock tb, int block, string text, Point p)
    {
        if (text.Length == 0) return;
        var at = Math.Clamp(LetterAt(tb, p), 0, text.Length - 1);
        _selBlock = block;
        _selAnchor = at;
        _selecting = true;
        SetEpubSel(tb, text, at);
    }

    private void ExtendEpubSelection(TextBlock tb, string text, Point p) =>
        SetEpubSel(tb, text, Math.Clamp(LetterAt(tb, p), 0, Math.Max(0, text.Length - 1)));

    private void SetEpubSel(TextBlock tb, string text, int to)
    {
        (_selA, _selB) = HighlightStore.WordBounds(text, _selAnchor, to);
        _hasSel = _selB > _selA;
        _selText = _hasSel ? text[_selA.._selB] : "";
        PaintBlock(tb, _selBlock, text);
    }

    private void PaintBlock(TextBlock tb, int block, string text)
    {
        var ranges = _highlights.ForPage(_key, _page).Where(h => h.Block == block)
            .Select(h => (h.Start, h.End, h.Color)).ToList();
        if (_hasSel && _selBlock == block) ranges.Add((_selA, _selB, -2));
        var inl = new InlineCollection();
        foreach (var (s, e, c) in HighlightStore.Segments(text.Length, ranges))
        {
            var run = new Run(text[s..e]);
            if (c >= 0) run.Background = Brush(HighlightColors.Tint(c));
            else if (c == -2) run.Background = Brush(HighlightColors.Selection);
            inl.Add(run);
        }
        // Note icon at the end of the paragraph, so letter positions before it do not move.
        if (_highlights.ForPage(_key, _page).Any(h => h.Block == block && !string.IsNullOrWhiteSpace(h.Note)))
            inl.Add(new Run(" ✎") { Foreground = Brush("#5B8DEF") });
        tb.Text = null;
        tb.Inlines = inl;
    }

    private void RepaintEpub()
    {
        if (_epub == null) return;
        var blocks = _epub.Chapters[_page].Blocks;
        foreach (var tb in _epubPanel.Children.OfType<TextBlock>())
            if (tb.Tag is int i && i < blocks.Count) PaintBlock(tb, i, blocks[i].Text);
    }

    // ---------- PDF ----------

    private async Task RefreshPdfHighlightsAsync()
    {
        if (_pdf == null) return;
        if (!(_words != null && _wordsPage == _page && ReferenceEquals(_wordsPdf, _pdf)))
        {
            DropSelection();
            _hlCanvas.Children.Clear();
            var bytes = _pdf;
            var page = _page;
            try
            {
                var (w, h, list) = await Task.Run(() =>
                {
                    using var doc = PdfDocument.Open(bytes);
                    var pg = doc.GetPage(page + 1);
                    var ws = pg.GetWords().Select(x => new PdfWord(x.Text,
                        x.BoundingBox.Left, pg.Height - x.BoundingBox.Top,
                        x.BoundingBox.Right, pg.Height - x.BoundingBox.Bottom)).ToList();
                    return (pg.Width, pg.Height, ws);
                });
                if (!ReferenceEquals(bytes, _pdf) || page != _page) return;
                (_pageW, _pageH, _words, _wordsPage, _wordsPdf) = (w, h, list, page, bytes);
            }
            catch (Exception)
            {
                (_words, _wordsPage, _wordsPdf) = (new List<PdfWord>(), page, bytes);
            }
        }
        DrawPdfHighlights();
    }

    private bool PdfReady => _kind == BookKind.Pdf && _words != null && _wordsPage == _page && _pageW > 0 && _image.Bounds.Width > 0;

    private int WordAt(Point p, bool nearestAnywhere)
    {
        if (!PdfReady || _words!.Count == 0) return -1;
        var x = p.X * _pageW / _image.Bounds.Width;
        var y = p.Y * _pageH / _image.Bounds.Height;
        var best = -1;
        var bestD = double.MaxValue;
        for (var i = 0; i < _words.Count; i++)
        {
            var w = _words[i];
            var dx = x < w.L ? w.L - x : x > w.R ? x - w.R : 0;
            var dy = y < w.T ? w.T - y : y > w.B ? y - w.B : 0;
            var d = dx * dx + dy * dy * 4; // stay on the same line first
            if (d < bestD) { bestD = d; best = i; }
        }
        return nearestAnywhere || bestD < 30 * 30 ? best : -1;
    }

    private void BeginPdfSelection(Point p)
    {
        if (!PdfReady) return;
        if (_words!.Count == 0) { _statusText.Text = "This page has no text to highlight (it is a picture)."; return; }
        var at = WordAt(p, false);
        if (at < 0) return;
        _selBlock = -1;
        _selAnchor = at;
        _selecting = true;
        SetPdfSel(at);
    }

    private void ExtendPdfSelection(Point p)
    {
        var at = WordAt(p, true);
        if (at >= 0) SetPdfSel(at);
    }

    private void SetPdfSel(int to)
    {
        _selA = Math.Min(_selAnchor, to);
        _selB = Math.Max(_selAnchor, to) + 1;
        _hasSel = true;
        _selText = string.Join(" ", _words!.Skip(_selA).Take(_selB - _selA).Select(w => w.Text));
        DrawPdfHighlights();
    }

    private void DrawPdfHighlights()
    {
        _hlCanvas.Children.Clear();
        if (!PdfReady) return;
        var sx = _image.Bounds.Width / _pageW;
        var sy = _image.Bounds.Height / _pageH;
        void Mark(int a, int b, string hex)
        {
            for (var i = Math.Max(0, a); i < Math.Min(_words!.Count, b); i++)
            {
                var w = _words[i];
                var r = new Rectangle { Width = (w.R - w.L) * sx + 3, Height = (w.B - w.T) * sy + 3, Fill = Brush(hex) };
                Canvas.SetLeft(r, w.L * sx - 1.5);
                Canvas.SetTop(r, w.T * sy - 1.5);
                _hlCanvas.Children.Add(r);
            }
        }
        foreach (var h in _highlights.ForPage(_key, _page).Where(h => h.Block == -1))
        {
            Mark(h.Start, h.End, HighlightColors.Tint(h.Color));
            if (string.IsNullOrWhiteSpace(h.Note) || h.End - 1 >= _words!.Count || h.End < 1) continue;
            var last = _words[h.End - 1];
            var icon = new TextBlock { Text = "✎", Foreground = Brush("#5B8DEF"), FontSize = Math.Max(10, (last.B - last.T) * sy) };
            Canvas.SetLeft(icon, last.R * sx + 2);
            Canvas.SetTop(icon, last.T * sy - 2);
            _hlCanvas.Children.Add(icon);
        }
        if (_hasSel && _selBlock == -1) Mark(_selA, _selB, HighlightColors.Selection);
    }

    // ---------- Toolbar, notes, tapping a highlight ----------

    // Called first by the page tap handlers. True = the tap was used here.
    private bool HighlightTap(TappedEventArgs e)
    {
        if ((DateTime.UtcNow - _selEndedAt).TotalMilliseconds < 400) return true; // the finger lifting after a selection
        if (_hlToolbar.IsVisible) { CloseToolbar(); return true; }
        Highlight? hit = null;
        if (_kind == BookKind.Epub && e.Source is TextBlock tb && tb.Tag is int block)
            hit = _highlights.At(_key, _page, block, LetterAt(tb, e.GetPosition(tb)));
        else if (_kind == BookKind.Pdf)
        {
            var w = WordAt(e.GetPosition(_image), false);
            if (w >= 0) hit = _highlights.At(_key, _page, -1, w);
        }
        if (hit == null) return false;
        ShowToolbar(hit);
        return true;
    }

    private void ShowToolbar(Highlight? existing)
    {
        _editing = existing;
        _hlDelete.IsVisible = existing != null;
        _hlToolbar.IsVisible = true;
    }

    private void CloseToolbar()
    {
        _hlToolbar.IsVisible = false;
        _editing = null;
        ClearSelection();
        RepaintHighlights();
    }

    private void RepaintHighlights()
    {
        if (_kind == BookKind.Epub) RepaintEpub(); else DrawPdfHighlights();
    }

    // Makes the highlight from the current selection (if new) in the given color.
    private Highlight? Commit(int color)
    {
        if (_editing != null)
        {
            _editing.Color = color;
            if (!_highlights.Save()) _statusText.Text = "Could not save the highlight.";
            return _editing;
        }
        if (!_hasSel) return null;
        var h = new Highlight { Page = _page, Block = _selBlock, Start = _selA, End = _selB, Text = _selText, Color = color };
        if (!_highlights.Add(_key, h)) _statusText.Text = "Could not save the highlight.";
        return h;
    }

    private void ApplyColor(int color)
    {
        Commit(color);
        CloseToolbar();
    }

    private void OpenNote()
    {
        var h = _editing ?? Commit(0);
        if (h == null) { CloseToolbar(); return; }
        _editing = h;
        _hasSel = false;
        _hlToolbar.IsVisible = false;
        RepaintHighlights();
        _noteQuote.Text = "\"" + h.Text + "\"";
        _noteBox.Text = h.Note;
        _noteSheet.IsVisible = true;
        _noteBox.Focus();
    }

    // A new page or chapter: an unfinished selection does not carry over.
    private void DropSelection()
    {
        if (!_hlToolbar.IsVisible && !_hasSel) return;
        _hlToolbar.IsVisible = false;
        _editing = null;
        ClearSelection();
    }

    private void HideHighlightUi()
    {
        CancelHold();
        _hlToolbar.IsVisible = false;
        _noteSheet.IsVisible = false;
        _hlPanel.IsVisible = false;
        _editing = null;
        ClearSelection();
        _hlCanvas.Children.Clear();
    }

    // ---------- Highlights and notes panel ----------

    private void OpenHighlightsPanel()
    {
        if (!BookOpen) return;
        CloseToolbar();
        SetChrome(false);
        _hlFilter = HighlightStore.FilterAll;
        BuildHighlightsList();
        _hlPanel.IsVisible = true;
    }

    private string WhereOf(Highlight h) =>
        _kind == BookKind.Epub && _epub != null && h.Page < _epub.Chapters.Count
            ? _epub.Chapters[h.Page].Title
            : $"Page {h.Page + 1}";

    private void BuildHighlightsList()
    {
        var p = Palettes.For(_settings.Theme);
        for (var i = 0; i < _hlFilterBtns.Length; i++)
        {
            _hlFilterBtns[i].Background = Brush(i == _hlFilter ? p.Sel : p.Chip);
            _hlFilterBtns[i].Foreground = Brush(i == _hlFilter ? "#F2F2F2" : p.Mu);
        }
        var all = _highlights.ForBook(_key);
        _hlCount.Text = $"{all.Count} saved";
        var list = HighlightStore.Filter(all, _hlFilter);
        _hlList.Children.Clear();
        if (list.Count == 0)
        {
            _hlList.Children.Add(new TextBlock
            {
                Text = all.Count == 0 ? "Press and hold a word, drag to the last word, then pick a color." : "Nothing here with this filter.",
                Foreground = Brush(p.Mu), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 12)
            });
            return;
        }
        foreach (var h in list)
        {
            var body = new StackPanel { Spacing = 4 };
            body.Children.Add(new TextBlock { Text = "\"" + h.Text + "\"", Foreground = Brush(p.Tx), TextWrapping = TextWrapping.Wrap, FontSize = 14 });
            if (!string.IsNullOrWhiteSpace(h.Note))
                body.Children.Add(new TextBlock { Text = "Note: " + h.Note, Foreground = Brush("#9FB6E8"), TextWrapping = TextWrapping.Wrap, FontSize = 12 });
            var foot = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            foot.Children.Add(new TextBlock { Text = WhereOf(h), Foreground = Brush(p.Mu), FontSize = 11, TextTrimming = TextTrimming.CharacterEllipsis });
            var jump = new TextBlock { Text = "Jump ›", Foreground = Brush(p.Mu), FontSize = 11 };
            Grid.SetColumn(jump, 1);
            foot.Children.Add(jump);
            body.Children.Add(foot);
            var card = new Button
            {
                Content = new Border
                {
                    BorderBrush = Brush(HighlightColors.Hex[Math.Clamp(h.Color, 0, 3)]),
                    BorderThickness = new Thickness(3, 0, 0, 0),
                    Padding = new Thickness(10, 8),
                    Child = body
                },
                Background = Brush(p.Bar),
                Padding = new Thickness(0),
                CornerRadius = new CornerRadius(0),
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch
            };
            var target = h;
            card.Click += async (_, _) => await JumpToHighlightAsync(target);
            _hlList.Children.Add(card);
        }
    }

    private async Task JumpToHighlightAsync(Highlight h)
    {
        _hlPanel.IsVisible = false;
        if (_kind == BookKind.Epub)
        {
            if (h.Page != _page) await GoToAsync(h.Page);
            await Task.Delay(60);
            var tb = _epubPanel.Children.OfType<TextBlock>().FirstOrDefault(t => t.Tag is int i && i == h.Block);
            if (tb != null) _epubScroll.Offset = new Vector(0, Math.Max(0, tb.Bounds.Y - 24));
        }
        else
        {
            await GoToAsync(h.Page);
        }
    }
}
