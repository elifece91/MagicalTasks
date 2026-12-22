using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Bir büyülü tema: vurgu rengi, parıltı rengi, yumuşak yazı rengi ve gece zemini.
// Cost: Peri Bahçesi dükkânında temayı açmak için gereken Peri Tozu (0 = ücretsiz).
public sealed record MagicTheme(string Key, string NameEn, string NameTr, string Accent, string Highlight, string Soft, string Deep, int Cost)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    public Color AccentColor => Color.FromArgb(Accent);
    public Color HighlightColor => Color.FromArgb(Highlight);
    public Color DeepColor => Color.FromArgb(Deep);
}

public static class ThemeService
{
    public static IReadOnlyList<MagicTheme> Themes { get; } =
    [
        new("fairy",    "Fairy Dust",      "Peri Tozu",       "#FF1493", "#FFD700", "#FFD1DC", "#0B0A2A", 0),
        new("moon",     "Moonlight",       "Ay Işığı",        "#5A8DFF", "#8FE3FF", "#D6E8FF", "#060F26", 300),
        new("emerald",  "Emerald Forest",  "Zümrüt Orman",    "#22D98E", "#F5D76E", "#D4FBE8", "#03170E", 500),
        new("lavender", "Lavender Dream",  "Lavanta Rüyası",  "#B57BFF", "#FFB3E6", "#EBDDFF", "#120A28", 800),
        new("dragon",   "Dragon Fire",     "Ejderha Ateşi",   "#FF5A2E", "#FFC857", "#FFE0CC", "#1C0805", 1100),
        new("stardust", "Stardust",        "Yıldız Tozu",     "#9D8CFF", "#FFE08A", "#ECE6FF", "#07061A", 1500),
    ];

    public static event Action? ThemeChanged;

    public static MagicTheme Saved =>
        Themes.FirstOrDefault(t => t.Key == SettingsService.ThemeKey) ?? Themes[0];

    // Reklamla açılan 24 saatlik tema denemesi
    public static TimeSpan TrialLength { get; } = TimeSpan.FromHours(24);

    public static MagicTheme? Trial
    {
        get
        {
            var key = SettingsService.TrialThemeKey;
            if (string.IsNullOrEmpty(key) || DateTime.Now.Ticks >= SettingsService.TrialThemeUntil) return null;
            var t = Themes.FirstOrDefault(x => x.Key == key);
            return t is null || SettingsService.UnlockedThemes.Contains(t.Key) ? null : t;
        }
    }

    public static TimeSpan TrialLeft => Trial is null ? TimeSpan.Zero
        : TimeSpan.FromTicks(SettingsService.TrialThemeUntil - DateTime.Now.Ticks);

    public static MagicTheme Current => Trial ?? Saved;

    private static string? _appliedKey;

    // Uygulama açılırken (sayfalar oluşmadan önce) çağrılır
    public static void ApplySaved() => Apply(Current);

    // Uygulamaya dönülünce: deneme süresi bittiyse eski temaya dön
    public static void CheckTrialExpired()
    {
        if (_appliedKey != null && _appliedKey != Current.Key)
        {
            Apply(Current);
            ThemeChanged?.Invoke();
        }
    }

    public static void StartTrial(MagicTheme theme)
    {
        SettingsService.TrialThemeKey = theme.Key;
        SettingsService.TrialThemeUntil = DateTime.Now.Add(TrialLength).Ticks;
        Apply(theme);
        ThemeChanged?.Invoke();
    }

    public static void Select(MagicTheme theme)
    {
        bool hadTrial = Trial != null;
        SettingsService.TrialThemeKey = string.Empty;
        if (theme.Key == SettingsService.ThemeKey && !hadTrial)
            return;
        SettingsService.ThemeKey = theme.Key;
        Apply(theme);
        ThemeChanged?.Invoke();
    }

    public static void Apply(MagicTheme theme)
    {
        var res = Application.Current?.Resources;
        if (res is null)
            return;
        _appliedKey = theme.Key;

        var accent = theme.AccentColor;
        var highlight = theme.HighlightColor;
        var soft = Color.FromArgb(theme.Soft);

        res["Accent"] = accent;
        res["AccentDim"] = accent.WithAlpha(0.8f);
        res["AccentFaint"] = accent.WithAlpha(0.33f);
        res["Highlight"] = highlight;
        res["SoftText"] = soft;
        res["SoftTextDim"] = soft.WithAlpha(0.67f);
        res["NightDeep"] = theme.DeepColor;
        res["AccentBrush"] = new SolidColorBrush(accent);
        res["HighlightBrush"] = new SolidColorBrush(highlight);
        res["MagicStrokeBrush"] = new LinearGradientBrush(
            [new GradientStop(accent, 0f), new GradientStop(highlight, 1f)],
            new Point(0, 0), new Point(1, 1));

        ApplyStatusBar(theme.DeepColor);
    }

    // Kodda renk gereken yerler için (ör. parıltı animasyonu)
    public static Color GetColor(string key, Color fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var v) == true && v is Color c ? c : fallback;

    private static void ApplyStatusBar(Color color)
    {
#if ANDROID
        var activity = Platform.CurrentActivity;
        if (activity?.Window is { } window)
        {
            var native = Android.Graphics.Color.Argb(255, (int)(color.Red * 255), (int)(color.Green * 255), (int)(color.Blue * 255));
#pragma warning disable CA1422
            window.SetStatusBarColor(native);
            window.SetNavigationBarColor(native);
#pragma warning restore CA1422
        }
#endif
    }
}
