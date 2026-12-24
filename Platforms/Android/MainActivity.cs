using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace ToDoListApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
    // Widget'tan açılınca Bugün sekmesine gidilir
    public const string ExtraOpenToday = "open_today";

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        if (intent?.GetBooleanExtra(ExtraOpenToday, false) == true)
            Microsoft.Maui.ApplicationModel.MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (Shell.Current != null)
                    await Shell.Current.GoToAsync("//TodayPage", false);
            });
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        // Koyu (gece mavisi) zeminde saat/pil ikonları beyaz görünsün
        if (Window != null)
        {
            var controller = WindowCompat.GetInsetsController(Window, Window.DecorView);
            if (controller == null)
                return;
            controller.AppearanceLightStatusBars = false;
            controller.AppearanceLightNavigationBars = false;

            // Klavye yüksekliğini izle (kenardan kenara ekranda sayfa kendiliğinden küçülmüyor)
            var decor = Window.DecorView;
            decor.ViewTreeObserver?.AddOnGlobalLayoutListener(new KeyboardListener(decor));
        }
    }

    private sealed class KeyboardListener(Android.Views.View decor) : Java.Lang.Object, Android.Views.ViewTreeObserver.IOnGlobalLayoutListener
    {
        public void OnGlobalLayout()
        {
            var insets = ViewCompat.GetRootWindowInsets(decor);
            if (insets == null) return;
            int ime = insets.GetInsets(WindowInsetsCompat.Type.Ime())?.Bottom ?? 0;
            int nav = insets.GetInsets(WindowInsetsCompat.Type.NavigationBars())?.Bottom ?? 0;
            float density = decor.Resources?.DisplayMetrics?.Density ?? 1f;
            double dp = Math.Max(0, ime - nav) / density;
            ToDoListApp.Services.KeyboardService.Report(dp);
        }
    }
}
