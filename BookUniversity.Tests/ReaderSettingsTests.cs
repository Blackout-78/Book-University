using Xunit;

namespace BookUniversity.Tests;

public class ReaderSettingsTests
{
    private static string Temp() => Path.Combine(Path.GetTempPath(), "bu-" + Guid.NewGuid().ToString("N"), "s.json");

    [Fact]
    public void Defaults_WhenFileMissing()
    {
        var s = new ReaderSettings(Temp());
        Assert.Equal(AppTheme.Night, s.Theme);
        Assert.Equal(100, s.Brightness);
        Assert.False(s.KeepScreenOn);
        Assert.False(s.GetInvert("book"));
    }

    [Fact]
    public void RoundTrip_PersistsValues()
    {
        var p = Temp();
        var s = new ReaderSettings(p) { Theme = AppTheme.Light, Brightness = 60, KeepScreenOn = true };
        s.SetInvert("a", true);
        s.Save();
        var r = new ReaderSettings(p);
        Assert.Equal(AppTheme.Light, r.Theme);
        Assert.Equal(60, r.Brightness);
        Assert.True(r.KeepScreenOn);
        Assert.True(r.GetInvert("a"));
        Assert.False(r.GetInvert("b"));
    }

    [Fact]
    public void CorruptFile_FallsBackToDefaults()
    {
        var p = Temp();
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, "{not json");
        var s = new ReaderSettings(p);
        Assert.Equal(AppTheme.Night, s.Theme);
        Assert.Equal(100, s.Brightness);
    }

    [Fact]
    public void Brightness_ClampedTo20And100()
    {
        var s = new ReaderSettings(Temp());
        s.Brightness = 5;
        Assert.Equal(20, s.Brightness);
        s.Brightness = 500;
        Assert.Equal(100, s.Brightness);
    }
}
