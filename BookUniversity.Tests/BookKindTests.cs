using BookUniversity;
using Xunit;

public class BookKindTests
{
    [Theory]
    [InlineData("a.pdf", "Pdf")]
    [InlineData("A.EPUB", "Epub")]
    [InlineData("x.m4b", "Audio")]
    [InlineData("x.MP3", "Audio")]
    [InlineData("x.m4a", "Audio")]
    public void FromFileName_Known(string name, string kind) => Assert.Equal(kind, BookKinds.FromFileName(name)?.ToString());

    [Theory]
    [InlineData("a.txt")]
    [InlineData("noext")]
    public void FromFileName_Unknown(string name) => Assert.Null(BookKinds.FromFileName(name));

    [Fact]
    public void Labels() { Assert.Equal("PDF", BookKinds.Label(BookKind.Pdf)); Assert.Equal("EPUB", BookKinds.Label(BookKind.Epub)); Assert.Equal("Audio", BookKinds.Label(BookKind.Audio)); }
}
