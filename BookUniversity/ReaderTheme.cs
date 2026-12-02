namespace BookUniversity;

internal enum AppTheme { Night, Light }

internal static class ReaderTheme
{
    // Pages are inverted only in Night with Invert pages on, so dark covers stay true.
    public static bool ShouldInvertPage(AppTheme theme, bool invertPages) =>
        theme == AppTheme.Night && invertPages;
}
