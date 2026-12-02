using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace BookUniversity;

// The audiobook player screen.
public partial class MobileView
{
    private Control _audioRoot = null!, _audioChaptersPanel = null!, _aPlayIcon = null!, _aPauseIcon = null!;
    private Slider _aSlider = null!;
    private TextBlock _aTitle = null!, _aCoverTitle = null!, _aChapter = null!, _aPos = null!, _aLeft = null!, _aStatus = null!;
    private TextBlock _aSpeedText = null!, _aSleepLabel = null!, _aBookmarkLabel = null!, _aBmEmpty = null!;
    private Image _aCover = null!;
    private Button _aSleepBtn = null!;
    private ListBox _aChapList = null!, _aBmList = null!;
    private LibraryEntry? _audioEntry;
    private AudioTimeline? _timeline;
    private readonly SleepTimer _sleep = new();
    private DateTime _lastTick = DateTime.UtcNow, _lastSave = DateTime.UtcNow;
    private bool _aDragging, _aListSync;
    private List<int> _aBookmarkSecs = new();

    private void InitAudio()
    {
        _audioRoot = this.FindControl<Control>("AudioRoot")!;
        _audioChaptersPanel = this.FindControl<Control>("AudioChaptersPanel")!;
        _aPlayIcon = this.FindControl<Control>("AudioPlayIcon")!;
        _aPauseIcon = this.FindControl<Control>("AudioPauseIcon")!;
        _aSlider = this.FindControl<Slider>("AudioSlider")!;
        _aTitle = this.FindControl<TextBlock>("AudioTitle")!;
        _aCoverTitle = this.FindControl<TextBlock>("AudioCoverTitle")!;
        _aChapter = this.FindControl<TextBlock>("AudioChapterText")!;
        _aPos = this.FindControl<TextBlock>("AudioPos")!;
        _aLeft = this.FindControl<TextBlock>("AudioLeft")!;
        _aStatus = this.FindControl<TextBlock>("AudioStatus")!;
        _aSpeedText = this.FindControl<TextBlock>("AudioSpeedText")!;
        _aSleepLabel = this.FindControl<TextBlock>("AudioSleepLabel")!;
        _aBookmarkLabel = this.FindControl<TextBlock>("AudioBookmarkLabel")!;
        _aBmEmpty = this.FindControl<TextBlock>("AudioBookmarksEmpty")!;
        _aCover = this.FindControl<Image>("AudioCover")!;
        _aSleepBtn = this.FindControl<Button>("AudioSleepBtn")!;
        _aChapList = this.FindControl<ListBox>("AudioChaptersList")!;
        _aBmList = this.FindControl<ListBox>("AudioBookmarksList")!;

        this.FindControl<Button>("AudioBack")!.Click += (_, _) => ShowTab(_libraryRoot);
        this.FindControl<Button>("AudioBack30")!.Click += (_, _) => { AudioEngine.Skip(-30_000); RefreshAudioUi(); };
        this.FindControl<Button>("AudioFwd30")!.Click += (_, _) => { AudioEngine.Skip(30_000); RefreshAudioUi(); };
        this.FindControl<Button>("AudioPlay")!.Click += (_, _) => TogglePlay();
        this.FindControl<Button>("AudioSpeedBtn")!.Click += (_, _) =>
        {
            AudioEngine.SetSpeed(AudioTimeline.NextSpeed(AudioEngine.Speed));
            if (_audioEntry != null) { _audioEntry.Speed = AudioEngine.Speed; _store.Touch(_audioEntry); }
            RefreshAudioUi();
        };
        this.FindControl<Button>("AudioBookmarkBtn")!.Click += (_, _) => ToggleAudioBookmark();
        this.FindControl<Button>("AudioChaptersBtn")!.Click += (_, _) => { FillChapterLists(); _audioChaptersPanel.IsVisible = true; };
        this.FindControl<Button>("AudioChaptersClose")!.Click += (_, _) => _audioChaptersPanel.IsVisible = false;
        _aChapList.SelectionChanged += (_, _) =>
        {
            var i = _aChapList.SelectedIndex;
            if (_aListSync || i < 0 || _timeline == null || i >= _timeline.Chapters.Count) return;
            AudioEngine.SeekTo(_timeline.Chapters[i].StartMs);
            _audioChaptersPanel.IsVisible = false;
            RefreshAudioUi();
        };
        _aBmList.SelectionChanged += (_, _) =>
        {
            var i = _aBmList.SelectedIndex;
            if (_aListSync || i < 0 || i >= _aBookmarkSecs.Count) return;
            AudioEngine.SeekTo(_aBookmarkSecs[i] * 1000L);
            _audioChaptersPanel.IsVisible = false;
            RefreshAudioUi();
        };
        _aSlider.AddHandler(PointerPressedEvent, (_, _) => _aDragging = true, handledEventsToo: true);
        _aSlider.AddHandler(PointerReleasedEvent, (_, _) =>
        {
            _aDragging = false;
            if (_syncing || _timeline == null) return;
            AudioEngine.SeekTo((long)(_aSlider.Value * 1000));
            RefreshAudioUi();
        }, handledEventsToo: true);
        _aSlider.ValueChanged += (_, _) => { if (!_syncing && _aDragging) _aPos.Text = AudioTimeline.Format((long)(_aSlider.Value * 1000)); };

        var fly = new MenuFlyout();
        foreach (var m in SleepTimer.Options)
        {
            var minutes = m;
            var mi = new MenuItem { Header = minutes + " minutes" };
            mi.Click += (_, _) => { _sleep.StartMinutes(minutes); RefreshAudioUi(); };
            fly.Items.Add(mi);
        }
        var eoc = new MenuItem { Header = "End of chapter" };
        eoc.Click += (_, _) =>
        {
            if (_timeline != null) _sleep.StartEndOfChapter(_timeline.ChapterEnd(AudioEngine.GlobalPosition));
            RefreshAudioUi();
        };
        fly.Items.Add(eoc);
        var off = new MenuItem { Header = "Turn off" };
        off.Click += (_, _) => { _sleep.Cancel(); RefreshAudioUi(); };
        fly.Items.Add(off);
        _aSleepBtn.Flyout = fly;

        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        timer.Tick += (_, _) => AudioTick();
        timer.Start();
    }

