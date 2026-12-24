using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Not kâğıdı (Parşömen)
public sealed record NotePaper(string Key, int Cost, string NameEn, string NameTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
}

// Not yazı tipi; Scale: aynı punto için harf boyunu dengeler
public sealed record NoteFont(string Key, int Cost, string? Family, double Scale, string NameEn, string NameTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
}

// Parşömenler ve yazı tipleri: bazıları ücretsiz, diğerleri peri tozuyla açılır
public static class NoteStyleService
{
    public static IReadOnlyList<NotePaper> Papers { get; } =
    [
        new("", 0, "Night glass", "Gece camı"),
        new("lined", 0, "Lined notebook", "Çizgili defter"),
        new("grid", 0, "Grid notebook", "Kareli defter"),
        new("parchment", 250, "Old parchment", "Eski parşömen"),
        new("starry", 300, "Starry night", "Yıldızlı gece"),
        new("moon", 350, "Moonlight", "Ay ışığı"),
        new("flowers", 400, "Fairy garden", "Peri bahçesi"),
    ];

    public static IReadOnlyList<NoteFont> Fonts { get; } =
    [
        new("", 0, null, 1.0, "Classic", "Klasik"),
        new("caveat", 0, "NoteCaveat", 1.3, "Handwriting", "El yazısı"),
        new("patrick", 0, "NotePatrick", 1.12, "Notebook", "Defter yazısı"),
        new("cormorant", 200, "NoteCormorant", 1.15, "Storybook", "Masal kitabı"),
        new("vibes", 300, "FantasyFont", 1.5, "Enchanted", "Zarif büyü"),
    ];

    public static NotePaper GetPaper(string? key) => Papers.FirstOrDefault(p => p.Key == (key ?? string.Empty)) ?? Papers[0];
    public static NoteFont GetFont(string? key) => Fonts.FirstOrDefault(f => f.Key == (key ?? string.Empty)) ?? Fonts[0];

    private static HashSet<string> Owned(string pref) =>
        Preferences.Default.Get(pref, string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static bool IsOwned(NotePaper p) => AppConfig.UnlockAll || p.Cost == 0 || Owned("OwnedPapers").Contains(p.Key);
    public static bool IsOwned(NoteFont f) => AppConfig.UnlockAll || f.Cost == 0 || Owned("OwnedNoteFonts").Contains(f.Key);

    public static Task<bool> UnlockAsync(NotePaper p) => UnlockAsync("OwnedPapers", p.Key, p.Name, p.Cost, IsOwned(p));
    public static Task<bool> UnlockAsync(NoteFont f) => UnlockAsync("OwnedNoteFonts", f.Key, f.Name, f.Cost, IsOwned(f));

    // Sahip değilse satın almayı önerir; kullanılabilir olduysa true
    private static async Task<bool> UnlockAsync(string pref, string key, string name, int cost, bool owned)
    {
        if (owned) return true;
        var page = Shell.Current?.CurrentPage;
        if (page is null) return false;
        if (GamificationService.Mana < cost)
        {
            await page.DisplayAlertAsync(name,
                string.Format(AppStrings.StyleNotEnoughFormat, cost, cost - GamificationService.Mana), AppStrings.Ok);
            return false;
        }
        bool buy = await page.DisplayAlertAsync(name, string.Format(AppStrings.StyleConfirmFormat, name, cost),
            AppStrings.ShopBuy, AppStrings.Cancel);
        if (!buy || !GamificationService.TrySpend(cost)) return false;
        var set = Owned(pref);
        set.Add(key);
        Preferences.Default.Set(pref, string.Join(",", set));
        AudioService.PlayComplete();
        return true;
    }
}
