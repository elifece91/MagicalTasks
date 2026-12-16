using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Mutlu kullanıcıdan puan isteme: 10. tamamlanan görevde bir kez, "Sonra" derse 40. görevde bir kez daha.
public static class ReviewService
{
    private static readonly int[] AskAt = { 10, 40 };

    public static async Task MaybeAskAsync()
    {
        if (SettingsService.ReviewDone || Shell.Current == null)
            return;

        int total = SettingsService.TotalCompleted;
        int next = AskAt.FirstOrDefault(n => n > SettingsService.ReviewAskedAt);
        if (next == 0 || total < next)
            return;

        SettingsService.ReviewAskedAt = next;

        bool rate = await Shell.Current.DisplayAlertAsync(
            AppStrings.ReviewTitle, AppStrings.ReviewMessage, AppStrings.RateNow, AppStrings.Later);

        if (rate)
        {
            SettingsService.ReviewDone = true;
            await OpenStorePageAsync();
        }
    }

    // Play Store'daki uygulama sayfasını açar
    public static async Task OpenStorePageAsync()
    {
        var packageName = AppInfo.Current.PackageName;
        try
        {
            await Launcher.Default.OpenAsync(new Uri($"market://details?id={packageName}"));
        }
        catch
        {
            try
            {
                await Browser.Default.OpenAsync(
                    new Uri($"https://play.google.com/store/apps/details?id={packageName}"),
                    BrowserLaunchMode.External);
            }
            catch
            {
            }
        }
    }
}
