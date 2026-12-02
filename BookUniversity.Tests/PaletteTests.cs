using Xunit;

namespace BookUniversity.Tests;

public class PaletteTests
{
    [Fact]
    public void Contrast_BlackOnWhite_Is21() =>
        Assert.InRange(Palettes.Contrast("#000000", "#FFFFFF"), 20.99, 21.01);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Text_AndMuted_AreReadable(bool light)
    {
        var p = Palettes.For(light ? AppTheme.Light : AppTheme.Night);
        Assert.True(Palettes.Contrast(p.Tx, p.Bg) >= 4.5, "Tx on Bg");
        Assert.True(Palettes.Contrast(p.Tx, p.Bar) >= 4.5, "Tx on Bar");
        Assert.True(Palettes.Contrast(p.Mu, p.Bg) >= 4.5, "Mu on Bg");
        Assert.True(Palettes.Contrast(p.Mu, p.Bar) >= 4.5, "Mu on Bar");
        Assert.True(Palettes.Contrast("#FFFFFF", p.Sel) >= 4.5, "White on Sel");
    }
}
