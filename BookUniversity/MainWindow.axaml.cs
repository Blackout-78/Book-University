using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace BookUniversity;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        AvaloniaXamlLoader.Load(this);
        var root = this.FindControl<MobileView>("Root")!;
        KeyDown += (_, e) => { if (root.HandleKey(e.Key)) e.Handled = true; };
    }
}
