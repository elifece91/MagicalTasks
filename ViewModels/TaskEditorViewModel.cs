using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Görevin tüm ayrıntıları tek ekranda. Değişiklikler geri dönerken otomatik kaydedilir.
[QueryProperty(nameof(TaskId), "TaskId")]
public partial class TaskEditorViewModel : ObservableObject
{
    private static readonly TaskPeriod[] PeriodOrder =
        { TaskPeriod.None, TaskPeriod.Daily, TaskPeriod.Weekly, TaskPeriod.Monthly, TaskPeriod.Yearly };

    private readonly TaskService _taskService;
    private TodoItem? _task;
    private bool _isLoading;
    private bool _finished; // Kaydedildi ya da silindi: tekrar kaydetme

    private int _taskId;
    public int TaskId
    {
        get => _taskId;
        set
        {
            _taskId = value;
            _ = LoadAsync();
        }
    }

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _description = string.Empty;

    [ObservableProperty]
    private bool _isStarred;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOnce), nameof(IsDaily), nameof(IsReminderDateVisible), nameof(ReminderHint), nameof(ShowReminderHint))]
    private TaskPeriod _selectedPeriod;

    public bool IsOnce => SelectedPeriod == TaskPeriod.None;
    public bool IsDaily => SelectedPeriod == TaskPeriod.Daily;

    public ObservableCollection<SelectableChip> PeriodChips { get; } = new();
    public ObservableCollection<SelectableChip> DayChips { get; } = new();
    public ObservableCollection<SelectableChip> FolderChips { get; } = new();

    // --- Alt görevler ---
    public ObservableCollection<SubtaskItem> Subtasks { get; } = new();

    [ObservableProperty]
    private string _newSubtaskText = string.Empty;

    [ObservableProperty]
    private string _subtaskProgress = string.Empty;

    [ObservableProperty]
    private bool _hasFolders;

    // --- Son tarih ---
    [ObservableProperty]
    private bool _hasDueDate;

    [ObservableProperty]
    private DateTime _dueDate = DateTime.Today;

    // --- Hatırlatıcı ---
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowReminderHint))]
    private bool _hasReminder;

    [ObservableProperty]
    private DateTime _reminderDate = DateTime.Today;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ReminderHint))]
    private TimeSpan _reminderTime = new(9, 0, 0);

    public bool IsReminderDateVisible => SelectedPeriod is not TaskPeriod.Daily;

    public string ReminderHint => SelectedPeriod switch
    {
        TaskPeriod.Daily => DayChips.Any(d => d.IsSelected) ? AppStrings.ReminderDaysHint : AppStrings.ReminderDailyHint,
        TaskPeriod.Weekly => AppStrings.ReminderWeeklyHint,
        _ => string.Empty
    };

    public bool ShowReminderHint => HasReminder && !string.IsNullOrEmpty(ReminderHint);

    public DateTime Today => DateTime.Today;

    public TaskEditorViewModel(TaskService taskService)
    {
        _taskService = taskService;

        foreach (var p in PeriodOrder)
            PeriodChips.Add(new SelectableChip(AppStrings.PeriodChipLabel(p), (int)p));

        foreach (var d in AppStrings.WeekOrder())
            DayChips.Add(new SelectableChip(AppStrings.Culture.DateTimeFormat.GetAbbreviatedDayName(d), (int)d));
    }

    private async Task LoadAsync()
    {
        _isLoading = true;
        var all = await _taskService.GetAllAsync();
        _task = all.FirstOrDefault(t => t.Id == TaskId);
        if (_task == null)
        {
            _finished = true;
            _isLoading = false;
            await Shell.Current.GoToAsync("..");
            return;
        }

        Title = _task.Title ?? string.Empty;
        Description = _task.Description ?? string.Empty;
        IsStarred = _task.IsStarred;
        SelectPeriodInternal(_task.Period);

        foreach (var chip in DayChips)
            chip.IsSelected = _task.RepeatDays != 0 && _task.RepeatsOn((DayOfWeek)chip.Value);

        Subtasks.Clear();
        foreach (var sub in _task.Subtasks)
            Subtasks.Add(new SubtaskItem { Text = sub.Text, IsDone = sub.IsDone });
        UpdateSubtaskProgress();

        HasDueDate = _task.DueDate.HasValue;
        DueDate = _task.DueDate ?? DateTime.Today;

        HasReminder = _task.ReminderAt.HasValue;
        var reminder = _task.ReminderAt ?? DateTime.Now.AddHours(1);
        ReminderDate = reminder.Date < DateTime.Today && _task.Period is not (TaskPeriod.Daily or TaskPeriod.Weekly)
            ? DateTime.Today
            : reminder.Date;
        ReminderTime = new TimeSpan(reminder.Hour, reminder.Minute, 0);

        // Klasörler: kullanıcının oluşturdukları + görevlerde geçenler
        FolderChips.Clear();
        var names = SettingsService.Folders.Concat(all.SelectMany(t => t.Categories))
            .Where(n => !string.IsNullOrWhiteSpace(n) && n != CategoryChip.AllKey)
            .Distinct();
        foreach (var name in names)
            FolderChips.Add(new SelectableChip(name) { IsSelected = _task.Categories.Contains(name) });
        HasFolders = FolderChips.Count > 0;

        OnPropertyChanged(nameof(Today));
        OnPropertyChanged(nameof(ReminderHint));
        _isLoading = false;
    }

    private void SelectPeriodInternal(TaskPeriod period)
    {
        SelectedPeriod = period;
        foreach (var chip in PeriodChips)
            chip.IsSelected = chip.Value == (int)period;
    }

    [RelayCommand]
    private void SelectPeriod(SelectableChip chip)
    {
        if (chip == null) return;
        AudioService.PlayWaterDrop();
        SelectPeriodInternal((TaskPeriod)chip.Value);
    }

    [RelayCommand]
    private void ToggleDay(SelectableChip chip)
    {
        if (chip == null) return;
        chip.IsSelected = !chip.IsSelected;
        OnPropertyChanged(nameof(ReminderHint));
        OnPropertyChanged(nameof(ShowReminderHint));
    }

    [RelayCommand]
    private void ToggleFolder(SelectableChip chip)
    {
        if (chip == null) return;
        chip.IsSelected = !chip.IsSelected;
    }

    [RelayCommand]
    private void ToggleStar()
    {
        IsStarred = !IsStarred;
        AudioService.PlayWaterDrop();
    }

    private void UpdateSubtaskProgress() =>
        SubtaskProgress = Subtasks.Count == 0 ? string.Empty : $"{Subtasks.Count(x => x.IsDone)}/{Subtasks.Count}";

    [RelayCommand]
    private void AddSubtask()
    {
        var text = NewSubtaskText?.Trim();
        if (string.IsNullOrEmpty(text)) return;
        Subtasks.Add(new SubtaskItem { Text = text });
        NewSubtaskText = string.Empty;
        UpdateSubtaskProgress();
        AudioService.PlayWaterDrop();
    }

    [RelayCommand]
    private void ToggleSubtask(SubtaskItem item)
    {
        if (item == null) return;
        item.IsDone = !item.IsDone;
        UpdateSubtaskProgress();
        if (item.IsDone) AudioService.PlayComplete(); else AudioService.PlayWaterDrop();
    }

    [RelayCommand]
    private void RemoveSubtask(SubtaskItem item)
    {
        if (item == null) return;
        Subtasks.Remove(item);
        UpdateSubtaskProgress();
    }

    // Son tarih kısayolları
    [RelayCommand]
    private void SetDue(string when)
    {
        HasDueDate = when != "none";
        DueDate = when switch
        {
            "tomorrow" => DateTime.Today.AddDays(1),
            "week" => DateTime.Today.AddDays(7),
            _ => DateTime.Today
        };
    }

    partial void OnHasReminderChanged(bool value)
    {
        if (_isLoading || !value) return;
        _ = EnsureReminderPermissionAsync();
    }

    private async Task EnsureReminderPermissionAsync()
    {
        if (await ReminderService.EnsurePermissionAsync())
            return;

        HasReminder = false;
        await Shell.Current.DisplayAlertAsync(AppStrings.ReminderTitle, AppStrings.NotificationsDenied, AppStrings.Ok);
    }

    // "Bitti" ya da geri tuşu: kaydet ve geri dön
    [RelayCommand]
    private async Task DoneAsync()
    {
        if (_task != null && !_finished)
        {
            if (string.IsNullOrWhiteSpace(Title))
            {
                await Shell.Current.DisplayAlertAsync(AppStrings.EditTaskTitle, AppStrings.TaskNameRequired, AppStrings.Ok);
                return;
            }

            // Tek seferlik hatırlatıcı geçmişte kalmasın
            if (HasReminder && SelectedPeriod is not (TaskPeriod.Daily or TaskPeriod.Weekly) &&
                ReminderDate.Date.Add(ReminderTime) <= DateTime.Now)
            {
                await Shell.Current.DisplayAlertAsync(AppStrings.ReminderTitle, AppStrings.ReminderPast, AppStrings.Ok);
                return;
            }
        }

        await SaveAsync();
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }

    // Sayfa başka bir yolla kapanırsa (ör. iOS'ta kaydırarak geri) yine kaydet
    public async Task SaveAsync()
    {
        if (_task == null || _finished || _isLoading)
            return;
        _finished = true;

        var task = _task;
        var oldPeriod = task.Period;

        if (!string.IsNullOrWhiteSpace(Title))
            task.Title = Title.Trim();
        task.Description = Description?.Trim();
        task.IsStarred = IsStarred;

        // Dönem değiştiyse görev yeni listenin sonuna geçer
        if (SelectedPeriod != oldPeriod)
        {
            task.Period = SelectedPeriod;
            task.Sequence = await _taskService.NextSequenceAsync(SelectedPeriod);
        }

        task.DueDate = SelectedPeriod == TaskPeriod.None && HasDueDate ? DueDate.Date : null;

        int mask = 0;
        if (SelectedPeriod == TaskPeriod.Daily)
        {
            foreach (var chip in DayChips.Where(c => c.IsSelected))
                mask |= 1 << chip.Value;
            if (mask == 0b111_1111) mask = 0; // Hepsi seçiliyse "her gün"
        }
        task.RepeatDays = mask;

        task.ReminderAt = HasReminder
            ? (SelectedPeriod == TaskPeriod.Daily ? DateTime.Today : ReminderDate.Date).Add(ReminderTime)
            : null;

        task.Categories = FolderChips.Where(c => c.IsSelected).Select(c => c.Key).ToList();

        // Yazılıp eklenmemiş son alt görev de kaybolmasın
        if (!string.IsNullOrWhiteSpace(NewSubtaskText))
            Subtasks.Add(new SubtaskItem { Text = NewSubtaskText.Trim() });
        task.Subtasks = Subtasks.ToList();

        await _taskService.SaveAsync(task);

        if (SelectedPeriod != oldPeriod)
            await _taskService.RenumberAsync(oldPeriod);
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (_task == null || _finished)
            return;

        _finished = true;
        await _taskService.DeleteAsync(_task);
        await Shell.Current.GoToAsync("..");
    }
}
