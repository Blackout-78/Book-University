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

    [Fact]
    public void ArrowDefaults_AreEdgesMediumOff()
    {
        var s = new ReaderSettings(Temp());
        Assert.Equal(PageArrows.Edges, s.Arrows);
        Assert.Equal(ArrowSize.Medium, s.Size);
        Assert.False(s.TapEdges);
        Assert.False(s.VolumeKeys);
    }

    [Fact]
    public void ArrowSettings_RoundTrip()
    {
        var p = Temp();
        new ReaderSettings(p) { Arrows = PageArrows.Corners, Size = ArrowSize.Large, TapEdges = true, VolumeKeys = true }.Save();
        var r = new ReaderSettings(p);
        Assert.Equal(PageArrows.Corners, r.Arrows);
        Assert.Equal(ArrowSize.Large, r.Size);
        Assert.True(r.TapEdges);
        Assert.True(r.VolumeKeys);
    }

    [Fact]
    public void OldFileWithoutArrowFields_UsesDefaults()
    {
        var p = Temp();
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, "{\"Theme\":1,\"Brightness\":50}");
        var s = new ReaderSettings(p);
        Assert.Equal(AppTheme.Light, s.Theme);
        Assert.Equal(PageArrows.Edges, s.Arrows);
        Assert.Equal(ArrowSize.Medium, s.Size);
    }

    [Fact]
    public void UnknownArrowValue_FallsBackToDefault()
    {
        var p = Temp();
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, "{\"Arrows\":99,\"Size\":-3}");
        var s = new ReaderSettings(p);
        Assert.Equal(PageArrows.Edges, s.Arrows);
        Assert.Equal(ArrowSize.Medium, s.Size);
    }

    [Fact]
    public void EpubText_Defaults_Clamp_And_RoundTrip()
    {
        var p = Temp();
        var s = new ReaderSettings(p);
        Assert.Equal(18, s.EpubFontSize);
        Assert.True(s.EpubSerif);
        s.EpubFontSize = 99;
        Assert.Equal(32, s.EpubFontSize);
        s.EpubFontSize = 1;
        Assert.Equal(12, s.EpubFontSize);
        s.EpubFontSize = 22;
        s.EpubSerif = false;
        s.Save();
        var r = new ReaderSettings(p);
        Assert.Equal(22, r.EpubFontSize);
        Assert.False(r.EpubSerif);
    }

    [Fact]
    public void OldFile_WithoutEpubFields_UsesDefaults()
    {
        var p = Temp();
        Directory.CreateDirectory(Path.GetDirectoryName(p)!);
        File.WriteAllText(p, "{\"Brightness\":70}");
        var s = new ReaderSettings(p);
        Assert.Equal(70, s.Brightness);
        Assert.Equal(18, s.EpubFontSize);
        Assert.True(s.EpubSerif);
    }
}
