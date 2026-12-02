using Xunit;

namespace BookUniversity.Tests;

public class PageNavTests
{
    [Fact] public void Target_StopsAtFirstPage() => Assert.Equal(0, PageNav.Target(0, -1, 32));
    [Fact] public void Target_StopsAtLastPage() => Assert.Equal(31, PageNav.Target(31, 1, 32));
    [Fact] public void Target_StepsForwardAndBack() { Assert.Equal(4, PageNav.Target(3, 1, 32)); Assert.Equal(2, PageNav.Target(3, -1, 32)); }
    [Fact] public void Target_EmptyBook_IsZero() => Assert.Equal(0, PageNav.Target(0, 1, 0));
    [Fact] public void EdgeZone_LeftMiddleRight() { Assert.Equal(-1, PageNav.EdgeZone(10, 360)); Assert.Equal(0, PageNav.EdgeZone(180, 360)); Assert.Equal(1, PageNav.EdgeZone(350, 360)); }
    [Fact] public void EdgeZone_ZeroWidth_IsMiddle() => Assert.Equal(0, PageNav.EdgeZone(5, 0));
    [Fact] public void ArrowPx_GrowsWithSize() { Assert.True(PageNav.ArrowPx(ArrowSize.Small) < PageNav.ArrowPx(ArrowSize.Medium)); Assert.True(PageNav.ArrowPx(ArrowSize.Medium) < PageNav.ArrowPx(ArrowSize.Large)); }
}
