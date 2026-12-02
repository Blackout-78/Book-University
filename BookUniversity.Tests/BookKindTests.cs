using BookUniversity;
using Xunit;

public class BookKindTests
{
    [Theory]
    [InlineData("a.pdf", BookKind.Pdf)]
    [InlineData("A.EPUB", BookKind.Epub)]
    [InlineData("x.m4b", BookKind.Audio)]
    [InlineData("x.MP3", BookKind.Audio)]
    [InlineData("x.m4a", BookKind.Audio)]
    public void FromFileName_Known(string name, BookKind kind) => Assert.Equal(kind, BookKinds.FromFileName(name));

    [Theory]
    [InlineData("a.txt")]
    [InlineData("noext")]
    public void FromFileName_Unknown(string name) => Assert.Null(BookKinds.FromFileName(name));

    [Fact]
    public void Labels() { Assert.Equal("PDF", BookKinds.Label(BookKind.Pdf)); Assert.Equal("EPUB", BookKinds.Label(BookKind.Epub)); Assert.Equal("Audio", BookKinds.Label(BookKind.Audio)); }
}
