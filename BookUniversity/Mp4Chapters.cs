using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace BookUniversity;

// Reads chapter marks from an M4B/M4A: the moov/udta/chpl atom. Empty list when there are none.
internal static class Mp4Chapters
{
    public static List<AudioChapter> Read(Stream s)
    {
        try
        {
            var (st, en) = Find(s, 0, s.Length, "moov");
            if (st < 0) return new();
            (st, en) = Find(s, st, en, "udta");
            if (st < 0) return new();
            (st, en) = Find(s, st, en, "chpl");
            if (st < 0) return new();
            return Parse(s, st, en);
        }
        catch (Exception) { return new(); }
    }

    private static (long Start, long End) Find(Stream s, long from, long to, string type)
    {
        var h = new byte[16];
        long pos = from;
        while (pos + 8 <= to)
        {
            s.Seek(pos, SeekOrigin.Begin);
            if (s.Read(h, 0, 8) < 8) break;
            long len = BinaryPrimitives.ReadUInt32BigEndian(h);
            var name = Encoding.ASCII.GetString(h, 4, 4);
            long hdr = 8;
            if (len == 1)
            {
                if (s.Read(h, 8, 8) < 8) break;
                len = (long)BinaryPrimitives.ReadUInt64BigEndian(h.AsSpan(8, 8));
                hdr = 16;
            }
            else if (len == 0) len = to - pos;
            if (len < hdr || pos + len > to) break;
            if (name == type) return (pos + hdr, pos + len);
            pos += len;
        }
        return (-1, -1);
    }

    private static List<AudioChapter> Parse(Stream s, long start, long end)
    {
        s.Seek(start, SeekOrigin.Begin);
        var b = new byte[end - start];
        if (s.Read(b, 0, b.Length) < b.Length) return new();
        var p = 0;
        var version = b[0];
        p = 4 + (version == 1 ? 4 : 0);
        int count = b[p++];
        var list = new List<AudioChapter>();
        for (var i = 0; i < count; i++)
        {
            if (p + 9 > b.Length) return new();
            var t100ns = BinaryPrimitives.ReadUInt64BigEndian(b.AsSpan(p, 8));
            p += 8;
            int n = b[p++];
            if (p + n > b.Length) return new();
            var title = Encoding.UTF8.GetString(b, p, n).Trim();
            p += n;
            list.Add(new AudioChapter(title.Length == 0 ? "Chapter " + (i + 1) : title, (long)(t100ns / 10_000)));
        }
        return list;
    }
}
