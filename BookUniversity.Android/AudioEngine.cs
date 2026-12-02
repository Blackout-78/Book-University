using Android.Content;
using Android.Media;

namespace BookUniversity;

// The one audiobook player for the whole app. It outlives the screen, so playback continues in the background.
internal static class AudioEngine
{
    private static MediaPlayer? _p;
    private static AudioTimeline? _tl;
    private static int _track;
    private static long _pendingOffset;
    private static bool _prepared;
    private static AudioFocusRequestClass? _focus;
    private static NoisyReceiver? _noisy;

    public static string? BookId { get; private set; }
    public static string Title { get; private set; } = "";
    public static double Speed { get; private set; } = 1.0;
    public static string? Error { get; private set; }
    public static bool Ended { get; private set; }

    public static bool Playing
    {
        get { try { return _p != null && _prepared && _p.IsPlaying; } catch (Exception) { return false; } }
    }

    public static long GlobalPosition
    {
        get
        {
            if (_tl == null) return 0;
            try { return _tl.ToGlobal(_track, _prepared && _p != null ? _p.CurrentPosition : _pendingOffset); }
            catch (Exception) { return _tl.ToGlobal(_track, 0); }
        }
    }

    // No-op when this book is already loaded, so leaving and re-opening the player does not restart it.
    public static void Load(string id, string title, AudioTimeline tl, long startMs, double speed)
    {
        if (BookId == id && _p != null && _tl != null) return;
        Stop();
        BookId = id; Title = title; _tl = tl; Speed = speed; Error = null; Ended = false;
        _p = new MediaPlayer();
        _p.Completion += (_, _) => OnCompleted();
        _p.Error += (_, e) => { Error = "Playback error. The file may be damaged."; _prepared = false; e.Handled = true; };
        var (t, off) = tl.Locate(startMs);
        OpenTrack(t, off);
        try
        {
            _noisy ??= new NoisyReceiver();
            Android.App.Application.Context.RegisterReceiver(_noisy, new IntentFilter(AudioManager.ActionAudioBecomingNoisy));
        }
        catch (Exception) { _noisy = null; }
    }

    private static AudioAttributes Attrs() => new AudioAttributes.Builder()!
        .SetContentType(AudioContentType.Speech)!.SetUsage(AudioUsageKind.Media)!.Build()!;

    private static void OpenTrack(int t, long offsetMs)
    {
        if (_p == null || _tl == null) return;
        _track = t; _pendingOffset = offsetMs; _prepared = false;
        try
        {
            _p.Reset();
            _p.SetAudioAttributes(Attrs());
            _p.SetWakeMode(Android.App.Application.Context, Android.OS.WakeLockFlags.Partial);
            _p.SetDataSource(_tl.Tracks[t].Path);
            _p.Prepare();
            _prepared = true;
            if (offsetMs > 0) _p.SeekTo((int)offsetMs);
            Error = null;
        }
        catch (Exception ex)
        {
            Error = "Could not play this file: " + ex.Message;
            _prepared = false;
        }
    }

    private static void ApplySpeed()
    {
        try
        {
            var pp = new PlaybackParams();
            pp.SetSpeed((float)Speed);
            _p!.PlaybackParams = pp;
        }
        catch (Exception) { }
    }

    public static void Play()
    {
        if (_p == null || _tl == null || !_prepared) return;
        try
        {
            if (Ended) { Ended = false; OpenTrack(0, 0); if (!_prepared) return; }
            RequestFocus();
            _p.Start();
            ApplySpeed();
            StartService();
        }
        catch (Exception ex) { Error = "Could not play: " + ex.Message; }
    }

    public static void Pause()
    {
        try { if (_p != null && _prepared && _p.IsPlaying) _p.Pause(); } catch (Exception) { }
        StopService();
    }

    public static void SetSpeed(double s)
    {
        Speed = s;
        if (Playing) ApplySpeed();
    }

    public static void Skip(long deltaMs) => SeekTo(GlobalPosition + deltaMs);

    public static void SeekTo(long globalMs)
    {
        if (_p == null || _tl == null) return;
        var (t, off) = _tl.Locate(globalMs);
        try
        {
            if (t == _track && _prepared) { _p.SeekTo((int)off); return; }
            var was = Playing;
            OpenTrack(t, off);
            if (was && _prepared) { _p.Start(); ApplySpeed(); }
        }
        catch (Exception) { }
    }

    private static void OnCompleted()
    {
        if (_tl == null || _p == null) return;
        var next = _track + 1;
        if (next < _tl.Tracks.Count)
        {
            OpenTrack(next, 0);
            if (_prepared) { try { _p.Start(); ApplySpeed(); } catch (Exception) { } }
            return;
        }
        Ended = true;
        _pendingOffset = _tl.Tracks[_track].DurationMs;
        StopService();
    }

    public static void Stop()
    {
        StopService();
        try { if (_noisy != null) Android.App.Application.Context.UnregisterReceiver(_noisy); } catch (Exception) { }
        try { _p?.Release(); } catch (Exception) { }
        _p = null; _tl = null; _prepared = false; BookId = null; Ended = false; Error = null;
    }

    private static void RequestFocus()
    {
        try
        {
            var am = (AudioManager?)Android.App.Application.Context.GetSystemService(Context.AudioService);
            if (am == null) return;
            _focus ??= new AudioFocusRequestClass.Builder(AudioFocus.Gain)!
                .SetAudioAttributes(Attrs())!.SetOnAudioFocusChangeListener(new FocusListener())!.Build();
            am.RequestAudioFocus(_focus!);
        }
        catch (Exception) { }
    }

    private static void StartService()
    {
        try
        {
            var ctx = Android.App.Application.Context;
            ctx.StartForegroundService(new Intent(ctx, typeof(AudioService)));
        }
        catch (Exception) { }
    }

    private static void StopService()
    {
        try
        {
            var ctx = Android.App.Application.Context;
            ctx.StopService(new Intent(ctx, typeof(AudioService)));
        }
        catch (Exception) { }
    }

    private sealed class FocusListener : Java.Lang.Object, AudioManager.IOnAudioFocusChangeListener
    {
        public void OnAudioFocusChange(AudioFocus focusChange)
        {
            if (focusChange == AudioFocus.Loss || focusChange == AudioFocus.LossTransient) Pause();
        }
    }

    // Earbuds unplugged: stop, so it does not suddenly play out loud.
    private sealed class NoisyReceiver : BroadcastReceiver
    {
        public override void OnReceive(Context? context, Intent? intent) => Pause();
    }
}
