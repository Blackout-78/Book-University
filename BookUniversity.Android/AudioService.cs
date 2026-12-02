using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace BookUniversity;

// Keeps playback alive when the screen is off or the app is in the background.
// The player itself lives in AudioEngine; this service only holds the notification.
[Service(Name = "com.blackout78.bookuniversity.AudioService", Exported = false, ForegroundServiceType = ForegroundService.TypeMediaPlayback)]
public class AudioService : Service
{
    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var nm = (NotificationManager?)GetSystemService(NotificationService);
        nm?.CreateNotificationChannel(new NotificationChannel("audio", "Audiobook playback", NotificationImportance.Low));
        var open = new Intent(this, typeof(MainActivity));
        open.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ReorderToFront);
        var pending = PendingIntent.GetActivity(this, 0, open, PendingIntentFlags.Immutable);
        var n = new Notification.Builder(this, "audio")
            .SetContentTitle(AudioEngine.Title)!
            .SetContentText("Playing audiobook")!
            .SetSmallIcon(Android.Resource.Drawable.IcMediaPlay)!
            .SetContentIntent(pending)!
            .SetOngoing(true)!
            .Build();
        StartForeground(1, n!, ForegroundService.TypeMediaPlayback);
        return StartCommandResult.NotSticky;
    }
}
