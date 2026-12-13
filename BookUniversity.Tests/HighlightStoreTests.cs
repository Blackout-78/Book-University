using Xunit;

namespace BookUniversity.Tests;

public class HighlightStoreTests
{
    private static string TempFile() => Path.Combine(Path.GetTempPath(), "bu-hl-" + Guid.NewGuid().ToString("N") + ".json");

    [Fact]
    public void Add_SavesAndLoadsBack()
    {
        var f = TempFile();
        var s = new HighlightStore(f);
        Assert.True(s.Add("book", new Highlight { Page = 2, Block = 1, Start = 5, End = 12, Text = "the men", Color = 1, Note = "hi" }));
        var again = new HighlightStore(f).ForBook("book");
        Assert.Single(again);
        Assert.Equal("the men", again[0].Text);
        Assert.Equal(1, again[0].Color);
        Assert.Equal("hi", again[0].Note);
    }

    [Fact]
    public void Add_ReplacesOverlap_KeepsOthers()
    {
        var s = new HighlightStore(TempFile());
        s.Add("b", new Highlight { Page = 0, Block = 0, Start = 0, End = 10 });
        s.Add("b", new Highlight { Page = 0, Block = 1, Start = 0, End = 10 });
        s.Add("b", new Highlight { Page = 0, Block = 0, Start = 5, End = 15, Color = 3 });
        var l = s.ForBook("b");
        Assert.Equal(2, l.Count);
        Assert.Contains(l, h => h.Block == 0 && h.Color == 3);
    }

    [Fact]
    public void At_FindsHighlightUnderLetter()
    {
        var s = new HighlightStore(TempFile());
        s.Add("b", new Highlight { Page = 1, Block = -1, Start = 3, End = 6 });
        Assert.NotNull(s.At("b", 1, -1, 5));
        Assert.Null(s.At("b", 1, -1, 6));
        Assert.Null(s.At("b", 0, -1, 4));
    }

    [Fact]
    public void Remove_DeletesById()
    {
        var s = new HighlightStore(TempFile());
        var h = new Highlight { Start = 0, End = 2 };
        s.Add("b", h);
        s.Remove("b", h.Id);
        Assert.Empty(s.ForBook("b"));
    }

    [Fact]
    public void Filter_SplitsHighlightsAndNotes()
    {
        var list = new[] { new Highlight(), new Highlight { Note = "x" } };
        Assert.Equal(2, HighlightStore.Filter(list, HighlightStore.FilterAll).Count);
        Assert.Single(HighlightStore.Filter(list, HighlightStore.FilterHighlights));
        Assert.Equal("x", HighlightStore.Filter(list, HighlightStore.FilterNotes)[0].Note);
    }

    [Fact]
    public void WordBounds_GrowsToWholeWords()
    {
        const string t = "Every man knew the others";
        var (s, e) = HighlightStore.WordBounds(t, 2, 7);
        Assert.Equal("Every man", t[s..e]);
        (s, e) = HighlightStore.WordBounds(t, 23, 11);
        Assert.Equal("knew the others", t[s..e]);
    }

    [Fact]
    public void Segments_CoverWholeTextInOrder()
    {
        var seg = HighlightStore.Segments(10, new List<(int, int, int)> { (2, 5, 0), (4, 7, -2) });
        Assert.Equal(new (int, int, int)[] { (0, 2, -1), (2, 4, 0), (4, 7, -2), (7, 10, -1) }, seg);
        Assert.Empty(HighlightStore.Segments(0, new List<(int, int, int)>()));
    }

    [Fact]
    public void Tint_IsSeeThrough()
    {
        Assert.Equal("#70E9C14A", HighlightColors.Tint(0));
        Assert.Equal("#70C8504A", HighlightColors.Tint(9));
    }
}
