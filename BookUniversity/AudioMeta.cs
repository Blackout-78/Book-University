using LibVLCSharp.Shared;

namespace BookUniversity;

// Reads the length of an audio file with VLC (offline). Cover art: none yet on desktop.
internal static class AudioMeta
{
    public static long DurationMs(string path)
    {
        try
        {
            if (VlcHost.Get() is not { } lib) return 0;
            using var m = new Media(lib, path, FromType.FromPath);
            m.Parse(MediaParseOptions.ParseLocal).GetAwaiter().GetResult();
            return m.Duration < 0 ? 0 : m.Duration;
        }
        catch (Exception) { return 0; }
    }

    public static byte[]? Cover(string path) => null;
}
