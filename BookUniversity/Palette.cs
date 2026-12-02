using System;
using System.Globalization;

namespace BookUniversity;

internal sealed record Palette(string Bg, string Bar, string Sheet, string Tx, string Mu, string Ln, string Chip, string Sel, string Fill);

internal static class Palettes
{
    private static readonly Palette Night =
        new("#000000", "#0A0A0A", "#111111", "#F2F2F2", "#9A9A9A", "#1C1C1C", "#1C1C1C", "#2A326F", "#313A82");

    private static readonly Palette Light =
        new("#F2F2F2", "#FFFFFF", "#FFFFFF", "#111111", "#5C5C5C", "#DCDCDC", "#E6E6E6", "#2A326F", "#2A326F");

    public static Palette For(AppTheme t) => t == AppTheme.Light ? Light : Night;

    // WCAG contrast ratio between two #RRGGBB colors.
    public static double Contrast(string hexA, string hexB)
    {
        var a = Luminance(hexA);
        var b = Luminance(hexB);
        var hi = Math.Max(a, b);
        var lo = Math.Min(a, b);
        return (hi + 0.05) / (lo + 0.05);
    }

    private static double Luminance(string hex)
    {
        var h = hex.TrimStart('#');
        double Ch(int i)
        {
            var v = int.Parse(h.Substring(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return v <= 0.03928 ? v / 12.92 : Math.Pow((v + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Ch(0) + 0.7152 * Ch(2) + 0.0722 * Ch(4);
    }
}
