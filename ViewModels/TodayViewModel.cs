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
        var today = DateTime.Today;

        var overdue = all
            .Where(t => t.Period == TaskPeriod.None && !t.IsCompleted && t.DueDate < today)
            .OrderBy(t => t.DueDate).ThenBy(t => t.Sequence).ToList();

        var dueToday = all
            .Where(t => t.Period == TaskPeriod.None && t.DueDate == today)
            .OrderBy(t => t.IsCompleted).ThenBy(t => t.Sequence).ToList();

        var routine = all
            .Where(t => t.IsScheduledOn(today))
            .OrderBy(t => t.Sequence).ToList();

        var thisWeek = all
            .Where(t => t.Period == TaskPeriod.Weekly && !t.IsCompleted)
            .OrderBy(t => t.Sequence).ToList();

        var groups = new ObservableCollection<TaskGroup>();
        if (overdue.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionOverdue, Icons.Warning, overdue, isWarning: true));
        if (dueToday.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionToday, Icons.Scroll, dueToday));
        if (routine.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionRoutine, Icons.Sun, routine));
        if (thisWeek.Count > 0) groups.Add(new TaskGroup(AppStrings.SectionWeek, Icons.Calendar, thisWeek));
        Groups = groups;

        // İlerleme çubuğu sadece bugüne ait olanları sayar (haftalıklar hariç)
        _todayItems = overdue.Concat(dueToday).Concat(routine).ToList();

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
        GardenText = GardenService.CurrentStage.Name;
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
