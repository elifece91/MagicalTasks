using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Bahçe perisi: her birinin kendi rengi, kişiliği ve küçük bir yeteneği var
public sealed record Fairy(string Key, string NameEn, string NameTr, string TitleEn, string TitleTr, string Body, string Glow)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    public string Title => AppStrings.IsTurkish ? TitleTr : TitleEn;
    public Color BodyColor => Color.FromArgb(Body);
    public Color GlowColor => Color.FromArgb(Glow);
}

// Bahçe sayfasındaki peri satırı
public sealed class FairyOption(Fairy f)
{
    public Fairy Fairy => f;
    public string Key => f.Key;
    public string Name => f.Name;
    public string Title => f.Title;
    public bool IsUnlocked => FairyService.IsUnlocked(f);
    public bool IsLocked => !IsUnlocked;
    public bool IsActive => FairyService.ActiveKey == f.Key;
    public string PerkText => FairyService.PerkText(f.Key, FairyService.Level(f.Key));
    public string UnlockText => FairyService.UnlockText(f.Key);
    public string LevelText => FairyService.LevelText(f.Key);
    public string StatusText => IsActive ? AppStrings.FairyWithYou : LevelText;
    public double Opacity => IsUnlocked ? 1.0 : 0.55;
}

// Periler peri tozuyla alınmaz: emekle (seri, ağaç, görev) kazanılır.
// Yanındaki peri her gün görev yaptıkça dostluğu artar, dostluk yeteneğini güçlendirir.
public static class FairyService
{
    public static IReadOnlyList<Fairy> All { get; } =
    [
        new("lumi", "Lumi", "Lumi", "Fairy of Light", "Işık Perisi", "#FFE38A", "#FFF6CF"),
        new("nilu", "Nilu", "Nilu", "Fairy of Water", "Su Perisi", "#6FD3FF", "#D4F4FF"),
        new("ember", "Ember", "Ember", "Fairy of Fire", "Ateş Perisi", "#FF8A4C", "#FFD9B0"),
        new("flora", "Flora", "Flora", "Fairy of Blossoms", "Çiçek Perisi", "#8EE59C", "#E2FFD6"),
        new("selene", "Luna", "Luna", "Fairy of the Moon", "Ay Perisi", "#C2B3FF", "#F0ECFF"),
    ];

    // Dostluk seviyesi için gereken birlikte geçen gün (görev yapılan gün) sayıları
    private static readonly int[] LevelDays = [0, 3, 7, 14, 30];
    public const int MaxLevel = 5;

    public static event Action? Changed;

    private static string Today => DateTime.Today.ToString("yyyy-MM-dd");
    private static string Month => DateTime.Today.ToString("yyyy-MM");

    public static Fairy Get(string key) => All.FirstOrDefault(f => f.Key == key) ?? All[0];

    public static string ActiveKey
    {
        get
        {
            var key = Preferences.Default.Get("ActiveFairy", "lumi");
            return IsUnlocked(Get(key)) ? key : "lumi";
        }
        private set => Preferences.Default.Set("ActiveFairy", value);
    }

    public static Fairy Active => Get(ActiveKey);

    public static bool IsActive(string key) => ActiveKey == key;

    // Tamamlanan haftalık görevlerin toplamı (Luna için)
    public static int QuestsClaimedTotal
    {
        get => Preferences.Default.Get("QuestsClaimedTotal", 0);
        set => Preferences.Default.Set("QuestsClaimedTotal", value);
    }

    public static bool IsUnlocked(Fairy f) => AppConfig.UnlockAll || f.Key switch
    {
        "lumi" => true,
        "nilu" => SettingsService.BestStreak >= 7,
        "ember" => SettingsService.BestStreak >= 30,
        "flora" => ForestService.Trees.Count >= 3,
        "selene" => QuestsClaimedTotal >= 4,
        _ => false,
    };

