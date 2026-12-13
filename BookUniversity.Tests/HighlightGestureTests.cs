using System.Text.RegularExpressions;
using Xunit;

namespace BookUniversity.Tests;

public class HighlightGestureTests
{
    private static string Code()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "BookUniversity.Android", "MobileView.Highlights.cs"))) d = d.Parent;
        return File.ReadAllText(Path.Combine(d!.FullName, "BookUniversity.Android", "MobileView.Highlights.cs"));
    }

    private static string Method(string code, string name)
    {
        var m = Regex.Match(code, @"void " + name + @"\(.*?\n    \}", RegexOptions.Singleline);
        Assert.True(m.Success, name + " not found");
        return m.Value;
    }

    // Bug in v0.11.0: on a phone only one word got highlighted. The page's scroll gesture
    // took the finger during the drag (e.Handled does not stop gestures in Avalonia).
    [Fact]
    public void DragWhileSelecting_StopsScrollGesture()
    {
        Assert.Contains("PreventGestureRecognition()", Method(Code(), "MoveHold"));
    }

    [Fact]
    public void LiftAfterSelecting_StopsScrollGesture()
    {
        Assert.Contains("PreventGestureRecognition()", Method(Code(), "EndHold"));
    }
}
