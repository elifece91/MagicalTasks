using ToDoListApp.Resources;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Ana ekran: bugün yapılacak her şey tek yerde
public partial class TodayViewModel : ObservableObject
{
    private readonly TaskService _taskService;
    private List<TodoItem> _todayItems = new();

    [ObservableProperty]
    private ObservableCollection<TaskGroup> _groups = new();

    [ObservableProperty]
    private string _greeting = string.Empty;

    [ObservableProperty]
    private string _dateText = string.Empty;

    [ObservableProperty]
    private string _progressText = string.Empty;

    [ObservableProperty]
    private double _progress;

    [ObservableProperty]
    private bool _isAllDone;

    [ObservableProperty]
    private bool _hasTodayItems;

    [ObservableProperty]
    private string _streakText = string.Empty;

    [ObservableProperty]
    private bool _hasStreak;

    [ObservableProperty]
    private string _manaText = string.Empty;

    [ObservableProperty]
    private string _ambientIcon = Icons.MusicOff;

    [ObservableProperty]
    private string? _newTaskTitle;

    public TodayViewModel(TaskService taskService)
    {
        _taskService = taskService;
    }

    public async Task LoadAsync()
    {
        var all = await _taskService.GetAllAsync();
        var plan = new TodayPlan(all, DateTime.Today);
        var (overdue, dueToday, routine, thisWeek) = (plan.Overdue, plan.DueToday, plan.Routine, plan.ThisWeek);

        var groups = new ObservableCollection<TaskGroup>();
        if (overdue.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionOverdue, Icons.Warning, overdue, isWarning: true));
        if (dueToday.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionToday, Icons.Scroll, dueToday));
        if (routine.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionRoutine, Icons.Sun, routine));
        if (thisWeek.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionWeek, Icons.Calendar, thisWeek));
        Groups = groups;

        _todayItems = plan.TodayItems;
        WidgetService.Publish(plan);

        Greeting = AppStrings.Greeting();
        DateText = AppStrings.TodayDateText;
        AmbientIcon = SettingsService.AmbientEnabled ? Icons.MusicOn : Icons.MusicOff;
        UpdateStats();
    }

    private void UpdateStats()
    {
        int total = _todayItems.Count;
        int done = _todayItems.Count(t => t.IsCompleted);

        HasTodayItems = total > 0;
        Progress = total == 0 ? 0 : (double)done / total;
        ProgressText = total == 0 ? AppStrings.TodayFresh : string.Format(AppStrings.TodayProgressFormat, done, total);
        IsAllDone = total > 0 && done == total;
        if (IsAllDone)
            GardenService.RegisterPerfectDay();

        int streak = GamificationService.CurrentStreak;
        HasStreak = streak > 0;
        StreakText = string.Format(AppStrings.StreakFormat, streak);
        ManaText = string.Format(AppStrings.ManaFormat, GamificationService.Mana);
        VitalityService.Update();
        GardenText = VitalityService.NeedsCare
            ? $"{GardenService.StageNameFor(GardenService.CurrentStage)} · {VitalityService.MoodName}"
            : GardenService.StageNameFor(GardenService.CurrentStage);
        UpdateRewards();
        UpdateRank();
        UpdateFairy(done, total, streak);
    }

    // --- Peri rütbesi ---
    [ObservableProperty] private string _rankName = string.Empty;
    [ObservableProperty] private string _rankProgressText = string.Empty;
    [ObservableProperty] private double _rankProgress;

    private void UpdateRank()
    {
        var r = RankService.Current;
        RankName = r.Name;
        RankProgressText = RankService.ProgressText;
        RankProgress = RankService.Progress;
    }

    [RelayCommand]
    private async Task ShowRankInfoAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page == null) return;
        int light = RankService.Light;
        var list = string.Join("\n", RankService.Ranks.Select(r =>
            (r.Index == RankService.Current.Index ? "▸ " : light >= r.MinLight ? "✓ " : "· ") + $"{r.Name} ({r.MinLight})"));
        await page.DisplayAlertAsync(AppStrings.RankInfoTitle, string.Format(AppStrings.RankInfoText, list), AppStrings.Ok);
    }

    // --- Peri ---
    [ObservableProperty] private string _fairyKey = "lumi";
    [ObservableProperty] private string _fairyLine = string.Empty;
    [ObservableProperty] private string _fairyName = string.Empty;
    private IReadOnlyList<string> _fairyLines = [];
    private int _fairyIndex = -1;

    private void UpdateFairy(int done, int total, int streak)
    {
        FairyKey = FairyService.ActiveKey;
        FairyName = FairyService.Active.Name;
        var lines = FairyService.Lines(done, total, streak);
        bool changed = !lines.SequenceEqual(_fairyLines);
        _fairyLines = lines;
        if (changed || _fairyIndex < 0)
        {
            // İlk söz duruma en uygun olanıdır; sonrakiler dokundukça gelir
            _fairyIndex = 0;
            FairyLine = lines[0];
        }
    }

    [RelayCommand]
    private void NextFairyLine()
    {
        if (_fairyLines.Count == 0) return;
        _fairyIndex = (_fairyIndex + 1) % _fairyLines.Count;
        FairyLine = _fairyLines[_fairyIndex];
    }

    // --- Günlük sandık ve ilk büyü bonusu ---
    [ObservableProperty] private bool _chestVisible;
    [ObservableProperty] private string _chestText = string.Empty;
    [ObservableProperty] private string _chestButtonText = string.Empty;
    [ObservableProperty] private bool _chestNeedsAd;
    [ObservableProperty] private bool _chestButtonVisible;
    [ObservableProperty] private bool _bonusVisible;
    [ObservableProperty] private string _bonusText = string.Empty;

    // Sayfa sandık açılınca ışıltı oynatsın diye
    public event Action<int>? ChestOpened;

    private void UpdateRewards()
    {
        ChestVisible = true;
        if (RewardService.ChestReady)
        {
            ChestText = AppStrings.ChestReady;
            ChestButtonText = AppStrings.ChestOpen;
            ChestNeedsAd = false;
            ChestButtonVisible = true;
        }
        else
        {
            int last = RewardService.LastChestReward;
            ChestText = string.Format(RewardService.IsJackpot(last) ? AppStrings.ChestJackpotFormat : AppStrings.ChestGotFormat, last);
            bool extra = RewardService.ExtraChestReady && AdService.CanShowRewarded;
            ChestButtonText = AppStrings.ChestExtra;
            ChestNeedsAd = true;
            ChestButtonVisible = extra;
            if (!extra && !RewardService.ExtraChestReady)
                ChestText += "  ·  " + AppStrings.ChestComeBack;
        }

        BonusVisible = RewardService.DoubleOfferOpen && AdService.CanShowRewarded;
        BonusText = string.Format(AppStrings.BonusFormat, RewardService.FirstTaskBonus);
    }

    [RelayCommand]
    private async Task OpenChestAsync()
    {
        int amount = RewardService.ChestReady
            ? RewardService.OpenChest()
            : await RewardService.OpenExtraChestAsync();
        if (amount <= 0) { UpdateRewards(); return; }

        AudioService.PlayComplete();
        ChestOpened?.Invoke(amount);
        UpdateStats();
    }

    [RelayCommand]
    private async Task DoubleBonusAsync()
    {
        if (await RewardService.DoubleFirstBonusAsync())
        {
            AudioService.PlayComplete();
            ChestOpened?.Invoke(RewardService.FirstTaskBonus);
        }
        UpdateStats();
    }

    [RelayCommand]
    private void CloseBonus()
    {
        RewardService.CloseDoubleOffer();
        UpdateRewards();
    }

    [ObservableProperty]
    private string _gardenText = string.Empty;

    [RelayCommand]
    private Task OpenGardenAsync() => Shell.Current?.GoToAsync("//GardenPage") ?? Task.CompletedTask;

    [RelayCommand]
    private async Task ToggleCompleteAsync(TodoItem task)
    {
        if (task == null) return;
        await _taskService.ToggleCompleteAsync(task);
        UpdateStats();
    }

    [RelayCommand]
    private async Task OpenTaskAsync(TodoItem task)
    {
        if (task == null || Shell.Current == null) return;
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(Views.TaskEditorPage)}?TaskId={task.Id}");
    }

    // Bugün ekranından eklenen görev: tek seferlik, son tarihi bugün
    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
            return;

        await _taskService.AddAsync(NewTaskTitle, TaskPeriod.None, DateTime.Today);
        NewTaskTitle = string.Empty;
        await LoadAsync();
    }

    [RelayCommand]
    private async Task ToggleAmbientAsync()
    {
        SettingsService.AmbientEnabled = !SettingsService.AmbientEnabled;
        AmbientIcon = SettingsService.AmbientEnabled ? Icons.MusicOn : Icons.MusicOff;

        if (SettingsService.AmbientEnabled)
            await AudioService.StartAmbientAsync();
        else
            AudioService.StopAmbient();
    }

    public Task UndoDeleteAsync() => _taskService.UndoDeleteAsync();

    // Sola kaydırarak silme: sayfa "Geri al" çubuğunu göstersin diye haber verir
    public event EventHandler? TaskDeleted;

    [RelayCommand]
    private async Task DeleteTaskAsync(TodoItem task)
    {
        if (task == null) return;
        await _taskService.DeleteAsync(task);
        await LoadAsync();
        TaskDeleted?.Invoke(this, EventArgs.Empty);
    }
}
