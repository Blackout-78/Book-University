using Android.Media;

namespace BookUniversity;

// Reads length and cover art from an audio file with Android's own media reader (offline).
internal static class AudioMeta
{
    public static long DurationMs(string path)
    {
        try
        {
            using var r = new MediaMetadataRetriever();
            r.SetDataSource(path);
            var s = r.ExtractMetadata(MetadataKey.Duration);
            r.Release();
            return long.TryParse(s, out var v) ? v : 0;
        }
        catch (Exception) { return 0; }
    }

    public static byte[]? Cover(string path)
    {
        try
        {
            using var r = new MediaMetadataRetriever();
            r.SetDataSource(path);
            var b = r.GetEmbeddedPicture();
            r.Release();
            return b;
        }
        catch (Exception) { return null; }
    }
}
