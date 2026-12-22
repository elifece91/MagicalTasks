using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Haftalık görev satırı
public sealed class QuestItem(Quest q)
{
    public Quest Quest => q;
    public string Icon => q.Icon;
    public string Title => q.Title;
    public int Done { get; } = QuestService.ProgressOf(q);
    public double Progress => (double)Done / q.Goal;
    public string ProgressText => $"{Done}/{q.Goal}";
    public string RewardText => "+" + q.Reward;
    public bool IsClaimed { get; } = QuestService.IsClaimed(q);
    public bool CanClaim => !IsClaimed && Done >= q.Goal;
    public bool ShowReward => !IsClaimed && !CanClaim;
    public double RowOpacity => IsClaimed ? 0.55 : 1.0;
}

// Başarım satırı
public sealed class AchievementItem(Achievement a)
{
    public string Icon => a.Icon;
    public string Title => a.Title;
    public string Description => a.Description;
    public string RewardText => string.Format(AppStrings.RewardFormat, a.Reward);
    public bool IsEarned { get; } = GardenService.IsEarned(a);
    public double RowOpacity => IsEarned ? 1.0 : 0.5;
}

public partial class GardenViewModel : ObservableObject
{
    [ObservableProperty] private double _growth;
    [ObservableProperty] private string _stageName = string.Empty;
    [ObservableProperty] private string _stageDescription = string.Empty;
    [ObservableProperty] private string _stageText = string.Empty;
    [ObservableProperty] private double _stageProgress;
    [ObservableProperty] private string _nextText = string.Empty;
    [ObservableProperty] private string _manaText = string.Empty;
    [ObservableProperty] private string _streakText = string.Empty;
    [ObservableProperty] private string _totalText = string.Empty;
    [ObservableProperty] private IReadOnlyList<ThemeOption> _shopItems = [];
    [ObservableProperty] private IReadOnlyList<AchievementItem> _achievements = [];
    [ObservableProperty] private string _achievementsCountText = string.Empty;

    // --- Canlılık ---
    [ObservableProperty] private double _vitalityValue = 1;
    [ObservableProperty] private string _vitalityText = string.Empty;
    [ObservableProperty] private string _moodName = string.Empty;
    [ObservableProperty] private string _moodDescription = string.Empty;
    [ObservableProperty] private string _moodIcon = string.Empty;
    [ObservableProperty] private bool _needsCare;
    [ObservableProperty] private bool _isResting;
    [ObservableProperty] private bool _freeWaterVisible;
    [ObservableProperty] private string _speciesKey = "light";
    [ObservableProperty] private bool _isShiny;
    [ObservableProperty] private string _decorKeys = string.Empty;
    [ObservableProperty] private IReadOnlyList<QuestItem> _questItems = [];
    [ObservableProperty] private string _questDaysText = string.Empty;
    [ObservableProperty] private IReadOnlyList<DecorationOption> _decorItems = [];
    [ObservableProperty] private IReadOnlyList<EffectOption> _effectItems = [];
    [ObservableProperty] private IReadOnlyList<FairyOption> _fairyItems = [];
    [ObservableProperty] private string _fairyKey = "lumi";
    [ObservableProperty] private string _forestText = string.Empty;
    [ObservableProperty] private bool _starSeedReady;
    public string WaterText => string.Format(AppStrings.WaterButtonFormat, VitalityService.WaterCost);

    // Sayfa ağaçta sulama animasyonunu oynatsın diye
    public event Action? Watered;

    private bool _loading;

    private void LoadVitality()
    {
        VitalityValue = VitalityService.Fraction;
        VitalityText = $"{VitalityService.Vitality}/{VitalityService.Max}";
        MoodName = VitalityService.MoodName;
        MoodDescription = VitalityService.MoodDescription;
        MoodIcon = VitalityService.MoodIcon;
        NeedsCare = VitalityService.NeedsCare;
        FreeWaterVisible = VitalityService.FreeWaterReady && AdService.CanShowRewarded;
        int left = VitalityService.FreeRestsLeft;
        RestInfoText = VitalityService.IsResting ? AppStrings.RestOnToday
            : left > 0 ? string.Format(AppStrings.RestLeftFormat, left, VitalityService.FreeRestsPerMonth)
            : AppStrings.RestNeedAd;
        _loading = true;
        IsResting = VitalityService.IsResting;
        _loading = false;
    }

    [ObservableProperty] private string _restInfoText = string.Empty;

    partial void OnIsRestingChanged(bool value)
    {
        if (_loading || value == VitalityService.IsResting) return;
        if (value)
            _ = StartRestAsync();
        else
        {
            VitalityService.StopRest();
            LoadVitality();
        }
    }

    private async Task StartRestAsync()
    {
        if (await VitalityService.StartRestAsync() == VitalityService.RestResult.Started)
            AudioService.PlayWaterDrop();
        LoadVitality(); // reklam izlenmediyse anahtar geri kapanır
    }

