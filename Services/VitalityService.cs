using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

public enum TreeMood { Radiant, Thirsty, Wilting, Dormant, Resting }

// Ağacın canlılığı (0-100). Büyümeden ayrıdır: ağaç solar ama aşaması asla düşmez.
// Hiç görev yapılmayan her gün solar; görevler ve sihirli su onu canlandırır.
public static class VitalityService
{
    public const int Max = 100;
    public const int DecayPerDay = 20;   // 1 gün: susar, 3 gün: kurur, 5 gün: uykuya dalar
    public const int TaskBoost = 8;
    public const int BaseWaterCost = 30;
    public static int WaterCost => BaseWaterCost - FairyService.WaterDiscount;
    public const int WaterBoost = 25;

    public static event Action? Changed;

    private static string Key(DateTime d) => d.ToString("yyyy-MM-dd");

    // Geçen günleri değerlendirir: görev yapılmayan (ve kış uykusunda olunmayan) her gün için solar
    public static void Update()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        var raw = SettingsService.VitalityCheckedThrough;
        if (!DateTime.TryParse(raw, out var checkedThrough))
        {
            // İlk açılış: geçmişe dönük ceza yok
            SettingsService.VitalityCheckedThrough = Key(yesterday);
            return;
        }
        if (checkedThrough >= yesterday)
            return;

        int vitality = SettingsService.Vitality;
        var rest = RestDays;
        for (var d = checkedThrough.AddDays(1); d <= yesterday; d = d.AddDays(1))
        {
            if (!rest.Contains(Key(d)) && StatsService.CountOn(d) == 0)
                vitality -= DecayPerDay - FairyService.DecayReduction;
        }
        SettingsService.Vitality = Math.Clamp(vitality, 0, Max);
        SettingsService.VitalityCheckedThrough = Key(yesterday);
    }

    public static int Vitality
    {
        get
        {
            Update();
            return SettingsService.Vitality;
        }
    }

    public static double Fraction => Vitality / (double)Max;

    // Kış uykusu yalnızca açıldığı gün geçerlidir; ertesi gün kendiliğinden kapanır
    public static bool IsResting => RestDays.Contains(Key(DateTime.Today));

    public static TreeMood Mood
    {
        get
        {
            if (IsResting) return TreeMood.Resting;
            int v = Vitality;
            return v >= 85 ? TreeMood.Radiant
                : v >= 55 ? TreeMood.Thirsty
                : v >= 15 ? TreeMood.Wilting
                : TreeMood.Dormant;
        }
    }

    public static string MoodName => Mood switch
    {
        TreeMood.Radiant => AppStrings.MoodRadiant,
        TreeMood.Thirsty => AppStrings.MoodThirsty,
        TreeMood.Wilting => AppStrings.MoodWilting,
        TreeMood.Dormant => AppStrings.MoodDormant,
        _ => AppStrings.MoodResting,
    };

    public static string MoodDescription => Mood switch
    {
        TreeMood.Radiant => AppStrings.MoodRadiantDesc,
        TreeMood.Thirsty => AppStrings.MoodThirstyDesc,
        TreeMood.Wilting => AppStrings.MoodWiltingDesc,
        TreeMood.Dormant => AppStrings.MoodDormantDesc,
        _ => AppStrings.MoodRestingDesc,
    };

    public static string MoodIcon => Mood switch
    {
        TreeMood.Radiant => Icons.Sparkle,
        TreeMood.Thirsty => Icons.WaterDrop,
        TreeMood.Wilting => Icons.Warning,
        TreeMood.Dormant => Icons.Moon,
        _ => Icons.Snow,
    };

    public static bool NeedsCare => Mood is TreeMood.Thirsty or TreeMood.Wilting or TreeMood.Dormant;

    private static void Add(int amount)
    {
        Update();
        SettingsService.Vitality = Math.Clamp(SettingsService.Vitality + amount, 0, Max);
        Changed?.Invoke();
    }

    public static void OnTaskCompleted() => Add(TaskBoost);

    public static void OnTaskUncompleted() => Add(-TaskBoost);

    public enum WaterResult { Watered, AlreadyFull, NotEnoughDust }

    public static WaterResult Water()
    {
        if (Vitality >= Max) return WaterResult.AlreadyFull;
        if (!GamificationService.TrySpend(WaterCost)) return WaterResult.NotEnoughDust;
        Add(WaterBoost);
        return WaterResult.Watered;
    }

    // Günde bir kez reklamla ücretsiz sulama (yalnızca ağaç bakım isterken)
    public static bool FreeWaterReady =>
        NeedsCare && SettingsService.FreeWaterDay != DateTime.Today.ToString("yyyy-MM-dd");

    public static async Task<bool> WaterFreeAsync()
    {
        if (!FreeWaterReady) return false;
        if (!await AdService.ShowRewardedAsync(AdService.PlacementFreeWater)) return false;
        SettingsService.FreeWaterDay = DateTime.Today.ToString("yyyy-MM-dd");
        Add(WaterBoost);
        return true;
    }

    // --- Kış uykusu: ayda 2 ücretsiz gün, fazlası reklamla; her açılış yalnızca o günü korur ---
    public const int FreeRestsPerMonth = 2;

    private static string Month => DateTime.Today.ToString("yyyy-MM");

    public static bool WasResting(string day) => RestDays.Contains(day);

    private static HashSet<string> RestDays
    {
        get => SettingsService.RestDays.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        set
        {
            // Son 60 günü tut
            var cutoff = Key(DateTime.Today.AddDays(-60));
            SettingsService.RestDays = string.Join(",", value.Where(d => string.CompareOrdinal(d, cutoff) >= 0).OrderBy(d => d));
        }
    }

    public static int FreeRestsLeft =>
        Math.Max(0, FreeRestsPerMonth - (SettingsService.RestMonth == Month ? SettingsService.RestCount : 0));

    public enum RestResult { Started, Cancelled }

    // Ücretsiz hak varsa onu kullanır, yoksa reklam ister
    public static async Task<RestResult> StartRestAsync()
    {
        Update();
        if (IsResting) return RestResult.Started;

        if (FreeRestsLeft > 0)
        {
            if (SettingsService.RestMonth != Month)
            {
                SettingsService.RestMonth = Month;
                SettingsService.RestCount = 0;
            }
            SettingsService.RestCount += 1;
        }
        else if (!await AdService.ShowRewardedAsync(AdService.PlacementExtraRest))
            return RestResult.Cancelled;

        var days = RestDays;
        days.Add(Key(DateTime.Today));
        RestDays = days;
        Changed?.Invoke();
        return RestResult.Started;
    }

    // Aynı gün kapatılırsa hak geri verilmez (aç-kapa ile hak kasılmasın)
    public static void StopRest()
    {
        var days = RestDays;
        if (!days.Remove(Key(DateTime.Today))) return;
        RestDays = days;
        Changed?.Invoke();
    }
}
