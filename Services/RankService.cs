using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

public sealed record FairyRank(int Index, int MinLight, string NameEn, string NameTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
}

// Kullanıcının kendi peri rütbesi: görev yaptıkça "peri ışığı" toplanır ve rütbe yükselir.
// Görev yapılmayan her gün ışık söner (art arda kaçan günlerde daha çok); rütbe düşebilir.
public static class RankService
{
    public static IReadOnlyList<FairyRank> Ranks { get; } =
    [
        new(0, 0, "Bud Sprite", "Tomurcuk Perisi"),
        new(1, 40, "Sprout Fairy", "Filiz Perisi"),
        new(2, 100, "Dew Fairy", "Çiy Perisi"),
        new(3, 200, "Blossom Fairy", "Çiçek Perisi"),
        new(4, 350, "Wind Fairy", "Rüzgâr Perisi"),
        new(5, 550, "Star Fairy", "Yıldız Perisi"),
        new(6, 800, "Dawn Fairy", "Şafak Perisi"),
        new(7, 1100, "Fairy Sage", "Peri Bilgesi"),
        new(8, 1500, "Ancient Fairy", "Kadim Peri"),
    ];

    public const int LightPerTask = 2;
    public const int TasksPerDay = 6;       // günde en fazla 6 görev ışık verir
    public const int PerfectDayBonus = 5;
    public const int MissPenalty = 10;      // art arda kaçan her gün 10 daha fazla söner
    public const int MaxMissPenalty = 30;

    private static string Key(DateTime d) => d.ToString("yyyy-MM-dd");
    private static string Today => Key(DateTime.Today);

    public static int Light
    {
        get { Update(); return Preferences.Default.Get("RankLight", 0); }
        private set => Preferences.Default.Set("RankLight", Math.Max(0, value));
    }

    public static FairyRank Current => Ranks.Last(r => Light >= r.MinLight);
    public static FairyRank? Next => Ranks.FirstOrDefault(r => r.MinLight > Light);
    public static int LightToNext => Next is { } n ? n.MinLight - Light : 0;

    // Mevcut rütbeden bir sonrakine ilerleme (0..1)
    public static double Progress
    {
        get
        {
            var c = Current;
            if (Next is not { } n) return 1;
            return (Light - c.MinLight) / (double)(n.MinLight - c.MinLight);
        }
    }

    // Son uygulanan ceza (peri bunu söyler); gösterilince sıfırlanır
    public static int LastLoss
    {
        get => Preferences.Default.Get("RankLastLoss", 0);
        set => Preferences.Default.Set("RankLastLoss", value);
    }

    // Geçen günleri değerlendirir: görev yapılmayan ve kış uykusunda olunmayan her gün ışık söner
    public static void Update()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        var raw = Preferences.Default.Get("RankCheckedThrough", string.Empty);
        if (!DateTime.TryParse(raw, out var checkedThrough))
        {
            // İlk açılış: önceki emek boşa gitmesin, geçmiş görevlerden başlangıç ışığı (en fazla Çiçek Perisi)
            Preferences.Default.Set("RankCheckedThrough", Key(yesterday));
            int start = Math.Min(SettingsService.TotalCompleted * LightPerTask, 200);
            Preferences.Default.Set("RankLight", start);
            Preferences.Default.Set("RankSeen", Ranks.Last(r => start >= r.MinLight).Index);
            return;
        }
        if (checkedThrough >= yesterday) return;

        int light = Preferences.Default.Get("RankLight", 0);
        int missRun = Preferences.Default.Get("RankMissRun", 0);
        int lost = 0;
        for (var d = checkedThrough.AddDays(1); d <= yesterday; d = d.AddDays(1))
        {
            if (VitalityService.WasResting(Key(d))) continue;
            if (StatsService.CountOn(d) > 0) { missRun = 0; continue; }
            missRun++;
            int p = Math.Min(MaxMissPenalty, MissPenalty * missRun);
            lost += Math.Min(p, light);
            light = Math.Max(0, light - p);
        }
        Preferences.Default.Set("RankLight", light);
        Preferences.Default.Set("RankMissRun", missRun);
        Preferences.Default.Set("RankCheckedThrough", Key(yesterday));
        if (lost > 0) LastLoss += lost;
    }

    private static int TasksToday
    {
        get => Preferences.Default.Get("RankTasksDay", string.Empty) == Today ? Preferences.Default.Get("RankTasksToday", 0) : 0;
        set
        {
            Preferences.Default.Set("RankTasksDay", Today);
            Preferences.Default.Set("RankTasksToday", value);
        }
    }

    public static void OnTaskCompleted()
    {
        Update();
        Preferences.Default.Set("RankMissRun", 0);
        if (TasksToday >= TasksPerDay) return;
        TasksToday += 1;
        Light += LightPerTask;
    }

    public static void OnTaskUncompleted()
    {
        if (TasksToday <= 0) return;
        TasksToday -= 1;
        Light -= LightPerTask;
    }

    public static void OnPerfectDay() => Light += PerfectDayBonus;

    // Rütbe değişimi kullanıcıya bir kez gösterilsin diye son görülen rütbe saklanır
    // Döner: +1 yükseldi, -1 düştü, 0 değişmedi
    public static int TakeRankChange()
    {
        int seen = Preferences.Default.Get("RankSeen", -1);
        int now = Current.Index;
        Preferences.Default.Set("RankSeen", now);
        if (seen < 0) return 0;
        return Math.Sign(now - seen);
    }

    public static string ProgressText => Next is { } n
        ? string.Format(AppStrings.RankNextFormat, LightToNext, n.Name)
        : AppStrings.RankMax;
}