    private async Task OpenAudioAsync(LibraryEntry e, int? startSec)
    {
        try
        {
            var tracks = (e.Tracks ?? new List<AudioTrack>()).Select(t => new AudioTrack(_store.TrackPath(e, t), t.DurationMs)).ToList();
            if (tracks.Count == 0 || tracks.Any(t => !File.Exists(t.Path))) throw new FileNotFoundException("The audio files are missing.");
            var tl = new AudioTimeline(tracks, e.Chapters);
            var sameBook = AudioEngine.BookId == e.Id;
            _audioEntry = e;
            _timeline = tl;
            _key = e.Id;
            _aTitle.Text = e.Title;
            _aCoverTitle.Text = e.Title;
            _aCover.Source = LoadCover(e);
            var start = startSec != null ? startSec.Value * 1000L : e.PositionMs;
            if (start >= tl.TotalMs - 1500) start = 0;
            AudioEngine.Load(e.Id, e.Title, tl, start, e.Speed);
            if (sameBook && startSec != null) AudioEngine.SeekTo(start);
            _sleep.Cancel();
            _store.Touch(e);
            _aStatus.Text = "";
            _audioChaptersPanel.IsVisible = false;
            ShowTab(_audioRoot);
            RefreshAudioUi();
            await Task.CompletedTask;
        }
        catch (Exception ex)
        {
            ShowTab(_libraryRoot);
            _libStatus.Text = "Could not open this audiobook: " + ex.Message;
        }
    }

    private void TogglePlay()
    {
        if (_timeline == null) return;
        if (AudioEngine.Playing) AudioEngine.Pause(); else AudioEngine.Play();
        SaveAudioPosition();
        RefreshAudioUi();
    }

