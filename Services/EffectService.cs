using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Arka plan efekti (büyülü atmosfer)
public sealed record ScreenEffect(string Key, int Cost, string Icon, string NameEn, string NameTr, string DescEn, string DescTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    public string Description => AppStrings.IsTurkish ? DescTr : DescEn;
}

// Dükkân satırı
public sealed class EffectOption(ScreenEffect e, bool owned, bool selected)
{
    public ScreenEffect Effect => e;
    public string Icon => e.Icon;
    public string Name => e.Name;
    public string Description => e.Description;
    public bool IsOwned => owned;
    public bool IsLocked => !owned;
    public bool IsSelected => selected;
    public string CostText => e.Cost.ToString();
    public string StatusText => selected ? AppStrings.EffectInUse : owned ? AppStrings.ShopOwned : string.Empty;
    public double IconOpacity => owned ? 1.0 : 0.5;
}

// Ateşböcekleri ücretsiz; diğer atmosferler peri tozuyla açılır
public static class EffectService
{
    public static IReadOnlyList<ScreenEffect> All { get; } =
    [
        new("fireflies", 0, Icons.Sparkle, "Fireflies", "Ateşböcekleri", "Little lights drifting through the night.", "Gecede süzülen minik ışıklar."),
        new("dust", 400, Icons.Stars, "Fairy dust shower", "Peri tozu yağmuru", "Golden sparkles fall softly.", "Altın kıvılcımlar usulca yağar."),
        new("snow", 500, Icons.Snow, "Snowfall", "Kar yağışı", "Quiet snowflakes drift down.", "Sessiz kar taneleri süzülür."),
        new("petals", 600, Icons.Spa, "Flying petals", "Uçuşan yapraklar", "Cherry petals dance in the wind.", "Kiraz yaprakları rüzgârda dans eder."),
        new("stars", 700, Icons.Star, "Shooting stars", "Yıldız kayması", "Twinkling stars and a wish now and then.", "Göz kırpan yıldızlar, arada bir de dilek."),
        new("wisps", 900, Icons.Moon, "Fairy lights", "Peri ışıkları", "Soft glowing orbs float like a dream.", "Yumuşak ışık küreleri rüya gibi süzülür."),
    ];

    public static event Action? Changed;

    private static HashSet<string> OwnedRaw =>
        Preferences.Default.Get("OwnedEffects", string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static bool IsOwned(ScreenEffect e) => AppConfig.UnlockAll || e.Cost == 0 || OwnedRaw.Contains(e.Key);

    public static string SelectedKey
    {
        get => Preferences.Default.Get("ScreenEffect", "fireflies");
        private set => Preferences.Default.Set("ScreenEffect", value);
    }

    public static bool Enabled
    {
        get => Preferences.Default.Get("EffectsEnabled", true);
        set
        {
            Preferences.Default.Set("EffectsEnabled", value);
            Changed?.Invoke();
        }
    }

    // Çizilecek efekt ("none" = kapalı)
    public static string ActiveKey
    {
        get
        {
            if (!Enabled) return "none";
            var e = All.FirstOrDefault(x => x.Key == SelectedKey);
            return e != null && IsOwned(e) ? e.Key : "fireflies";
        }
    }

    public static IReadOnlyList<EffectOption> Options()
    {
        var active = ActiveKey;
        return All.Select(e => new EffectOption(e, IsOwned(e), e.Key == active)).ToList();
    }

    public static async Task PickAsync(ScreenEffect e)
    {
        var page = Shell.Current?.CurrentPage;
        if (page is null) return;

        if (!IsOwned(e))
        {
            if (GamificationService.Mana < e.Cost)
            {
                await page.DisplayAlertAsync(e.Name,
                    string.Format(AppStrings.ShopNotEnoughFormat, e.Cost, e.Cost - GamificationService.Mana), AppStrings.Ok);
                return;
            }
            bool buy = await page.DisplayAlertAsync(e.Name, string.Format(AppStrings.ShopConfirmFormat, e.Cost),
                AppStrings.ShopBuy, AppStrings.Cancel);
            if (!buy || !GamificationService.TrySpend(e.Cost)) return;
            var owned = OwnedRaw;
            owned.Add(e.Key);
            Preferences.Default.Set("OwnedEffects", string.Join(",", owned));
            AudioService.PlayComplete();
        }
        else
            AudioService.PlayWaterDrop();

        SelectedKey = e.Key;
        Preferences.Default.Set("EffectsEnabled", true);
        Changed?.Invoke();
    }
}
