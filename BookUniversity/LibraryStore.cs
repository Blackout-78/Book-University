using System.Text.Json;
using PDFtoImage;

namespace BookUniversity;

internal sealed class LibraryEntry
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public int Pages { get; set; }
    public int LastPage { get; set; }
    public long Size { get; set; }
    public DateTime Added { get; set; }
    public DateTime LastOpened { get; set; } = DateTime.MinValue;
    // Added in v0.9.0. Old library files have none of these, so they load as PDFs.
    public BookKind Kind { get; set; } = BookKind.Pdf;
    public long PositionMs { get; set; }
    public long DurationMs { get; set; }
    public double ScrollFraction { get; set; }
    public double Speed { get; set; } = 1.0;
    public List<AudioTrack>? Tracks { get; set; }
    public List<AudioChapter>? Chapters { get; set; }
}

internal enum AddResult { Added, Duplicate, Failed }

// PDFs, EPUBs and audiobooks are copied into the app's own folder. Removing one deletes only that copy.
internal sealed class LibraryStore
{
    private static readonly string Root = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BookUniversity");
    private static readonly string Dir = Path.Combine(Root, "library");
    private static readonly string Index = Path.Combine(Root, "library.json");

    public List<LibraryEntry> Entries { get; private set; } = new();

    public LibraryStore()
    {
        try
        {
            if (File.Exists(Index))
                Entries = JsonSerializer.Deserialize<List<LibraryEntry>>(File.ReadAllText(Index)) ?? new();
        }
        catch (Exception)
        {
            Entries = new();
        }
    }

    public string PathOf(LibraryEntry e) => Path.Combine(Dir, e.Id + (e.Kind == BookKind.Epub ? ".epub" : ".pdf"));
    public string TrackPath(LibraryEntry e, AudioTrack t) => Path.Combine(Dir, e.Id, t.Path);
    public string ThumbPath(LibraryEntry e) => Path.Combine(Root, "thumbs", e.Id + ".jpg");

    // First page, small, saved in the app's own folder (offline).
    public Task<bool> MakeThumbAsync(LibraryEntry e) => Task.Run(() =>
    {
        try
        {
            if (e.Kind != BookKind.Pdf) return false;
            Directory.CreateDirectory(Path.Combine(Root, "thumbs"));
            using var s = File.OpenRead(PathOf(e));
            using var sk = Conversion.ToImage(s, page: 0, options: new RenderOptions { Dpi = 45 });
            using var img = SkiaSharp.SKImage.FromBitmap(sk);
            using var data = img.Encode(SkiaSharp.SKEncodedImageFormat.Jpeg, 80);
            using var o = File.Create(ThumbPath(e));
            data.SaveTo(o);
            return true;
        }
        catch (Exception) { return false; }
    });

    public async Task<AddResult> AddAsync(string title, Stream source)
    {
        var id = Guid.NewGuid().ToString("N");
        var path = Path.Combine(Dir, id + ".pdf");
        LibraryEntry? entry = null;
        try
        {
            Directory.CreateDirectory(Dir);
            await using (var f = File.Create(path)) await source.CopyToAsync(f);
            var size = new FileInfo(path).Length;
            if (Entries.Any(e => e.Title == title && e.Size == size))
            {
                File.Delete(path);
                return AddResult.Duplicate;
            }
            var pages = await Task.Run(() => { using var s = File.OpenRead(path); return Conversion.GetPageCount(s); });
            entry = new LibraryEntry { Id = id, Title = title, Pages = pages, Size = size, Added = DateTime.Now };
            Entries.Add(entry);
            Save();
            return AddResult.Added;
        }
        catch (Exception)
        {
            if (entry != null) Entries.Remove(entry);
            try { File.Delete(path); } catch (Exception) { }
            return AddResult.Failed;
        }
    }

