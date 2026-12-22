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
    public const int WaterCost = 20;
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
        bool resting = SettingsService.VacationMode;
        for (var d = checkedThrough.AddDays(1); d <= yesterday; d = d.AddDays(1))
        {
            if (!resting && StatsService.CountOn(d) == 0)
                vitality -= DecayPerDay;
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

    public static bool IsResting => SettingsService.VacationMode;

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

    // Kış uykusu (tatil modu): açıkken geçen günler solmaya sayılmaz
    public static void SetResting(bool resting)
    {
        Update();
        SettingsService.VacationMode = resting;
        Changed?.Invoke();
    }
}
