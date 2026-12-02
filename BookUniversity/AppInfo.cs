namespace BookUniversity;

internal static class AppInfo
{
    public const string Version = "0.10.0";
    public const int Build = 20;
    public static string Stamp => $"Book University v{Version} (build {Build})";
}
