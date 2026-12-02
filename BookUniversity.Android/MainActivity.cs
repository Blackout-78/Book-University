using Android.App;
using Android.Content.PM;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Avalonia.Android;

namespace BookUniversity;

[Activity(
    Label = "Book University",
    Theme = "@style/MyTheme.NoActionBar",
    MainLauncher = true,
    Exported = true,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode |
                           ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.KeyboardHidden)]
public class MainActivity : AvaloniaMainActivity<MobileApp>
{
    public static MainActivity? Current { get; private set; }

    // (next, turn): return true when the volume key was used to turn a page. turn is true once per press.
    public static Func<bool, bool, bool>? VolumeKey { get; set; }

    public override bool DispatchKeyEvent(KeyEvent? e)
    {
        if (e != null && (e.KeyCode == Keycode.VolumeDown || e.KeyCode == Keycode.VolumeUp) && VolumeKey != null
            && VolumeKey(e.KeyCode == Keycode.VolumeDown, e.Action == KeyEventActions.Down && e.RepeatCount == 0))
            return true;
        return base.DispatchKeyEvent(e);
    }

    public void SetKeepScreenOn(bool on) => RunOnUiThread(() =>
    {
        if (on) Window?.AddFlags(WindowManagerFlags.KeepScreenOn);
        else Window?.ClearFlags(WindowManagerFlags.KeepScreenOn);
    });

    private string CrashFile => System.IO.Path.Combine(FilesDir!.AbsolutePath, "crash.txt");

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Save(e.ExceptionObject?.ToString());
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => Save(e.Exception.ToString());
        try
        {
            base.OnCreate(savedInstanceState);
        }
        catch (Exception ex)
        {
            Save(ex.ToString());
            Android.Util.Log.Error("BookUniversity", "STARTUP FAILURE: " + ex);
            throw;
        }
        ShowSavedCrash();
    }

    private void Save(string? text)
    {
        try { System.IO.File.WriteAllText(CrashFile, text ?? "unknown error"); } catch { }
    }

    private void ShowSavedCrash()
    {
        try
        {
            if (!System.IO.File.Exists(CrashFile)) return;
            var text = System.IO.File.ReadAllText(CrashFile);
            System.IO.File.Delete(CrashFile);
            new AlertDialog.Builder(this)!
                .SetTitle("Book University crash report")!
                .SetMessage(text.Length > 3500 ? text.Substring(0, 3500) : text)!
                .SetPositiveButton("OK", (s, a) => { })!
                .Show();
        }
        catch { }
    }
}
