using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Bahçe süsleri: peri tozuyla alınır, istenince bahçeden kaldırılıp geri konabilir
public static class DecorationService
{
    private static HashSet<string> Split(string raw) =>
        raw.Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static HashSet<string> Owned
    {
        get => AppConfig.UnlockAll ? Decoration.All.Select(d => d.Key).ToHashSet()
            : Split(Preferences.Default.Get("OwnedDecor", string.Empty));
        private set => Preferences.Default.Set("OwnedDecor", string.Join(",", value));
    }

    private static HashSet<string> Hidden
    {
        get => Split(Preferences.Default.Get("HiddenDecor", string.Empty));
        set => Preferences.Default.Set("HiddenDecor", string.Join(",", value));
    }

    // Ağaçta çizilecek süsler (virgüllü anahtar listesi)
    public static string ActiveKeys => string.Join(",", Owned.Except(Hidden));

    public static IReadOnlyList<DecorationOption> Options()
    {
        var owned = Owned;
        var hidden = Hidden;
        return Decoration.All.Select(d => new DecorationOption(d, owned.Contains(d.Key), !hidden.Contains(d.Key))).ToList();
    }

    // Dokununca: alınmadıysa satın alma onayı, alındıysa göster / kaldır
    public static async Task PickAsync(Decoration d)
    {
        var page = Shell.Current?.CurrentPage;
        if (page is null) return;

        var owned = Owned;
        if (!owned.Contains(d.Key))
        {
            if (GamificationService.Mana < d.Cost)
            {
                await page.DisplayAlertAsync(d.Name,
                    string.Format(AppStrings.ShopNotEnoughFormat, d.Cost, d.Cost - GamificationService.Mana), AppStrings.Ok);
                return;
            }
            bool buy = await page.DisplayAlertAsync(d.Name, string.Format(AppStrings.ShopConfirmFormat, d.Cost),
                AppStrings.ShopBuy, AppStrings.Cancel);
            if (!buy || !GamificationService.TrySpend(d.Cost)) return;
            owned.Add(d.Key);
            Owned = owned;
            var h = Hidden;
            h.Remove(d.Key);
            Hidden = h;
            AudioService.PlayComplete();
            return;
        }

        var hidden = Hidden;
        if (!hidden.Remove(d.Key)) hidden.Add(d.Key);
        Hidden = hidden;
        AudioService.PlayWaterDrop();
    }

    // Yedekleme için
    public static string OwnedRaw
    {
        get => Preferences.Default.Get("OwnedDecor", string.Empty);
        set => Preferences.Default.Set("OwnedDecor", value ?? string.Empty);
    }

    public static string HiddenRaw
    {
        get => Preferences.Default.Get("HiddenDecor", string.Empty);
        set => Preferences.Default.Set("HiddenDecor", value ?? string.Empty);
    }
}
