using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace BookUniversity;

internal sealed record EpubBlock(bool Heading, string Text);
internal sealed record EpubChapter(string Title, IReadOnlyList<EpubBlock> Blocks);

// Reads an EPUB (a zip of XHTML) into plain chapters. Text, headings and paragraphs only.
internal sealed class EpubBook
{
    public string Title { get; private set; } = "Untitled";
    public IReadOnlyList<EpubChapter> Chapters { get; private set; } = Array.Empty<EpubChapter>();
    public byte[]? CoverBytes { get; private set; }

    public static EpubBook Open(Stream stream)
    {
        using var zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var container = ReadText(zip, "META-INF/container.xml") ?? throw new InvalidDataException("Not an EPUB: no container.xml");
        var opfPath = XDocument.Parse(container).Descendants()
            .FirstOrDefault(e => e.Name.LocalName == "rootfile")?.Attribute("full-path")?.Value
            ?? throw new InvalidDataException("Not an EPUB: no package file");
        var opf = XDocument.Parse(ReadText(zip, opfPath) ?? throw new InvalidDataException("Package file is missing"));
        var dir = opfPath.Contains('/') ? opfPath.Substring(0, opfPath.LastIndexOf('/')) : "";

        var book = new EpubBook();
        var title = opf.Descendants().FirstOrDefault(e => e.Name.LocalName == "title")?.Value.Trim();
        if (!string.IsNullOrEmpty(title)) book.Title = title;

        var items = opf.Descendants().Where(e => e.Name.LocalName == "item")
            .Where(e => e.Attribute("id") != null && e.Attribute("href") != null)
            .GroupBy(e => e.Attribute("id")!.Value).ToDictionary(g => g.Key, g => g.First());

        var chapters = new List<EpubChapter>();
        foreach (var r in opf.Descendants().Where(e => e.Name.LocalName == "itemref"))
        {
            if (string.Equals(r.Attribute("linear")?.Value, "no", StringComparison.OrdinalIgnoreCase)) continue;
            var id = r.Attribute("idref")?.Value;
            if (id == null || !items.TryGetValue(id, out var item)) continue;
            var html = ReadText(zip, Resolve(dir, item.Attribute("href")!.Value));
            if (html == null) continue;
            var blocks = ToBlocks(html);
            if (blocks.Count == 0) continue;
            var name = blocks.FirstOrDefault(b => b.Heading)?.Text;
            chapters.Add(new EpubChapter(string.IsNullOrWhiteSpace(name) ? "Chapter " + (chapters.Count + 1) : name!, blocks));
        }
        if (chapters.Count == 0) throw new InvalidDataException("This EPUB has no readable chapters");
        book.Chapters = chapters;

        try
        {
            var cover = items.Values.FirstOrDefault(e => (e.Attribute("properties")?.Value ?? "").Split(' ').Contains("cover-image"));
            if (cover == null)
            {
                var coverId = opf.Descendants().FirstOrDefault(e => e.Name.LocalName == "meta" && e.Attribute("name")?.Value == "cover")?.Attribute("content")?.Value;
                if (coverId != null) items.TryGetValue(coverId, out cover);
            }
            if (cover != null) book.CoverBytes = ReadBytes(zip, Resolve(dir, cover.Attribute("href")!.Value));
        }
        catch (Exception) { book.CoverBytes = null; }
        return book;
    }

    private static string Resolve(string dir, string href)
    {
        var h = Uri.UnescapeDataString(href);
        var hash = h.IndexOf('#');
        if (hash >= 0) h = h.Substring(0, hash);
        var parts = new List<string>();
        foreach (var p in (dir.Length == 0 ? h : dir + "/" + h).Split('/'))
        {
            if (p == "" || p == ".") continue;
            if (p == "..") { if (parts.Count > 0) parts.RemoveAt(parts.Count - 1); }
            else parts.Add(p);
        }
        return string.Join("/", parts);
    }

    private static ZipArchiveEntry? Find(ZipArchive zip, string path) =>
        zip.Entries.FirstOrDefault(e => string.Equals(e.FullName, path, StringComparison.OrdinalIgnoreCase));

    private static string? ReadText(ZipArchive zip, string path)
    {
        var e = Find(zip, path);
        if (e == null) return null;
        using var r = new StreamReader(e.Open());
        return r.ReadToEnd();
    }

    private static byte[]? ReadBytes(ZipArchive zip, string path)
    {
        var e = Find(zip, path);
        if (e == null) return null;
        using var s = e.Open();
        using var m = new MemoryStream();
        s.CopyTo(m);
        return m.ToArray();
    }

    private static readonly Regex Dead = new(@"<(script|style|head)\b.*?</\1\s*>|<!--.*?-->", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex Token = new(@"<[^>]*>|[^<]+", RegexOptions.Compiled);
    private static readonly Regex Space = new(@"\s+", RegexOptions.Compiled);
    private static readonly Regex TagName = new(@"^<\s*(/?)\s*([a-zA-Z0-9]+)", RegexOptions.Compiled);
    private static readonly HashSet<string> BlockTags = new(StringComparer.OrdinalIgnoreCase)
        { "p", "div", "li", "br", "tr", "blockquote", "section", "article", "ul", "ol", "table", "body", "hr", "h1", "h2", "h3", "h4", "h5", "h6" };

    internal static List<EpubBlock> ToBlocks(string html)
    {
        var blocks = new List<EpubBlock>();
        var text = new System.Text.StringBuilder();
        var heading = false;
        void Flush()
        {
            var t = Space.Replace(text.ToString(), " ").Trim();
            text.Clear();
            if (t.Length > 0) blocks.Add(new EpubBlock(heading, t));
        }
        foreach (Match m in Token.Matches(Dead.Replace(html, "")))
        {
            var tok = m.Value;
            if (tok[0] != '<') { text.Append(WebUtility.HtmlDecode(tok)); continue; }
            var t = TagName.Match(tok);
            if (!t.Success) continue;
            var name = t.Groups[2].Value;
            if (!BlockTags.Contains(name)) continue;
            Flush();
            if (name.Length == 2 && (name[0] == 'h' || name[0] == 'H') && char.IsDigit(name[1])) heading = t.Groups[1].Value == "";
        }
        Flush();
        return blocks;
    }
}
