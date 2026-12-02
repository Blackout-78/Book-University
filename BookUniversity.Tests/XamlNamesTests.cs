using System.Text.RegularExpressions;
using Xunit;

namespace BookUniversity.Tests;

public class XamlNamesTests
{
    private static string Root()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "BookUniversity.Android", "MobileView.axaml"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("repo root not found");
    }

    // Crash seen in v0.8.0: code looked up controls the XAML no longer had, so the app died at startup.
    [Fact]
    public void EveryFindControlName_ExistsInXaml()
    {
        var dir = Path.Combine(Root(), "BookUniversity.Android");
        var code = string.Join("\n", Directory.GetFiles(dir, "MobileView*.cs").Select(File.ReadAllText));
        var xaml = File.ReadAllText(Path.Combine(dir, "MobileView.axaml"));
        var wanted = Regex.Matches(code, "FindControl<\\w+>\\(\"(\\w+)\"\\)").Select(m => m.Groups[1].Value).Distinct();
        var have = Regex.Matches(xaml, "x:Name=\"(\\w+)\"").Select(m => m.Groups[1].Value).ToHashSet();
        var missing = wanted.Where(n => !have.Contains(n)).ToList();
        Assert.True(missing.Count == 0, "Missing in XAML: " + string.Join(", ", missing));
    }

    [Fact]
    public void IndexedSettingsButtons_ExistInXaml()
    {
        var xaml = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        for (var i = 0; i < 5; i++) Assert.Contains($"x:Name=\"SetArrow{i}\"", xaml);
        for (var i = 0; i < 3; i++) Assert.Contains($"x:Name=\"SizeBtn{i}\"", xaml);
    }

    [Fact]
    public void MobileView_HasNoDynamicResourceAliases()
    {
        // A <DynamicResource x:Key=...> in Resources crashes at startup (InvalidCastException on IBrush).
        var xaml = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        Assert.DoesNotContain("<DynamicResource", xaml);
    }

    [Fact]
    public void XamlNames_AreUnique()
    {
        // A duplicate x:Name stops the page from loading.
        var xaml = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        var names = Regex.Matches(xaml, "x:Name=\"(\\w+)\"").Select(m => m.Groups[1].Value).ToList();
        var dupes = names.GroupBy(n => n).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(dupes.Count == 0, "Duplicate x:Name: " + string.Join(", ", dupes));
    }

    [Fact]
    public void Buttons_CenterTheirTextVertically()
    {
        // Without this style the label sits at the top of every button.
        var xaml = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        foreach (var kind in new[] { "Button", "ToggleButton" })
            Assert.Matches("<Style Selector=\"" + kind + "\">\\s*<Setter Property=\"VerticalContentAlignment\" Value=\"Center\" />", xaml);
    }

    [Fact]
    public void Settings_UsesSwitchesAndPreview()
    {
        var xaml = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        foreach (var n in new[] { "TapEdgesSwitch", "VolumeKeysSwitch", "SetKeepOn" })
            Assert.Matches("<ToggleSwitch x:Name=\"" + n + "\"", xaml);
        foreach (var n in new[] { "PvPrev", "PvNext", "PvPill", "PvLine", "OverlayRow", "ReaderTopBar", "ReaderToolsBar", "ReaderSliderBar" })
            Assert.Contains("x:Name=\"" + n + "\"", xaml);
    }

    [Fact]
    public void BothApps_DefineEveryIconAndBrushTheScreensUse()
    {
        // The desktop app shows the same screens, so it needs the same icon and brush resources as the phone app.
        var view = File.ReadAllText(Path.Combine(Root(), "BookUniversity.Android", "MobileView.axaml"));
        var keys = Regex.Matches(view, "\\{(?:Static|Dynamic)Resource (\\w+)\\}").Select(m => m.Groups[1].Value)
            .Where(k => k.StartsWith("Icon") || k.StartsWith("Bu")).Distinct().ToList();
        Assert.NotEmpty(keys);
        foreach (var app in new[] { Path.Combine("BookUniversity", "App.axaml"), Path.Combine("BookUniversity.Android", "MobileApp.axaml") })
        {
            var x = File.ReadAllText(Path.Combine(Root(), app));
            var missing = keys.Where(k => !x.Contains("x:Key=\"" + k + "\"")).ToList();
            Assert.True(missing.Count == 0, app + " is missing: " + string.Join(", ", missing));
        }
    }
}
