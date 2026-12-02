using BookUniversity;
using Xunit;

public class AudioTimelineTests
{
    private static AudioTimeline Three() => new(new[] { new AudioTrack("a", 1000), new AudioTrack("b", 2000), new AudioTrack("c", 3000) });

    [Fact]
    public void Total_And_ToGlobal()
    {
        var t = Three();
        Assert.Equal(6000, t.TotalMs);
        Assert.Equal(1500, t.ToGlobal(1, 500));
        Assert.Equal(0, t.ToGlobal(0, -5));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(999, 0, 999)]
    [InlineData(1000, 1, 0)]
    [InlineData(2999, 1, 1999)]
    [InlineData(3000, 2, 0)]
    [InlineData(6000, 2, 3000)]
    [InlineData(99999, 2, 3000)]
    [InlineData(-4, 0, 0)]
    public void Locate_Clamps(long g, int track, long off) => Assert.Equal((track, off), Three().Locate(g));

    [Fact]
    public void DefaultChapters_OnePerFile()
    {
        var t = Three();
        Assert.Equal(3, t.Chapters.Count);
        Assert.Equal(1, t.ChapterIndexAt(1000));
        Assert.Equal(0, t.ChapterIndexAt(999));
        Assert.Equal(3000, t.ChapterEnd(1500));
        Assert.Equal(6000, t.ChapterEnd(5000));
    }

    [Fact]
    public void GivenChapters_AreSorted_And_Used()
    {
        var t = new AudioTimeline(new[] { new AudioTrack("a", 10_000) }, new[] { new AudioChapter("B", 5000), new AudioChapter("A", 0) });
        Assert.Equal("A", t.Chapters[0].Title);
        Assert.Equal(1, t.ChapterIndexAt(7000));
        Assert.Equal(5000, t.ChapterEnd(1000));
    }

    [Fact]
    public void Empty_DoesNotCrash()
    {
        var t = new AudioTimeline(Array.Empty<AudioTrack>());
        Assert.Equal(0, t.TotalMs);
        Assert.Equal((0, 0L), t.Locate(5));
        Assert.Single(t.Chapters);
    }

    [Theory]
    [InlineData(5000, "0:05")]
    [InlineData(65_000, "1:05")]
    [InlineData(4_328_000, "1:12:08")]
    [InlineData(-1, "0:00")]
    public void Format(long ms, string text) => Assert.Equal(text, AudioTimeline.Format(ms));

    [Fact]
    public void Speed_Cycles()
    {
        Assert.Equal(1.25, AudioTimeline.NextSpeed(1.0));
        Assert.Equal(0.75, AudioTimeline.NextSpeed(2.0));
        Assert.Equal("1.0x", AudioTimeline.SpeedLabel(1.0));
        Assert.Equal("0.75x", AudioTimeline.SpeedLabel(0.75));
        Assert.Equal("1.5x", AudioTimeline.SpeedLabel(1.5));
    }

    [Fact]
    public void NaturalOrder_Sorts_2_Before_10()
    {
        var l = new List<string> { "Track 10.mp3", "track 2.mp3", "Track 1.mp3", "Track 02b.mp3" };
        l.Sort(NaturalOrder.Instance);
        Assert.Equal(new[] { "Track 1.mp3", "track 2.mp3", "Track 02b.mp3", "Track 10.mp3" }, l);
    }

    [Fact]
    public void SleepTimer_Minutes()
    {
        var s = new SleepTimer();
        Assert.Equal("Sleep", s.Label);
        s.StartMinutes(15);
        Assert.Equal("15:00", s.Label);
        Assert.False(s.Tick(60_000, 0));
        Assert.Equal("14:00", s.Label);
        Assert.True(s.Tick(14 * 60_000, 0));
        Assert.Equal(SleepMode.Off, s.Mode);
        Assert.False(s.Tick(1000, 0));
    }

    [Fact]
    public void SleepTimer_EndOfChapter()
    {
        var s = new SleepTimer();
        s.StartEndOfChapter(3000);
        Assert.Equal("Chapter end", s.Label);
        Assert.False(s.Tick(500, 2999));
        Assert.True(s.Tick(500, 3000));
        Assert.Equal(SleepMode.Off, s.Mode);
    }
}