    [RelayCommand]
    private async Task WaterAsync()
    {
        var page = Shell.Current?.CurrentPage;
        switch (VitalityService.Water())
        {
            case VitalityService.WaterResult.Watered:
                AudioService.PlayComplete();
                Watered?.Invoke();
                ManaText = GamificationService.Mana.ToString();
                LoadVitality();
                break;
            case VitalityService.WaterResult.AlreadyFull:
                if (page != null) await page.DisplayAlertAsync(AppStrings.MoodRadiant, AppStrings.WaterFull, AppStrings.Ok);
                break;
            default:
                if (page != null) await page.DisplayAlertAsync(AppStrings.MoodThirsty,
                    string.Format(AppStrings.WaterNotEnoughFormat, VitalityService.WaterCost), AppStrings.Ok);
                break;
        }
    }

    // Günde bir kez: reklam izle, peri tozu harcamadan sula
    [RelayCommand]
    private async Task FreeWaterAsync()
    {
        if (await VitalityService.WaterFreeAsync())
        {
            AudioService.PlayComplete();
            Watered?.Invoke();
        }
        LoadVitality();
    }

    [RelayCommand]
    private void ClaimQuest(QuestItem item)
    {
        if (item == null || !QuestService.Claim(item.Quest)) return;
        AudioService.PlayComplete();
        Load();
    }

    [RelayCommand]
    private async Task PickEffectAsync(EffectOption option)
    {
        if (option == null) return;
        await EffectService.PickAsync(option.Effect);
        Load();
    }

    [RelayCommand]
    private async Task PickFairyAsync(FairyOption option)
    {
        if (option == null) return;
        if (option.IsLocked)
        {
            await Shell.Current.DisplayAlertAsync(option.Name, option.UnlockText, AppStrings.Ok);
            return;
        }
        if (FairyService.Select(option.Fairy))
            AudioService.PlayComplete();
        Load();
    }

    [RelayCommand]
    private async Task PickDecorAsync(DecorationOption option)
    {
        if (option == null) return;
        await DecorationService.PickAsync(option.Decoration);
        Load();
    }

    [RelayCommand]
    private Task OpenForestAsync()
    {
        AudioService.PlayWaterDrop();
        return Shell.Current?.GoToAsync(nameof(Views.ForestPage)) ?? Task.CompletedTask;
    }

    [RelayCommand]
    private Task OpenStatsAsync()
    {
        AudioService.PlayWaterDrop();
        return Shell.Current?.GoToAsync(nameof(Views.StatsPage)) ?? Task.CompletedTask;
    }

    public void Load()
    {
        // Uygulama güncellendiğinde eski ilerlemeye göre hak edilen başarımlar da verilsin
        GardenService.CheckAchievements();

        var stage = GardenService.CurrentStage;
        var next = GardenService.NextStage;
        Growth = GardenService.GrowthValue;
        StageName = GardenService.StageNameFor(stage);
        StageDescription = stage.Description;
        StageText = string.Format(AppStrings.StageFormat, stage.Level + 1, GardenService.Stages.Count);
        // Ormanda ağaç varsa (ya da ilk tür değilse) şu anki türün adı da görünsün
        if (ForestService.Trees.Count > 0 || ForestService.CurrentSpecies.Key != "light")
            StageText += " · " + ForestService.CurrentSpecies.Name;
        StageProgress = GardenService.StageProgress;
        int left = GardenService.PointsToNext;
        int today = GardenService.PointsLeftToday;
        NextText = next is null ? AppStrings.GardenMax
            : (left == 1 ? AppStrings.GardenNextOne : string.Format(AppStrings.GardenNextFormat, left))
              + "\n" + (today > 0 ? string.Format(AppStrings.GardenTodayLeftFormat, today) : AppStrings.GardenTodayFull);

        ManaText = GamificationService.Mana.ToString();
        StreakText = string.Format(AppStrings.BestStreakFormat, SettingsService.BestStreak);
        TotalText = string.Format(AppStrings.TotalTasksFormat, SettingsService.TotalCompleted);

        VitalityService.Update();
        LoadVitality();

        SpeciesKey = ForestService.CurrentSpecies.Key;
        IsShiny = ForestService.CurrentShiny;
        if (IsShiny) StageText += " · " + AppStrings.ShinyTag;
        DecorKeys = DecorationService.ActiveKeys;
        QuestItems = QuestService.ThisWeek.Select(q => new QuestItem(q)).ToList();
        QuestDaysText = string.Format(AppStrings.QuestsDaysLeftFormat, QuestService.DaysLeft);
        DecorItems = DecorationService.Options();
        EffectItems = EffectService.Options();
        FairyItems = FairyService.All.Select(f => new FairyOption(f)).ToList();
        FairyKey = FairyService.ActiveKey;
        OnPropertyChanged(nameof(WaterText));
        int forest = ForestService.Trees.Count;
        ForestText = forest > 0 ? string.Format(AppStrings.ForestCardFormat, forest) : AppStrings.ForestCardEmpty;
        StarSeedReady = ForestService.StarSeedReady;

        ShopItems = ThemeService.Themes.Select(t => new ThemeOption(t)).ToList();
        var items = GardenService.Achievements.Select(a => new AchievementItem(a))
            .OrderByDescending(a => a.IsEarned).ToList();
        Achievements = items;
        AchievementsCountText = string.Format(AppStrings.AchievementsCountFormat, items.Count(i => i.IsEarned), items.Count);
    }

    [RelayCommand]
    private async Task PickThemeAsync(ThemeOption option)
    {
        await GardenService.PickThemeAsync(option.Theme);
        Load(); // Satın alma başarısız ya da iptal olduysa da bakiye güncel kalsın
    }
}
