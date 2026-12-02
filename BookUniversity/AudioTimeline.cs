using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BookUniversity;

internal sealed record AudioTrack(string Path, long DurationMs);
internal sealed record AudioChapter(string Title, long StartMs);

// One audiobook = one or more files laid end to end, with chapters on that single timeline.
internal sealed class AudioTimeline
{
    public IReadOnlyList<AudioTrack> Tracks { get; }
    public IReadOnlyList<AudioChapter> Chapters { get; }
    public long TotalMs { get; }
    private readonly long[] _starts;

    public AudioTimeline(IReadOnlyList<AudioTrack> tracks, IReadOnlyList<AudioChapter>? chapters = null)
    {
        Tracks = tracks;
        _starts = new long[tracks.Count];
        long t = 0;
        for (var i = 0; i < tracks.Count; i++) { _starts[i] = t; t += Math.Max(0, tracks[i].DurationMs); }
        TotalMs = t;
        if (chapters != null && chapters.Count > 0) Chapters = chapters.OrderBy(c => c.StartMs).ToList();
        else Chapters = tracks.Select((_, i) => new AudioChapter("Chapter " + (i + 1), _starts[i])).ToList();
        if (Chapters.Count == 0) Chapters = new[] { new AudioChapter("Chapter 1", 0) };
    }

    public long ToGlobal(int track, long offsetMs) =>
        _starts.Length == 0 ? 0 : _starts[Math.Clamp(track, 0, _starts.Length - 1)] + Math.Max(0, offsetMs);

    public (int Track, long OffsetMs) Locate(long globalMs)
    {
        if (Tracks.Count == 0) return (0, 0);
        var g = Math.Clamp(globalMs, 0, TotalMs);
        var i = Tracks.Count - 1;
        while (i > 0 && _starts[i] > g) i--;
        return (i, Math.Min(g - _starts[i], Tracks[i].DurationMs));
    }

    public int ChapterIndexAt(long globalMs)
    {
        var g = Math.Clamp(globalMs, 0, TotalMs);
        var idx = 0;
        for (var i = 0; i < Chapters.Count; i++) if (Chapters[i].StartMs <= g) idx = i;
        return idx;
    }

    // Start of the chapter after the one playing, or the end of the book for the last chapter.
    public long ChapterEnd(long globalMs)
    {
        var i = ChapterIndexAt(globalMs);
        return i + 1 < Chapters.Count ? Chapters[i + 1].StartMs : TotalMs;
    }

    public static string Format(long ms)
    {
        var s = Math.Max(0, ms) / 1000;
        var h = s / 3600; var m = s % 3600 / 60; var sec = s % 60;
        return h > 0 ? $"{h}:{m:00}:{sec:00}" : $"{m}:{sec:00}";
    }

    public static readonly double[] Speeds = { 0.75, 1.0, 1.25, 1.5, 1.75, 2.0 };

    public static double NextSpeed(double current)
    {
        for (var i = 0; i < Speeds.Length; i++) if (Speeds[i] > current + 0.001) return Speeds[i];
        return Speeds[0];
    }

    public static string SpeedLabel(double s) => s.ToString("0.0#", CultureInfo.InvariantCulture) + "x";
}

// Sorts "Track 2" before "Track 10".
internal sealed class NaturalOrder : IComparer<string>
{
    public static readonly NaturalOrder Instance = new();

    public int Compare(string? a, string? b)
    {
        a ??= ""; b ??= "";
        int i = 0, j = 0;
        while (i < a.Length && j < b.Length)
        {
            if (char.IsDigit(a[i]) && char.IsDigit(b[j]))
            {
                int si = i, sj = j;
                while (i < a.Length && char.IsDigit(a[i])) i++;
                while (j < b.Length && char.IsDigit(b[j])) j++;
                var na = a.Substring(si, i - si).TrimStart('0');
                var nb = b.Substring(sj, j - sj).TrimStart('0');
                if (na.Length != nb.Length) return na.Length < nb.Length ? -1 : 1;
                var c = string.CompareOrdinal(na, nb);
                if (c != 0) return c;
            }
            else
            {
                var c = char.ToLowerInvariant(a[i]).CompareTo(char.ToLowerInvariant(b[j]));
                if (c != 0) return c;
                i++; j++;
            }
        }
        return (a.Length - i).CompareTo(b.Length - j);
    }
}

internal enum SleepMode { Off, Minutes, EndOfChapter }

internal sealed class SleepTimer
{
    public static readonly int[] Options = { 15, 30, 45, 60 };
    public SleepMode Mode { get; private set; }
    public long RemainingMs { get; private set; }
    private long _stopAtMs;

    public void StartMinutes(int minutes) { Mode = SleepMode.Minutes; RemainingMs = minutes * 60_000L; }
    public void StartEndOfChapter(long chapterEndMs) { Mode = SleepMode.EndOfChapter; _stopAtMs = chapterEndMs; }
    public void Cancel() { Mode = SleepMode.Off; RemainingMs = 0; }

    // Call while playing. Returns true once when playback should stop (the timer then turns off).
    public bool Tick(long elapsedMs, long globalMs)
    {
        if (Mode == SleepMode.Minutes)
        {
            RemainingMs -= elapsedMs;
            if (RemainingMs <= 0) { Cancel(); return true; }
        }
        else if (Mode == SleepMode.EndOfChapter && globalMs >= _stopAtMs) { Cancel(); return true; }
        return false;
    }

    public string Label => Mode switch
    {
        SleepMode.Minutes => AudioTimeline.Format(RemainingMs),
        SleepMode.EndOfChapter => "Chapter end",
        _ => "Sleep"
    };
}
