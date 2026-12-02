using System;
using System.IO;

namespace BookUniversity;

internal enum BookKind { Pdf, Epub, Audio }

internal static class BookKinds
{
    // Null when the file is not something the library can hold.
    public static BookKind? FromFileName(string name) =>
        Path.GetExtension(name).ToLowerInvariant() switch
        {
            ".pdf" => BookKind.Pdf,
            ".epub" => BookKind.Epub,
            ".m4b" or ".mp3" or ".m4a" => BookKind.Audio,
            _ => null
        };

    public static string Label(BookKind k) => k switch { BookKind.Epub => "EPUB", BookKind.Audio => "Audio", _ => "PDF" };
}
