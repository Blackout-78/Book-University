using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Layout;
using Avalonia.Media;

namespace BookUniversity;

public partial class MobileView
{
    private Control _readerTopBar = null!, _readerToolsBar = null!, _readerSliderBar = null!;
    private Control _overlayRow = null!, _pvPrev = null!, _pvNext = null!, _pvPill = null!, _pvLine = null!;
    private Button _ovPrev = null!, _ovNext = null!;
    private ProgressBar _ovLine = null!;
    private bool _chrome = true, _readerWasOpen;

    private void InitChrome()
    {
        _readerTopBar = this.FindControl<Control>("ReaderTopBar")!;
        _readerToolsBar = this.FindControl<Control>("ReaderToolsBar")!;
        _readerSliderBar = this.FindControl<Control>("ReaderSliderBar")!;
        _overlayRow = this.FindControl<Control>("OverlayRow")!;
        _ovPrev = this.FindControl<Button>("OvPrev")!;
        _ovNext = this.FindControl<Button>("OvNext")!;
        _ovLine = this.FindControl<ProgressBar>("OvLine")!;
        _pvPrev = this.FindControl<Control>("PvPrev")!;
        _pvNext = this.FindControl<Control>("PvNext")!;
        _pvPill = this.FindControl<Control>("PvPill")!;
        _pvLine = this.FindControl<Control>("PvLine")!;
        // More cover columns when the window is wider (3 on a phone, more on a computer). Cover size stays the same.
        var list = this.FindControl<ItemsControl>("LibList")!;
        list.SizeChanged += (_, e) =>
        {
            var grid = list.GetVisualDescendants().OfType<UniformGrid>().FirstOrDefault();
            if (grid != null) grid.Columns = Math.Max(3, (int)(e.NewSize.Width / 120));
        };
        _ovPrev.Click += async (_, _) => await TurnAsync(-1);
        _ovNext.Click += async (_, _) => await TurnAsync(1);
    }

    // Bars (top bar, slider row, tools) are hidden while reading; tap the middle of the page to show them.
    private void SetChrome(bool show)
    {
        _chrome = show;
        _readerTopBar.IsVisible = show;
        _readerToolsBar.IsVisible = show;
        _readerSliderBar.IsVisible = show;
        if (!show) _searchPanel.IsVisible = false;
        ApplyArrows();
    }

    // Arrow buttons are see-through (45%) so the page shows under them.
    private IBrush Seethrough()
    {
        var c = Color.Parse(Palettes.For(_settings.Theme).Bar);
        return new SolidColorBrush(Color.FromArgb(115, c.R, c.G, c.B));
    }

    // Small copy of the reader on the Settings page: shows the chosen arrow style and size.
    private void UpdatePreview()
    {
        if (_pvPrev == null) return;
        var st = _settings.Arrows;
        var px = PageNav.ArrowPx(_settings.Size) * 0.7;
        var edge = st == PageArrows.Edges;
        var buttons = st == PageArrows.Edges || st == PageArrows.Corners || st == PageArrows.Slider;
        _pvPrev.IsVisible = _pvNext.IsVisible = buttons;
        _pvLine.IsVisible = st == PageArrows.Slider;
        _pvPill.IsVisible = st == PageArrows.Pill;
        var bg = Seethrough();
        foreach (var (b, left) in new[] { ((Border)_pvPrev, true), ((Border)_pvNext, false) })
        {
            b.Width = edge ? px * 0.6 : px;
            b.Height = edge ? px * 1.8 : px;
            b.Background = bg;
            b.HorizontalAlignment = left ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            b.VerticalAlignment = edge ? VerticalAlignment.Center : VerticalAlignment.Bottom;
            b.Margin = edge ? new Thickness(0) : new Thickness(8);
            b.CornerRadius = edge ? (left ? new CornerRadius(0, 8, 8, 0) : new CornerRadius(8, 0, 0, 8)) : new CornerRadius(8);
            b.BorderThickness = edge ? (left ? new Thickness(0, 1, 1, 1) : new Thickness(1, 1, 0, 1)) : new Thickness(1);
            if (b.Child is TextBlock tb) tb.FontSize = px * 0.55;
        }
        ((Border)_pvPill).Background = bg;
        _pvLine.Margin = new Thickness(px + 20, 0, px + 20, 8 + px / 2 - 2);
    }

    // Keyboard on the computer: arrows, Page Up/Down and Space turn pages, Esc goes back, Space plays or pauses audio.
    public bool HandleKey(Key key)
    {
        if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is TextBox) return false;
        if (_readerRoot.IsVisible)
        {
            switch (key)
            {
                case Key.Right: case Key.PageDown: case Key.Space: _ = TurnAsync(1); return true;
                case Key.Left: case Key.PageUp: _ = TurnAsync(-1); return true;
                case Key.Escape: ShowTab(_libraryRoot); return true;
            }
        }
        else if (_audioRoot.IsVisible)
        {
            if (key == Key.Space) { TogglePlay(); return true; }
            if (key == Key.Escape) { ShowTab(_libraryRoot); return true; }
        }
        return false;
    }
}
