using System.Globalization;
using LibVLCSharp.Shared;

namespace BookUniversity;

// Loads VLC's playback library once. Windows ships it in the app folder; on Linux it must be installed (sudo apt install vlc).
internal static class VlcHost
{
    private static LibVLC? _lib;
    public static string? Error { get; private set; }

    public static LibVLC? Get()
    {
        if (_lib != null) return _lib;
        try
        {
            Core.Initialize();
            _lib = new LibVLC("--no-video");
            Error = null;
        }
        catch (Exception)
        {
            Error = OperatingSystem.IsWindows()
                ? "Audio needs the libvlc folder next to BookUniversity.exe."
                : "Audio needs VLC. Install it with: sudo apt install vlc";
        }
        return _lib;
    }
}

// The one audiobook player for the app (desktop version, same members as the phone version).
internal static class AudioEngine
{
    private static MediaPlayer? _p;
    private static AudioTimeline? _tl;
    private static int _track;
    private static long _pending;
    private static bool _started;

    public static string? BookId { get; private set; }
    public static string Title { get; private set; } = "";
    public static double Speed { get; private set; } = 1.0;
    public static string? Error { get; private set; }
    public static bool Ended { get; private set; }

    public static bool Playing
    {
        get { try { return _p != null && _started && _p.IsPlaying; } catch (Exception) { return false; } }
    }

    public static long GlobalPosition
    {
        get
        {
            if (_tl == null) return 0;
            try
            {
                var t = _started && _p != null ? _p.Time : -1;
                return _tl.ToGlobal(_track, t >= 0 ? t : _pending);
            }
            catch (Exception) { return _tl.ToGlobal(_track, 0); }
        }
    }

    // No-op when this book is already loaded, so leaving and re-opening the player does not restart it.
    public static void Load(string id, string title, AudioTimeline tl, long startMs, double speed)
    {
        if (BookId == id && _p != null && _tl != null) return;
        Stop();
        BookId = id; Title = title; _tl = tl; Speed = speed; Error = null; Ended = false;
        var lib = VlcHost.Get();
        if (lib == null) { Error = VlcHost.Error; return; }
        _p = new MediaPlayer(lib);
        _p.EndReached += (_, _) => Task.Run(OnCompleted);
        _p.EncounteredError += (_, _) => Error = "Playback error. The file may be damaged.";
        var (t, off) = tl.Locate(startMs);
        OpenTrack(t, off);
    }

    private static void OpenTrack(int t, long offsetMs)
    {
        if (_p == null || _tl == null || VlcHost.Get() is not { } lib) return;
        _track = t; _pending = offsetMs; _started = false;
        try
        {
            using var m = new Media(lib, _tl.Tracks[t].Path, FromType.FromPath);
            if (offsetMs > 0) m.AddOption(":start-time=" + (offsetMs / 1000.0).ToString("0.###", CultureInfo.InvariantCulture));
            _p.Media = m;
            Error = null;
        }
        catch (Exception ex) { Error = "Could not play this file: " + ex.Message; }
    }

    public static void Play()
    {
        if (_p == null || _tl == null) return;
        try
        {
            if (Ended) { Ended = false; OpenTrack(0, 0); }
            _p.Play();
            _started = true;
            _p.SetRate((float)Speed);
        }
        catch (Exception ex) { Error = "Could not play: " + ex.Message; }
    }

    public static void Pause()
    {
        try { if (_p != null && _started && _p.IsPlaying) _p.SetPause(true); } catch (Exception) { }
    }

    public static void SetSpeed(double s)
    {
        Speed = s;
        try { _p?.SetRate((float)s); } catch (Exception) { }
    }

    public static void Skip(long deltaMs) => SeekTo(GlobalPosition + deltaMs);

    public static void SeekTo(long globalMs)
    {
        if (_p == null || _tl == null) return;
        var (t, off) = _tl.Locate(globalMs);
        try
        {
            if (t == _track && _started) { _p.Time = off; return; }
            var was = Playing;
            OpenTrack(t, off);
            if (was) Play();
        }
        catch (Exception) { }
    }

    private static void OnCompleted()
    {
        if (_tl == null || _p == null) return;
        var next = _track + 1;
        if (next < _tl.Tracks.Count) { OpenTrack(next, 0); Play(); return; }
        Ended = true;
        _started = false;
        _pending = _tl.Tracks[_track].DurationMs;
    }

    public static void Stop()
    {
        try { _p?.Stop(); } catch (Exception) { }
        try { _p?.Dispose(); } catch (Exception) { }
        _p = null; _tl = null; _started = false; BookId = null; Ended = false; Error = null;
    }
}
