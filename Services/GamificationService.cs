namespace ToDoListApp.Services;

// Peri Tozu puanı (kodda "Mana" adıyla saklanır) ve günlük seri (streak) hesapları
public static class GamificationService
{
    public const int ManaPerTask = 5;
    public const int PaidTasksPerDay = 6; // sahte görevle peri tozu kasılmasın: günde ilk 6 görev ödül verir

    private static string DayKey(DateTime date) => date.ToString("yyyy-MM-dd");

    // Bir görev tamamlandığında çağrılır
    public static void RegisterCompletion()
    {
        var today = DayKey(DateTime.Today);
        if (SettingsService.PaidTasksDay != today)
        {
            SettingsService.PaidTasksDay = today;
            SettingsService.PaidTasksToday = 0;
        }
        if (SettingsService.PaidTasksToday < PaidTasksPerDay)
        {
            SettingsService.PaidTasksToday += 1;
            SettingsService.Mana += ManaPerTask;
        }
        SettingsService.TotalCompleted += 1;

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
        // Yalnızca bugün ödül almış bir tik geri alınınca ödül geri alınır
        if (SettingsService.PaidTasksDay == DayKey(DateTime.Today) && SettingsService.PaidTasksToday > 0)
        {
            SettingsService.PaidTasksToday -= 1;
            SettingsService.Mana = Math.Max(0, SettingsService.Mana - ManaPerTask);
        }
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