    private void SaveAudioPosition()
    {
        if (_audioEntry == null || _timeline == null || AudioEngine.BookId != _audioEntry.Id) return;
        _audioEntry.PositionMs = AudioEngine.Ended ? _timeline.TotalMs : AudioEngine.GlobalPosition;
        _audioEntry.Speed = AudioEngine.Speed;
        _store.Touch(_audioEntry);
    }

    private void AudioTick()
    {
        var now = DateTime.UtcNow;
        var elapsed = (long)(now - _lastTick).TotalMilliseconds;
        _lastTick = now;
        if (_timeline == null || _audioEntry == null || AudioEngine.BookId != _audioEntry.Id) return;
        if (AudioEngine.Playing)
        {
            if (_sleep.Tick(elapsed, AudioEngine.GlobalPosition)) { AudioEngine.Pause(); SaveAudioPosition(); }
            else if ((now - _lastSave).TotalSeconds >= 5) { _lastSave = now; SaveAudioPosition(); }
        }
        else if (AudioEngine.Ended && _audioEntry.PositionMs < _timeline.TotalMs) SaveAudioPosition();
        if (_audioRoot.IsVisible) RefreshAudioUi();
    }

    private void RefreshAudioUi()
    {
        if (_timeline == null) return;
        var tl = _timeline;
        var pos = AudioEngine.Ended ? tl.TotalMs : AudioEngine.GlobalPosition;
        if (!_aDragging)
        {
            _syncing = true;
            _aSlider.Maximum = Math.Max(1, tl.TotalMs / 1000.0);
            _aSlider.Value = Math.Min(_aSlider.Maximum, pos / 1000.0);
            _syncing = false;
            _aPos.Text = AudioTimeline.Format(pos);
        }
        _aLeft.Text = "-" + AudioTimeline.Format(tl.TotalMs - pos);
        var ci = tl.ChapterIndexAt(pos);
        _aChapter.Text = $"{tl.Chapters[ci].Title} · {ci + 1} of {tl.Chapters.Count}";
        var playing = AudioEngine.Playing;
        _aPlayIcon.IsVisible = !playing;
        _aPauseIcon.IsVisible = playing;
        _aSpeedText.Text = AudioTimeline.SpeedLabel(AudioEngine.Speed);
        _aSleepLabel.Text = _sleep.Label;
        var sec = (int)(pos / 1000);
        var near = _bookmarks.Get(_audioEntry!.Id).Any(b => Math.Abs(b - sec) <= 5);
        _aBookmarkLabel.Text = near ? "Saved" : "Bookmark";
        _aStatus.Text = AudioEngine.Error ?? "";
    }

    private void ToggleAudioBookmark()
    {
        if (_audioEntry == null || _timeline == null) return;
        var sec = (int)(AudioEngine.GlobalPosition / 1000);
        var marks = _bookmarks.Get(_audioEntry.Id);
        var near = marks.Where(b => Math.Abs(b - sec) <= 5).Select(b => (int?)b).FirstOrDefault();
        if (!_bookmarks.Toggle(_audioEntry.Id, near ?? sec)) _aStatus.Text = "Could not save the bookmark.";
        RefreshAudioUi();
    }

    private void FillChapterLists()
    {
        if (_timeline == null || _audioEntry == null) return;
        _aListSync = true;
        _aChapList.ItemsSource = _timeline.Chapters.Select((c, i) => $"{i + 1} · {c.Title}   {AudioTimeline.Format(c.StartMs)}").ToList();
        _aChapList.SelectedIndex = _timeline.ChapterIndexAt(AudioEngine.GlobalPosition);
        _aBookmarkSecs = _bookmarks.Get(_audioEntry.Id);
        _aBmList.ItemsSource = _aBookmarkSecs.Select(s => "Bookmark · " + AudioTimeline.Format(s * 1000L)).ToList();
        _aBmEmpty.IsVisible = _aBookmarkSecs.Count == 0;
        _aListSync = false;
    }
}