    public static string UnlockText(string key) => key switch
    {
        "nilu" => string.Format(AppStrings.FairyUnlockStreakFormat, 7),
        "ember" => string.Format(AppStrings.FairyUnlockStreakFormat, 30),
        "flora" => string.Format(AppStrings.FairyUnlockTreesFormat, 3),
        "selene" => string.Format(AppStrings.FairyUnlockQuestsFormat, 4),
        _ => string.Empty,
    };

    public static bool Select(Fairy f)
    {
        if (!IsUnlocked(f)) return false;
        ActiveKey = f.Key;
        Changed?.Invoke();
        return true;
    }

    // --- Dostluk ---
    public static int DaysTogether(string key) => Preferences.Default.Get("FairyDays_" + key, 0);

    public static int Level(string key)
    {
        int days = DaysTogether(key), level = 1;
        for (int i = 1; i < LevelDays.Length; i++)
            if (days >= LevelDays[i]) level = i + 1;
        return level;
    }

    public static string LevelText(string key)
    {
        int level = Level(key);
        if (level >= MaxLevel) return string.Format(AppStrings.FairyLevelMaxFormat, level);
        int left = LevelDays[level] - DaysTogether(key);
        return string.Format(AppStrings.FairyLevelFormat, level, MaxLevel, left);
    }

    // Görev tamamlanınca: yanındaki periyle geçen güne say (günde bir kez)
    public static void OnTaskCompleted()
    {
        var key = ActiveKey;
        if (Preferences.Default.Get("FairyLastDay_" + key, string.Empty) == Today) return;
        Preferences.Default.Set("FairyLastDay_" + key, Today);
        Preferences.Default.Set("FairyDays_" + key, DaysTogether(key) + 1);
    }

    private static int ActiveLevel(string key) => IsActive(key) ? Level(key) : 0;

    // --- Yetenekler (yalnızca yanındaki perinin yeteneği çalışır) ---

    // Lumi: ilk görev bonusuna seviye kadar ek peri tozu
    public static int FirstBonusExtra => ActiveLevel("lumi");

    // Nilu: sulama daha ucuz
    public static int WaterDiscount => ActiveLevel("nilu") is var l and > 0 ? 2 + 2 * l : 0;

    // Ember: ayda bir ücretsiz seri kalkanı, ayrıca kurtarma peri tozu indirimi
    public static int RescueDiscount => ActiveLevel("ember") * 10;
    public static bool FreeShieldReady => ActiveLevel("ember") > 0 && Preferences.Default.Get("EmberShieldMonth", string.Empty) != Month;
    public static void UseFreeShield() => Preferences.Default.Set("EmberShieldMonth", Month);

    // Flora: ağaç günde bir büyü fazla büyür, ağaç daha yavaş susar
    public static int GrowthBonus => ActiveLevel("flora") > 0 ? 1 : 0;
    public static int DecayReduction => ActiveLevel("flora") * 2;

    // Luna: sandıktan seviye başına %10 fazla peri tozu
    public static int ChestBonus(int amount) => ActiveLevel("selene") is var l and > 0 ? (int)Math.Ceiling(amount * l * 0.10) : 0;

    public static string PerkText(string key, int level) => key switch
    {
        "lumi" => string.Format(AppStrings.FairyPerkLumi, level),
        "nilu" => string.Format(AppStrings.FairyPerkNilu, 2 + 2 * level),
        "ember" => string.Format(AppStrings.FairyPerkEmber, level * 10),
        "flora" => string.Format(AppStrings.FairyPerkFlora, level * 2),
        "selene" => string.Format(AppStrings.FairyPerkSelene, level * 10),
        _ => string.Empty,
    };

