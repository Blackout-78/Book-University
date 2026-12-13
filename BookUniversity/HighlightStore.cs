using System.Text.Json;

namespace BookUniversity;

// One highlight. PDF: Start/End are word numbers on the page, Block is -1.
// EPUB: Page is the chapter, Block the paragraph, Start/End are letters in it.
internal sealed class Highlight
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Page { get; set; }
    public int Block { get; set; } = -1;
    public int Start { get; set; }
    public int End { get; set; }
    public string Text { get; set; } = "";
    public int Color { get; set; }
    public string Note { get; set; } = "";
    public DateTime Created { get; set; } = DateTime.UtcNow;
}

internal static class HighlightColors
{
    public static readonly string[] Hex = { "#E9C14A", "#3B6FD4", "#3FAE7A", "#C8504A" };
    public const string Selection = "#665B8DEF";

    // See-through, so the words under it still read in Night and Light.
    public static string Tint(int color) => "#70" + Hex[Math.Clamp(color, 0, Hex.Length - 1)][1..];
}

internal sealed class HighlightStore
{
    public const int FilterAll = 0, FilterHighlights = 1, FilterNotes = 2;

    private readonly string _file;
    private Dictionary<string, List<Highlight>> _data = new();

    public HighlightStore(string? file = null)
    {
        _file = file ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BookUniversity", "highlights.json");
        try
        {
            if (File.Exists(_file))
                _data = JsonSerializer.Deserialize<Dictionary<string, List<Highlight>>>(File.ReadAllText(_file)) ?? new();
        }
        catch (Exception)
        {
            _data = new();
        }
    }

    public List<Highlight> ForBook(string key) =>
        _data.TryGetValue(key, out var l)
            ? l.OrderBy(h => h.Page).ThenBy(h => h.Block).ThenBy(h => h.Start).ToList()
            : new List<Highlight>();

    public IEnumerable<Highlight> ForPage(string key, int page) => ForBook(key).Where(h => h.Page == page);

    public Highlight? At(string key, int page, int block, int pos) =>
        ForPage(key, page).FirstOrDefault(h => h.Block == block && pos >= h.Start && pos < h.End);

    // A new highlight replaces any it overlaps on the same paragraph or page.
    public bool Add(string key, Highlight h)
    {
        if (!_data.TryGetValue(key, out var l)) _data[key] = l = new List<Highlight>();
        l.RemoveAll(o => o.Page == h.Page && o.Block == h.Block && o.Start < h.End && h.Start < o.End);
        l.Add(h);
        return Save();
    }

    public bool Remove(string key, string id)
    {
        if (_data.TryGetValue(key, out var l)) l.RemoveAll(h => h.Id == id);
        return Save();
    }

    // Returns false if it could not be written to disk.
    public bool Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            File.WriteAllText(_file, JsonSerializer.Serialize(_data));
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public static List<Highlight> Filter(IEnumerable<Highlight> list, int mode) => mode switch
    {
        FilterHighlights => list.Where(h => string.IsNullOrWhiteSpace(h.Note)).ToList(),
        FilterNotes => list.Where(h => !string.IsNullOrWhiteSpace(h.Note)).ToList(),
        _ => list.ToList()
    };

    // Grow a letter range out to whole words.
    public static (int Start, int End) WordBounds(string text, int a, int b)
    {
        if (text.Length == 0) return (0, 0);
        var s = Math.Clamp(Math.Min(a, b), 0, text.Length - 1);
        var e = Math.Clamp(Math.Max(a, b), 0, text.Length - 1);
        while (s > 0 && !char.IsWhiteSpace(text[s - 1])) s--;
        while (e < text.Length && !char.IsWhiteSpace(text[e])) e++;
        return (s, e);
    }

    // Cut a paragraph into pieces: Color -1 = plain, otherwise the color of the range on top (later ranges win).
    public static List<(int Start, int End, int Color)> Segments(int length, IList<(int Start, int End, int Color)> ranges)
    {
        var marks = new int[length];
        Array.Fill(marks, -1);
        foreach (var (s, e, c) in ranges)
            for (var i = Math.Max(0, s); i < Math.Min(length, e); i++) marks[i] = c;
        var list = new List<(int, int, int)>();
        var from = 0;
        for (var i = 1; i <= length; i++)
        {
            if (i < length && marks[i] == marks[from]) continue;
            list.Add((from, i, marks[from]));
            from = i;
        }
        return list;
    }
}
