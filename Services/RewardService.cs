namespace ToDoListApp.Services;

// Günlük küçük ödüller: peri sandığı ve günün ilk büyüsü bonusu (ikisi de reklamla artırılabilir)
public static class RewardService
{
    public const int FirstTaskBonus = 25;

    private static string Today => DateTime.Today.ToString("yyyy-MM-dd");

    // --- Günlük peri sandığı ---
    public static bool ChestReady => SettingsService.ChestDay != Today;
    public static bool ExtraChestReady => !ChestReady && SettingsService.ExtraChestDay != Today;
    public static int LastChestReward => SettingsService.LastChestReward;

    // Ağırlıklı rastgele: çoğu zaman az, bazen bol, nadiren büyük ikramiye
    public static int RollChest()
    {
        int roll = Random.Shared.Next(100);
        return roll switch
        {
            < 55 => Random.Shared.Next(15, 26),
            < 85 => Random.Shared.Next(30, 51),
            < 98 => Random.Shared.Next(60, 91),
            _ => 150,
        };
    }

    public static bool IsJackpot(int amount) => amount >= 150;

    public static int OpenChest()
    {
        if (!ChestReady) return 0;
        int amount = RollChest();
        SettingsService.ChestDay = Today;
        SettingsService.LastChestReward = amount;
        GamificationService.Grant(amount);
        return amount;
    }

    public static async Task<int> OpenExtraChestAsync()
    {
        if (!ExtraChestReady) return 0;
        if (!await AdService.ShowRewardedAsync(AdService.PlacementExtraChest)) return 0;
        int amount = RollChest();
        SettingsService.ExtraChestDay = Today;
        SettingsService.LastChestReward = amount;
        GamificationService.Grant(amount);
        return amount;
    }

    // --- Günün ilk büyüsü bonusu ---
    // GamificationService ilk tamamlanan görevde çağırır; bonus verildiyse true
    public static bool TryGrantFirstTaskBonus()
    {
        if (SettingsService.FirstBonusDay == Today) return false;
        SettingsService.FirstBonusDay = Today;
        GamificationService.Grant(FirstTaskBonus);
        return true;
    }

    public static bool DoubleOfferOpen =>
        SettingsService.FirstBonusDay == Today && SettingsService.FirstBonusClosedDay != Today;

    public static void CloseDoubleOffer() => SettingsService.FirstBonusClosedDay = Today;

    public static async Task<bool> DoubleFirstBonusAsync()
    {
        if (!DoubleOfferOpen) return false;
        if (!await AdService.ShowRewardedAsync(AdService.PlacementDoubleDust)) return false;
        GamificationService.Grant(FirstTaskBonus);
        CloseDoubleOffer();
        return true;
    }
}
