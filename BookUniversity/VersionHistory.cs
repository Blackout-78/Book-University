namespace BookUniversity;

internal static class VersionHistory
{
    public const string ReleasesUrl = "https://github.com/Blackout-78/book-university/releases";

    public static readonly string[] Lines =
    {
        "v0.11.1 (build 22): Fixed highlighting stopping at one word on phones (drag now selects many words)",
        "v0.11.0 (build 21): Highlights and notes in PDFs and EPUBs: 4 colors, notes, copy, a list per book with Jump",
        "v0.10.0 (build 20): Windows and Linux app with the same screens as the phone (PDF, EPUB, audiobooks)",
        "v0.9.2 (build 19): New Settings (cards, switches, live arrow preview), reader bars hide (tap page middle), see-through arrows, button text centered",
        "v0.9.1 (build 18): New library top and bottom: tabs under a title bar, type chips and Filter at the bottom",
        "v0.9.0 (build 17): EPUB books, audiobooks (M4B, MP3, M4A, folders), library type chips",
        "v0.8.2 (build 16): Fixed startup crash in v0.8.1; slider colors now set in code",
        "v0.8.1 (build 15): Page arrows (4 styles, 3 sizes), tap edges and volume keys, new Settings page",
        "v0.8.0 (build 14): Reader redesign, Blackout Night and Light themes, dark covers no longer inverted",
        "v0.7.0 (build 12): Android library redesign: covers, Continue Reading, filters, + button",
        "v0.6.5 (build 11): Android pinch zoom",
        "v0.6.4 (build 10): Fixed Android crash on open",
        "v0.6.3 (build 9): Android crash report screen",
        "v0.6.2 (build 8): Fixed Android app missing its Open button after install",
        "v0.6.1 (build 7): Settings page with version history",
        "v0.6.0 (build 6): Android app, progress bars, signed APK on GitHub Releases",
        "v0.5.0 (build 5): Type a zoom number (25 to 400)",
        "v0.4.0 (build 4): Library: add many PDFs, remembers last page, remove",
        "v0.3.0 (build 3): Search with results list, bookmarks",
        "v0.2.0 (build 2): Open PDF, page turns, zoom, zoom lock",
        "v0.1.0 (build 1): Desktop shell, Night style, version stamp",
    };
}
