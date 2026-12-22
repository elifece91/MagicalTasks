namespace ToDoListApp.Services;

// Peri Tozu puanı (kodda "Mana" adıyla saklanır) ve günlük seri (streak) hesapları
public static class GamificationService
{
    public const int ManaPerTask = 10;

    private static string DayKey(DateTime date) => date.ToString("yyyy-MM-dd");

    // Bir görev tamamlandığında çağrılır
    public static void RegisterCompletion()
    {
        SettingsService.Mana += ManaPerTask;
        SettingsService.TotalCompleted += 1;

        var today = DayKey(DateTime.Today);
        var yesterday = DayKey(DateTime.Today.AddDays(-1));
        var last = SettingsService.LastCompletionDay;

        if (last == today)
            return; // Bugün zaten sayıldı

        // Günün ilk büyüsü: küçük bir bonus (sabah alışkanlığını ödüllendirir)
        RewardService.TryGrantFirstTaskBonus();

        if (last != yesterday)
            StreakRescueService.RememberBrokenStreak(last, SettingsService.Streak);

        SettingsService.Streak = last == yesterday ? SettingsService.Streak + 1 : 1;
        SettingsService.LastCompletionDay = today;
        SettingsService.BestStreak = Math.Max(SettingsService.BestStreak, SettingsService.Streak);
    }

    // Tik geri alınınca verilen Mana da geri alınır (tik at-kaldır ile puan kasılmasın)
    public static void RegisterUncompletion()
    {
        SettingsService.Mana = Math.Max(0, SettingsService.Mana - ManaPerTask);
        SettingsService.TotalCompleted = Math.Max(0, SettingsService.TotalCompleted - 1);
    }

    public static int Mana => SettingsService.Mana;

    // Bahçede tema açmak için harcanır
    public static bool TrySpend(int amount)
    {
        if (amount <= 0) return true;
        if (SettingsService.Mana < amount) return false;
        SettingsService.Mana -= amount;
        return true;
    }

    public static void Grant(int amount) => SettingsService.Mana += Math.Max(0, amount);

    // Dün ya da bugün görev tamamlanmadıysa seri bozulmuştur
    public static int CurrentStreak
    {
        get
        {
            var last = SettingsService.LastCompletionDay;
            if (last == DayKey(DateTime.Today) || last == DayKey(DateTime.Today.AddDays(-1)))
                return SettingsService.Streak;
            return 0;
        }
    }
}
