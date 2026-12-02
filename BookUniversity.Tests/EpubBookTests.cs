using System.IO.Compression;
using System.Text;
using BookUniversity;
using Xunit;

public class EpubBookTests
{
    private static byte[] Make(string opfDir, string metadata, string manifest, string spine, Dictionary<string, string> files, Dictionary<string, byte[]>? bin = null)
    {
        var ms = new MemoryStream();
        using (var z = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Add(string path, byte[] data) { var e = z.CreateEntry(path); using var s = e.Open(); s.Write(data); }
            var opfPath = (opfDir.Length > 0 ? opfDir + "/" : "") + "content.opf";
            Add("META-INF/container.xml", Encoding.UTF8.GetBytes($"<container><rootfiles><rootfile full-path=\"{opfPath}\"/></rootfiles></container>"));
            Add(opfPath, Encoding.UTF8.GetBytes($"<package xmlns=\"http://www.idpf.org/2007/opf\"><metadata xmlns:dc=\"http://purl.org/dc/elements/1.1/\">{metadata}</metadata><manifest>{manifest}</manifest><spine>{spine}</spine></package>"));
            foreach (var (p, t) in files) Add((opfDir.Length > 0 ? opfDir + "/" : "") + p, Encoding.UTF8.GetBytes(t));
            if (bin != null) foreach (var (p, b) in bin) Add((opfDir.Length > 0 ? opfDir + "/" : "") + p, b);
        }
        ms.Position = 0;
        return ms.ToArray();
    }

    private static EpubBook Open(byte[] b) => EpubBook.Open(new MemoryStream(b));
    private const string Item1 = "<item id=\"c1\" href=\"c1.xhtml\" media-type=\"application/xhtml+xml\"/>";
    private const string Item2 = "<item id=\"c2\" href=\"c2.xhtml\" media-type=\"application/xhtml+xml\"/>";

    [Fact]
    public void Title_And_SpineOrder()
    {
        var b = Open(Make("", "<dc:title>My Book</dc:title>", Item1 + Item2, "<itemref idref=\"c2\"/><itemref idref=\"c1\"/>",
            new() { ["c1.xhtml"] = "<p>one</p>", ["c2.xhtml"] = "<p>two</p>" }));
        Assert.Equal("My Book", b.Title);
        Assert.Equal(new[] { "two", "one" }, b.Chapters.Select(c => c.Blocks[0].Text));
    }

    [Fact]
    public void Headings_Paragraphs_Entities()
    {
        var b = Open(Make("", "<dc:title>T</dc:title>", Item1, "<itemref idref=\"c1\"/>",
            new() { ["c1.xhtml"] = "<html><body><h1>CHAPTER II</h1><p>Tom &amp; Jerry&nbsp;said   hi.</p><p>Second</p></body></html>" }));
        var blocks = b.Chapters[0].Blocks;
        Assert.Equal(3, blocks.Count);
        Assert.True(blocks[0].Heading);
        Assert.Equal("CHAPTER II", blocks[0].Text);
        Assert.False(blocks[1].Heading);
        Assert.Equal("Tom & Jerry said hi.", blocks[1].Text);
        Assert.Equal("CHAPTER II", b.Chapters[0].Title);
    }

    [Fact]
    public void ChapterTitle_FallsBack_ToNumber()
    {
        var b = Open(Make("", "<dc:title>T</dc:title>", Item1 + Item2, "<itemref idref=\"c1\"/><itemref idref=\"c2\"/>",
            new() { ["c1.xhtml"] = "<p>a</p>", ["c2.xhtml"] = "<p>b</p>" }));
        Assert.Equal("Chapter 2", b.Chapters[1].Title);
    }

    [Fact]
    public void ScriptsAndStyles_Removed()
    {
        var b = Open(Make("", "<dc:title>T</dc:title>", Item1, "<itemref idref=\"c1\"/>",
            new() { ["c1.xhtml"] = "<html><head><title>x</title><style>p{color:red}</style></head><body><script>var a=1;</script><p>Real</p><!-- hidden --></body></html>" }));
        Assert.Single(b.Chapters[0].Blocks);
        Assert.Equal("Real", b.Chapters[0].Blocks[0].Text);
    }

    [Fact]
    public void NonLinear_And_Missing_Skipped()
    {
        var b = Open(Make("", "<dc:title>T</dc:title>", Item1 + Item2 + "<item id=\"c3\" href=\"gone.xhtml\" media-type=\"application/xhtml+xml\"/>",
            "<itemref idref=\"c1\"/><itemref idref=\"c2\" linear=\"no\"/><itemref idref=\"c3\"/><itemref idref=\"nope\"/>",
            new() { ["c1.xhtml"] = "<p>a</p>", ["c2.xhtml"] = "<p>b</p>" }));
        Assert.Single(b.Chapters);
    }

    [Fact]
    public void Subfolders_DotDot_And_UrlEncoding_Resolve()
    {
        var b = Open(Make("OEBPS", "<dc:title>T</dc:title>",
            "<item id=\"c1\" href=\"text/ch%201.xhtml\" media-type=\"application/xhtml+xml\"/><item id=\"c2\" href=\"text/../c2.xhtml\" media-type=\"application/xhtml+xml\"/>",
            "<itemref idref=\"c1\"/><itemref idref=\"c2\"/>",
            new() { ["text/ch 1.xhtml"] = "<p>one</p>", ["c2.xhtml"] = "<p>two</p>" }));
        Assert.Equal(2, b.Chapters.Count);
    }

    [Fact]
    public void Cover_FromProperties()
    {
        var b = Open(Make("", "<dc:title>T</dc:title>", Item1 + "<item id=\"img\" href=\"cover.jpg\" media-type=\"image/jpeg\" properties=\"cover-image\"/>",
            "<itemref idref=\"c1\"/>", new() { ["c1.xhtml"] = "<p>a</p>" }, new() { ["cover.jpg"] = new byte[] { 1, 2, 3 } }));
        Assert.Equal(new byte[] { 1, 2, 3 }, b.CoverBytes);
    }

    [Fact]
    public void Cover_FromMetaName()
    {
        var b = Open(Make("", "<dc:title>T</dc:title><meta name=\"cover\" content=\"img\"/>", Item1 + "<item id=\"img\" href=\"cover.png\" media-type=\"image/png\"/>",
            "<itemref idref=\"c1\"/>", new() { ["c1.xhtml"] = "<p>a</p>" }, new() { ["cover.png"] = new byte[] { 9 } }));
        Assert.Equal(new byte[] { 9 }, b.CoverBytes);
    }

    [Fact]
    public void NoCover_IsNull_And_NoTitle_IsUntitled()
    {
        var b = Open(Make("", "", Item1, "<itemref idref=\"c1\"/>", new() { ["c1.xhtml"] = "<p>a</p>" }));
        Assert.Null(b.CoverBytes);
        Assert.Equal("Untitled", b.Title);
    }

    [Fact]
    public void Garbage_Throws() =>
        Assert.Throws<InvalidDataException>(() => EpubBook.Open(new MemoryStream(Encoding.UTF8.GetBytes("this is not a zip file at all"))));

    [Fact]
    public void NoReadableChapters_Throws() =>
        Assert.Throws<InvalidDataException>(() => Open(Make("", "<dc:title>T</dc:title>", Item1, "<itemref idref=\"c1\"/>", new() { ["c1.xhtml"] = "<html><body></body></html>" })));
}
