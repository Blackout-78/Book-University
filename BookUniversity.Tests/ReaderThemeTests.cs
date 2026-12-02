using Xunit;

namespace BookUniversity.Tests;

public class ReaderThemeTests
{
    // Bug: Night used to invert every page, turning dark covers light gray.
    [Fact] public void Night_InvertOff_DoesNotInvert() => Assert.False(ReaderTheme.ShouldInvertPage(AppTheme.Night, false));
    [Fact] public void Night_InvertOn_Inverts() => Assert.True(ReaderTheme.ShouldInvertPage(AppTheme.Night, true));
    [Fact] public void Light_InvertOn_DoesNotInvert() => Assert.False(ReaderTheme.ShouldInvertPage(AppTheme.Light, true));
    [Fact] public void Light_InvertOff_DoesNotInvert() => Assert.False(ReaderTheme.ShouldInvertPage(AppTheme.Light, false));
}
