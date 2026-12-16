using Android.App;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.View;

namespace ToDoListApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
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
        }
    }
}
