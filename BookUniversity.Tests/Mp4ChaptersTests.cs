using System.Buffers.Binary;
using System.Text;
using BookUniversity;
using Xunit;

public class Mp4ChaptersTests
{
    private static byte[] Atom(string type, byte[] body)
    {
        var b = new byte[8 + body.Length];
        BinaryPrimitives.WriteUInt32BigEndian(b, (uint)b.Length);
        Encoding.ASCII.GetBytes(type).CopyTo(b, 4);
        body.CopyTo(b, 8);
        return b;
    }

    private static byte[] Chpl(params (string Title, long Ms)[] ch)
    {
        var m = new MemoryStream();
        m.Write(new byte[] { 1, 0, 0, 0, 0, 0, 0, 0 }); // version 1, flags, reserved
        m.WriteByte((byte)ch.Length);
        foreach (var (t, ms) in ch)
        {
            var ts = new byte[8];
            BinaryPrimitives.WriteUInt64BigEndian(ts, (ulong)(ms * 10_000));
            m.Write(ts);
            var tb = Encoding.UTF8.GetBytes(t);
            m.WriteByte((byte)tb.Length);
            m.Write(tb);
        }
        return Atom("chpl", m.ToArray());
    }

    private static byte[] File(byte[] udtaBody) =>
        Atom("ftyp", new byte[8]).Concat(Atom("mdat", new byte[100])).Concat(Atom("moov", Atom("udta", udtaBody))).ToArray();

    [Fact]
    public void Reads_Three_Chapters()
    {
        var f = File(Chpl(("Intro", 0), ("Part One", 60_000), ("", 3_600_000)));
        var r = Mp4Chapters.Read(new MemoryStream(f));
        Assert.Equal(3, r.Count);
        Assert.Equal(new AudioChapter("Part One", 60_000), r[1]);
        Assert.Equal("Chapter 3", r[2].Title);
        Assert.Equal(3_600_000, r[2].StartMs);
    }

    [Fact]
    public void NoChpl_IsEmpty() => Assert.Empty(Mp4Chapters.Read(new MemoryStream(File(Atom("free", new byte[4])))));

    [Fact]
    public void Truncated_IsEmpty()
    {
        var f = File(Chpl(("Intro", 0), ("Two", 5000)));
        Assert.Empty(Mp4Chapters.Read(new MemoryStream(f.Take(f.Length - 5).ToArray())));
    }

    [Fact]
    public void NotMp4_IsEmpty() => Assert.Empty(Mp4Chapters.Read(new MemoryStream(Encoding.ASCII.GetBytes("ID3 not an mp4 file at all"))));
}