    public async Task<AddResult> AddEpubAsync(string title, Stream source)
    {
        var id = Guid.NewGuid().ToString("N");
        var path = Path.Combine(Dir, id + ".epub");
        LibraryEntry? entry = null;
        try
        {
            Directory.CreateDirectory(Dir);
            await using (var f = File.Create(path)) await source.CopyToAsync(f);
            var size = new FileInfo(path).Length;
            if (Entries.Any(e => e.Title == title && e.Size == size))
            {
                File.Delete(path);
                return AddResult.Duplicate;
            }
            var book = await Task.Run(() => { using var s = File.OpenRead(path); return EpubBook.Open(s); });
            entry = new LibraryEntry
            {
                Id = id, Kind = BookKind.Epub, Size = size, Added = DateTime.Now, Pages = book.Chapters.Count,
                Title = book.Title != "Untitled" ? book.Title : Path.GetFileNameWithoutExtension(title)
            };
            if (book.CoverBytes != null)
            {
                try
                {
                    Directory.CreateDirectory(Path.Combine(Root, "thumbs"));
                    File.WriteAllBytes(ThumbPath(entry), book.CoverBytes);
                }
                catch (Exception) { }
            }
            Entries.Add(entry);
            Save();
            return AddResult.Added;
        }
        catch (Exception)
        {
            if (entry != null) Entries.Remove(entry);
            try { File.Delete(path); } catch (Exception) { }
            return AddResult.Failed;
        }
    }

    // One book from one or more audio files, laid end to end in natural order (2 before 10).
    public async Task<AddResult> AddAudioAsync(string title, IList<(string Name, Func<Task<Stream>> Open)> files,
        Func<string, long> durationOf, Func<string, byte[]?> coverOf)
    {
        if (files.Count == 0) return AddResult.Failed;
        var id = Guid.NewGuid().ToString("N");
        var dir = Path.Combine(Dir, id);
        LibraryEntry? entry = null;
        try
        {
            Directory.CreateDirectory(dir);
            var sorted = files.OrderBy(f => f.Name, NaturalOrder.Instance).ToList();
            var tracks = new List<AudioTrack>();
            long size = 0;
            for (var i = 0; i < sorted.Count; i++)
            {
                var name = (i + 1).ToString("000") + Path.GetExtension(sorted[i].Name).ToLowerInvariant();
                var p = Path.Combine(dir, name);
                await using (var src = await sorted[i].Open())
                await using (var f = File.Create(p)) await src.CopyToAsync(f);
                size += new FileInfo(p).Length;
                var dur = await Task.Run(() => durationOf(p));
                if (dur <= 0) throw new InvalidDataException("unreadable audio file");
                tracks.Add(new AudioTrack(name, dur));
            }
            if (Entries.Any(e => e.Kind == BookKind.Audio && e.Title == title && e.Size == size))
            {
                Directory.Delete(dir, true);
                return AddResult.Duplicate;
            }
            List<AudioChapter>? chapters = null;
            if (tracks.Count == 1)
            {
                using var s = File.OpenRead(Path.Combine(dir, tracks[0].Path));
                var c = Mp4Chapters.Read(s);
                if (c.Count > 0) chapters = c;
            }
            else
            {
                long start = 0;
                chapters = new List<AudioChapter>();
                for (var i = 0; i < sorted.Count; i++)
                {
                    chapters.Add(new AudioChapter(Path.GetFileNameWithoutExtension(sorted[i].Name), start));
                    start += tracks[i].DurationMs;
                }
            }
            entry = new LibraryEntry
            {
                Id = id, Kind = BookKind.Audio, Title = title, Size = size, Added = DateTime.Now,
                Tracks = tracks, Chapters = chapters, DurationMs = tracks.Sum(t => t.DurationMs)
            };
            var cover = await Task.Run(() => coverOf(Path.Combine(dir, tracks[0].Path)));
            if (cover != null)
            {
                try
                {
                    Directory.CreateDirectory(Path.Combine(Root, "thumbs"));
                    File.WriteAllBytes(ThumbPath(entry), cover);
                }
                catch (Exception) { }
            }
            Entries.Add(entry);
            Save();
            return AddResult.Added;
        }
        catch (Exception)
        {
            if (entry != null) Entries.Remove(entry);
            try { Directory.Delete(dir, true); } catch (Exception) { }
            return AddResult.Failed;
        }
    }

    // Saves a changed position (audio or EPUB scroll) and marks the book as opened now.
    public void Touch(LibraryEntry e)
    {
        e.LastOpened = DateTime.Now;
        Save();
    }

    public void Remove(LibraryEntry e)
    {
        try { if (e.Kind == BookKind.Audio) Directory.Delete(Path.Combine(Dir, e.Id), true); else File.Delete(PathOf(e)); } catch (Exception) { }
        try { File.Delete(ThumbPath(e)); } catch (Exception) { }
        Entries.Remove(e);
        Save();
    }

    public void MarkOpened(LibraryEntry e, int page)
    {
        e.LastPage = page;
        e.LastOpened = DateTime.Now;
        Save();
    }

    private void Save()
    {
        Directory.CreateDirectory(Root);
        File.WriteAllText(Index, JsonSerializer.Serialize(Entries));
    }
}
