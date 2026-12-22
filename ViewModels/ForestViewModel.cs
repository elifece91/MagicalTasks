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

    // Yıldız Tohumu varken her tür (şu anki dahil, yeniden dikilebilir) dikilebilir
    public bool CanPlant => seedReady;
    public string PlantText => IsUnlocked ? AppStrings.SpeciesPlant : string.Format(AppStrings.SpeciesPlantCostFormat, s.Cost);
    public double CardOpacity => IsUnlocked || seedReady ? 1.0 : 0.75;
}

// Ormandaki tamamlanmış bir ağaç
public sealed class ForestTreeItem(ForestTree t)
{
    public string Species => t.Species;
    public string Name => TreeSpecies.Get(t.Species).AncientName;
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
        var last = GardenService.Stages[^1];
        SeedText = StarSeedReady ? AppStrings.StarSeedText
            : string.Format(AppStrings.StarSeedLockedFormat, Math.Max(0, last.MinTasks - GardenService.Growth));
        SpeciesItems = TreeSpecies.All.Select(s => new SpeciesItem(s, StarSeedReady)).ToList();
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
        switch (ForestService.Plant(item.Species))
        {
            case ForestService.PlantResult.Planted:
                AudioService.PlayComplete();
                await page.DisplayAlertAsync(AppStrings.PlantedTitle, string.Format(AppStrings.PlantedTextFormat, oldName), AppStrings.Ok);
                break;
            case ForestService.PlantResult.NotEnoughDust:
                await page.DisplayAlertAsync(AppStrings.StarSeedTitle, string.Format(AppStrings.PlantNotEnoughFormat, item.Species.Cost), AppStrings.Ok);
                break;
        }
        Load();
    }
}