    // --- Konuşma: duruma göre motive eden sözler ---
    public static IReadOnlyList<string> Lines(int done, int total, int streak)
    {
        var tr = AppStrings.IsTurkish;
        var lines = new List<string>();
        var name = SettingsService.DisplayName;
        int hour = DateTime.Now.Hour;

        // Görev ihmal edilince sönen ışık
        if (RankService.LastLoss is var loss and > 0)
        {
            lines.Add(tr ? $"Seni çok özledik {name}... Görev yapılmayan günlerde {loss} peri ışığın söndü. Haydi yeniden parlayalım!"
                         : $"We missed you, {name}... {loss} of your fairy light faded while tasks waited. Let's shine again!");
            RankService.LastLoss = 0;
        }

        if (VitalityService.IsResting)
            lines.Add(tr ? "Ağacın kış uykusunda. Yarın birlikte uyandıracağız." : "Your tree is resting. We'll wake it together tomorrow.");
        else if (VitalityService.Mood == TreeMood.Dormant)
            lines.Add(tr ? "Ağacımız derin uykuda... Bir görev onu uyandırır, biliyorum!" : "Our tree is fast asleep... One task will wake it, I know it!");
        else if (VitalityService.NeedsCare)
            lines.Add(tr ? "Yapraklar biraz susadı. Bugün bir görev yapalım mı?" : "The leaves are a little thirsty. Shall we do a task today?");

        if (total > 0 && done == total)
        {
            lines.Add(tr ? $"Bugünün tüm büyülerini tamamladın {name}! Seninle gurur duyuyorum." : $"You finished every spell today, {name}! I'm so proud of you.");
            lines.Add(tr ? "Ağaç bu gece mutlu uyuyacak. Dinlenmeyi hak ettin." : "The tree will sleep happily tonight. You've earned your rest.");
        }
        else if (done == 0)
        {
            lines.Add(hour < 12
                ? (tr ? $"Günaydın {name}! İlk küçük görevle başlayalım mı?" : $"Good morning, {name}! Shall we start with one small task?")
                : (tr ? "Henüz geç değil. Tek bir görev bile ağacı sevindirir." : "It's not too late. Even one task makes the tree happy."));
            lines.Add(tr ? "En küçük görevi seç. Gerisi kendiliğinden gelir." : "Pick the smallest task. The rest will follow.");
        }
        else
        {
            int left = total - done;
            lines.Add(tr ? $"Harika gidiyorsun {name}! {left} görev kaldı." : $"You're doing great, {name}! {left} to go.");
            lines.Add(tr ? "Her biten görevde ağacın biraz daha parlıyor." : "With every task, your tree glows a little brighter.");
        }

        if (RankService.Next is { } next)
            lines.Add(tr ? $"Sevgili {name}, {next.Name} olmana {RankService.LightToNext} ışık kaldı!"
                         : $"Dear {name}, only {RankService.LightToNext} light until you become a {next.Name}!");

        if (streak >= 3)
            lines.Add(tr ? $"{streak} gündür birlikteyiz. Bu alevi söndürmeyelim!" : $"{streak} days together. Let's keep this flame alive!");

        if (GardenService.PointsLeftToday == 0)
            lines.Add(tr ? "Ağaç bugün yeterince büyüdü. Yarın daha da uzayacak." : "The tree grew enough today. Tomorrow it'll reach higher.");
        else if (GardenService.DaysToMax is var d and > 0)
            lines.Add(tr ? $"Ağacın tam büyümesine en az {d} gün var. Sabırla, birlikte." : $"At least {d} days until the tree is fully grown. Patience, together.");

        lines.Add(ActiveKey switch
        {
            "nilu" => tr ? "Su gibi ol: yavaş ama durmadan." : "Be like water: slow, but never stopping.",
            "ember" => tr ? "Küçük bir kıvılcım koca bir ateş yakar!" : "A tiny spark lights a great fire!",
            "flora" => tr ? "Çiçekler bir günde açmaz, ama her gün biraz açar." : "Flowers don't bloom in a day, but they bloom a little every day.",
            "selene" => tr ? "Ay bile her gece biraz değişir. Sen de büyüyorsun." : "Even the moon changes a little each night. So do you.",
            _ => tr ? "Işığın bugün de yolunu aydınlatsın." : "May your light guide the way today.",
        });

        return lines;
    }
}
