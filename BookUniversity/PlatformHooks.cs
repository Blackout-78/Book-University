namespace BookUniversity;

// Things only the phone (or only the desktop) can do. The shared screens call these; each app fills them in.
internal static class PlatformHooks
{
    public static Action<bool> KeepScreenOn { get; set; } = _ => { };

    // (next, turn): return true when the volume key was used to turn a page. turn is true once per press.
    public static Func<bool, bool, bool>? VolumeKey { get; set; }
}
