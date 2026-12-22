using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Ödüllü reklamların tek kapısı. Şimdilik bir TEST taslağı: gerçek AdMob bağlanana kadar
// reklam yerine "test reklamı" penceresi açılır. Play Store hazırlığında yalnızca
// ShowRewardedAsync'in içi AdMob ile değiştirilecek; çağıran yerler aynı kalacak.
public static class AdService
{
    // Günde en fazla bu kadar ödüllü reklam (oyunun dengesi bozulmasın)
    public const int DailyRewardedLimit = 5;

    // Reklamların nerede izlendiği (ileride AdMob raporlarında ayrı görmek için)
    public const string PlacementStreakRescue = "streak_rescue";
    public const string PlacementDoubleDust = "double_dust";
    public const string PlacementFreeWater = "free_water";
    public const string PlacementExtraChest = "extra_chest";
    public const string PlacementThemeTrial = "theme_trial";
    public const string PlacementExtraRest = "extra_rest";

    private static string Today => DateTime.Today.ToString("yyyy-MM-dd");

    // Premium alınınca reklamlar kalkar, ödül doğrudan verilir (ileride IAP ile)
    public static bool IsPremium => false;

    public static int RewardedLeftToday =>
        SettingsService.AdRewardDay == Today
            ? Math.Max(0, DailyRewardedLimit - SettingsService.AdRewardCount)
            : DailyRewardedLimit;

    public static bool CanShowRewarded => IsPremium || RewardedLeftToday > 0;

    // Reklam sonuna kadar izlendiyse true döner; ödülü çağıran verir
    public static async Task<bool> ShowRewardedAsync(string placement)
    {
        if (IsPremium) return true;
        if (!CanShowRewarded) return false;

        var page = Shell.Current?.CurrentPage ?? Application.Current?.Windows.FirstOrDefault()?.Page;
        if (page == null) return false;

        // TEST: gerçek reklam yerine onay penceresi
        bool watched = await page.DisplayAlertAsync(AppStrings.AdTestTitle, AppStrings.AdTestText,
            AppStrings.AdTestWatched, AppStrings.Cancel);
        if (!watched) return false;

        if (SettingsService.AdRewardDay != Today)
        {
            SettingsService.AdRewardDay = Today;
            SettingsService.AdRewardCount = 0;
        }
        SettingsService.AdRewardCount += 1;
        return true;
    }
}
