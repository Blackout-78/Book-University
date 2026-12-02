using System;

namespace BookUniversity;

internal enum PageArrows { Off, Edges, Pill, Slider, Corners }
internal enum ArrowSize { Small, Medium, Large }

internal static class PageNav
{
    public static int Target(int current, int delta, int count) =>
        count <= 0 ? 0 : Math.Clamp(current + delta, 0, count - 1);

    // -1 = left edge (previous), 1 = right edge (next), 0 = middle.
    public static int EdgeZone(double x, double width)
    {
        if (width <= 0) return 0;
        var f = x / width;
        return f < 0.22 ? -1 : f > 0.78 ? 1 : 0;
    }

    public static int ArrowPx(ArrowSize s) => s switch { ArrowSize.Small => 44, ArrowSize.Large => 68, _ => 56 };
}
