using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Tür listesindeki bir satır
public sealed class SpeciesItem(TreeSpecies s, bool seedReady)
{
    public TreeSpecies Species => s;
    public string Key => s.Key;
    public string Name => s.Name;
    public string Description => s.Description;
    public bool IsCurrent { get; } = ForestService.CurrentSpecies.Key == s.Key;
    public bool IsUnlocked { get; } = ForestService.IsUnlocked(s);

    public string StatusText => IsCurrent ? AppStrings.SpeciesCurrent
        : IsUnlocked ? AppStrings.SpeciesOwned
        : string.Format(AppStrings.SpeciesCostFormat, s.Cost);

    // Bu türden ormana taşınan ağaç sayısı kadar yıldız (en fazla 5)
    public int Stars { get; } = ForestService.StarsFor(s.Key);
    public string StarsText => ForestService.StarsText(Stars);
    public bool IsSeasonal => s.IsSeasonal;
    public string SeasonText => string.Format(AppStrings.SeasonalLeftFormat, ForestService.SeasonDaysLeft);

    // Yıldız Tohumu varken her tür (şu anki dahil, yeniden dikilebilir) dikilebilir
    public bool CanPlant => seedReady;
    public string PlantText => IsUnlocked ? AppStrings.SpeciesPlant : string.Format(AppStrings.SpeciesPlantCostFormat, s.Cost);
    public double CardOpacity => IsUnlocked || seedReady ? 1.0 : 0.75;
}

// Ormandaki tamamlanmış bir ağaç
public sealed class ForestTreeItem(ForestTree t)
{
    public string Species => t.Species;
    public bool Shiny => t.Shiny;
    public string Name => (t.Shiny ? AppStrings.ShinyPrefix : string.Empty) + TreeSpecies.Get(t.Species).AncientName;
    public string DateText => DateTime.TryParse(t.Completed, out var d)
        ? string.Format(AppStrings.ForestGrownFormat, d.ToString("d MMM yyyy", AppStrings.Culture))
        : string.Empty;
}

public partial class ForestViewModel : ObservableObject
{
    [ObservableProperty] private bool _starSeedReady;
    [ObservableProperty] private string _seedText = string.Empty;
    [ObservableProperty] private IReadOnlyList<SpeciesItem> _speciesItems = [];
    [ObservableProperty] private IReadOnlyList<ForestTreeItem> _forestItems = [];
    [ObservableProperty] private bool _hasForest;
    [ObservableProperty] private bool _forestEmpty;
    [ObservableProperty] private string _manaText = string.Empty;

    public void Load()
    {
        StarSeedReady = ForestService.StarSeedReady;
        SeedText = StarSeedReady ? AppStrings.StarSeedText
            : string.Format(AppStrings.StarSeedLockedFormat, Math.Max(1, GardenService.DaysToMax));
        // Mevsimlik ağaçlardan yalnızca bu ayınki listelenir (en üstte)
        SpeciesItems = TreeSpecies.All.Where(s => s.IsAvailable)
            .OrderByDescending(s => s.IsSeasonal)
            .Select(s => new SpeciesItem(s, StarSeedReady)).ToList();
        var trees = ForestService.Trees.Select(t => new ForestTreeItem(t)).Reverse().ToList();
        ForestItems = trees;
        HasForest = trees.Count > 0;
        ForestEmpty = !HasForest;
        ManaText = GamificationService.Mana.ToString();
    }

    [RelayCommand]
    private async Task PlantAsync(SpeciesItem item)
    {
        var page = Shell.Current?.CurrentPage;
        if (item == null || page == null) return;

        bool ok = await page.DisplayAlertAsync(string.Format(AppStrings.PlantConfirmTitleFormat, item.Name),
            AppStrings.PlantConfirmText, AppStrings.PlantYes, AppStrings.Cancel);
        if (!ok) return;

        var oldName = ForestService.CurrentSpecies.AncientName;
        if (ForestService.CurrentShiny) oldName = AppStrings.ShinyPrefix + oldName;
        switch (ForestService.Plant(item.Species))
        {
            case ForestService.PlantResult.Planted:
                AudioService.PlayComplete();
                var text = string.Format(AppStrings.PlantedTextFormat, oldName);
                if (ForestService.CurrentShiny) text += "\n\n" + AppStrings.ShinySeedText;
                await page.DisplayAlertAsync(ForestService.CurrentShiny ? AppStrings.ShinySeedTitle : AppStrings.PlantedTitle, text, AppStrings.Ok);
                break;
            case ForestService.PlantResult.NotEnoughDust:
                await page.DisplayAlertAsync(AppStrings.StarSeedTitle, string.Format(AppStrings.PlantNotEnoughFormat, item.Species.Cost), AppStrings.Ok);
                break;
        }
        Load();
    }
}
