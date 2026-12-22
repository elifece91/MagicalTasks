namespace ToDoListApp.Services;

// Seri kurtarma: tek bir gün kaçırıldıysa ertesi gün seri peri tozuyla ya da reklamla kurtarılabilir.
public static class StreakRescueService
{
    public const int DustCost = 150;
    public const int MaxPerMonth = 2;
    public const int MinStreak = 2; // 1 günlük seri için sormaya değmez

    private static string Key(DateTime d) => d.ToString("yyyy-MM-dd");
    private static string Today => Key(DateTime.Today);
    private static string Month => DateTime.Today.ToString("yyyy-MM");

    public static int UsedThisMonth => SettingsService.RescueMonth == Month ? SettingsService.RescueCount : 0;
    public static int LeftThisMonth => Math.Max(0, MaxPerMonth - UsedThisMonth);

    // Seri sıfırlanmadan önce GamificationService çağırır: tam bir gün kaçtıysa eski seriyi sakla
    public static void RememberBrokenStreak(string lastDay, int oldStreak)
    {
        if (lastDay == Key(DateTime.Today.AddDays(-2)) && oldStreak >= MinStreak)
        {
            SettingsService.RescuableStreak = oldStreak;
            SettingsService.RescuableDay = Today;
        }
    }

    // Kurtarılabilecek seri uzunluğu; yoksa 0
    public static int RescuableStreak
    {
        get
        {
            if (LeftThisMonth == 0) return 0;

            // Bugün henüz görev yapılmadı, dün kaçtı
            if (SettingsService.LastCompletionDay == Key(DateTime.Today.AddDays(-2)) && SettingsService.Streak >= MinStreak)
                return SettingsService.Streak;

            // Bugün görev yapıldı ve seri 1'e düştü
            if (SettingsService.RescuableDay == Today && SettingsService.RescuableStreak >= MinStreak)
                return SettingsService.RescuableStreak;

            return 0;
        }
    }

    public static bool HasOffer => RescuableStreak > 0;

    // Bugün otomatik olarak sorulsun mu (vazgeçtiyse aynı gün tekrar sorulmaz)
    public static bool ShouldPrompt => HasOffer && SettingsService.RescueDeclinedDay != Today;

    public static void Decline() => SettingsService.RescueDeclinedDay = Today;

    // Ember yanındaysa indirim, ayda bir de ücretsiz kalkan
    public static int CurrentCost => FairyService.FreeShieldReady ? 0 : Math.Max(0, DustCost - FairyService.RescueDiscount);

    public static bool CanAffordDust => GamificationService.Mana >= CurrentCost;

    public static bool RescueWithDust()
    {
        if (!HasOffer) return false;
        int cost = CurrentCost;
        if (cost == 0) FairyService.UseFreeShield();
        else if (!GamificationService.TrySpend(cost)) return false;
        Apply();
        return true;
    }

    public static async Task<bool> RescueWithAdAsync()
    {
        if (!HasOffer) return false;
        if (!await AdService.ShowRewardedAsync(AdService.PlacementStreakRescue)) return false;
        Apply();
        return true;
    }

    private static void Apply()
    {
        if (SettingsService.RescuableDay == Today && SettingsService.RescuableStreak >= MinStreak)
        {
            // Bugünkü görevle 1'e düşen seri, eskisine eklenir
            SettingsService.Streak = SettingsService.RescuableStreak + SettingsService.Streak;
            SettingsService.LastCompletionDay = Today;
        }
        else
        {
            // Kaçan gün dolduruldu: seri dünden devam ediyor
            SettingsService.LastCompletionDay = Key(DateTime.Today.AddDays(-1));
        }

        SettingsService.BestStreak = Math.Max(SettingsService.BestStreak, SettingsService.Streak);
        SettingsService.RescuableDay = string.Empty;
        SettingsService.RescuableStreak = 0;

        if (SettingsService.RescueMonth != Month)
        {
            SettingsService.RescueMonth = Month;
            SettingsService.RescueCount = 0;
        }
        SettingsService.RescueCount += 1;
    }
}
