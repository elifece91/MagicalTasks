using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

[QueryProperty(nameof(PeriodString), "Period")]
public partial class TaskListViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    // Sisteme girilen TÜM görevler
    private List<TodoItem> _allTasks = new();

    // Görev tamamlanınca sayfa parıltı animasyonunu oynatsın diye haber verir
    public event EventHandler? TaskCompleted;

    // Ekranda (o anki periyot ve klasörde) gösterilen görevler
    [ObservableProperty]
    private ObservableCollection<TodoItem> _tasks = new();

    // Üstteki klasör çipleri
    [ObservableProperty]
    private ObservableCollection<CategoryChip> _categories = new();

    [ObservableProperty]
    private string? _newTaskTitle;

    [ObservableProperty]
    private string _pageTitle = AppStrings.DailyTasks;

    // "Tümü" dışında bir klasör seçiliyse "Tümünden ekle" ve "Klasörü sil" butonları görünür
    [ObservableProperty]
    private bool _isCustomFolderSelected;

    private string _selectedCategory = CategoryChip.AllKey;
    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                IsCustomFolderSelected = value != CategoryChip.AllKey;
                foreach (var chip in Categories)
                    chip.IsSelected = chip.Name == value;
                RefreshList();
            }
        }
    }

    // PeriodsPage'den gelen dönem bilgisi (Daily, Weekly vs.)
    private string _periodString = nameof(TaskPeriod.Daily);
    public string PeriodString
    {
        get => _periodString;
        set
        {
            if (SetProperty(ref _periodString, value))
            {
                PageTitle = AppStrings.PeriodTitle(CurrentPeriod);
                SelectedCategory = CategoryChip.AllKey;
                RefreshList();
            }
        }
    }

    private TaskPeriod CurrentPeriod =>
        Enum.TryParse<TaskPeriod>(PeriodString, out var p) ? p : TaskPeriod.Daily;

    public TaskListViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    private async Task LoadTasksAsync()
    {
        _allTasks = await _databaseService.GetTasksAsync();
        RebuildCategories();
        RefreshList();
        UpdateCounts();
    }

    // Klasörler = kullanıcının oluşturdukları + görevlerde geçenler
    private void RebuildCategories()
    {
        var names = new List<string>();
        foreach (var name in SettingsService.Folders.Concat(_allTasks.SelectMany(t => t.Categories)))
        {
            if (name != CategoryChip.AllKey && !string.IsNullOrWhiteSpace(name) && !names.Contains(name))
                names.Add(name);
        }

        if (!names.Contains(SelectedCategory))
            _selectedCategory = CategoryChip.AllKey;

        Categories.Clear();
        Categories.Add(new CategoryChip(CategoryChip.AllKey) { IsSelected = SelectedCategory == CategoryChip.AllKey });
        foreach (var name in names)
            Categories.Add(new CategoryChip(name) { IsSelected = SelectedCategory == name });

        IsCustomFolderSelected = SelectedCategory != CategoryChip.AllKey;
        OnPropertyChanged(nameof(SelectedCategory));
    }

    private List<TodoItem> TasksOfPeriod(TaskPeriod period) =>
        _allTasks.Where(t => t.Period == period).OrderBy(t => t.Sequence).ToList();

    private void RefreshList()
    {
        var filtered = TasksOfPeriod(CurrentPeriod);

        if (SelectedCategory != CategoryChip.AllKey)
            filtered = filtered.Where(t => t.Categories.Contains(SelectedCategory)).ToList();

        Tasks.Clear();
        foreach (var task in filtered)
            Tasks.Add(task);
    }

    // --- Dönemler (Periods) sayfası için görev sayıları ---
    public string DailyTaskCountText => GetCountText(TaskPeriod.Daily);
    public string WeeklyTaskCountText => GetCountText(TaskPeriod.Weekly);
    public string MonthlyTaskCountText => GetCountText(TaskPeriod.Monthly);
    public string YearlyTaskCountText => GetCountText(TaskPeriod.Yearly);

    private string GetCountText(TaskPeriod period)
    {
        var tasks = _allTasks.Where(t => t.Period == period).ToList();
        if (tasks.Count == 0)
            return AppStrings.NoTasksYet;
        return string.Format(AppStrings.CompletedCountFormat, tasks.Count(t => t.IsCompleted), tasks.Count);
    }

    private void UpdateCounts()
    {
        OnPropertyChanged(nameof(DailyTaskCountText));
        OnPropertyChanged(nameof(WeeklyTaskCountText));
        OnPropertyChanged(nameof(MonthlyTaskCountText));
        OnPropertyChanged(nameof(YearlyTaskCountText));
    }

    private Task RefreshDailyReminderAsync() =>
        ReminderService.RefreshDailyReminderAsync(
            _allTasks.Count(t => t.Period == TaskPeriod.Daily && !t.IsCompleted));

    [RelayCommand]
    private void SelectCategory(CategoryChip chip)
    {
        if (chip != null)
            SelectedCategory = chip.Name;
    }

    // --- GÖREV EKLEME ---

    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
            return;

        AudioService.PlayWaterDrop();

        var period = CurrentPeriod;
        var existing = TasksOfPeriod(period);

        var task = new TodoItem
        {
            Title = NewTaskTitle.Trim(),
            Description = string.Empty,
            Period = period,
            Sequence = existing.Count == 0 ? 1 : existing.Max(t => t.Sequence) + 1,
            IsCompleted = false
        };

        if (SelectedCategory != CategoryChip.AllKey)
            task.Categories.Add(SelectedCategory);

        await _databaseService.SaveTaskAsync(task);
        _allTasks.Add(task);
        Tasks.Add(task);
        NewTaskTitle = string.Empty;

        UpdateCounts();
        await RefreshDailyReminderAsync();
    }

    // --- TAMAMLAMA (TİK) ---

    [RelayCommand]
    private async Task ToggleCompleteAsync(TodoItem task)
    {
        if (task == null)
            return;

        task.IsCompleted = !task.IsCompleted;
        await _databaseService.SaveTaskAsync(task); // Artık kalıcı olarak kaydediliyor

        if (task.IsCompleted)
        {
            GamificationService.RegisterCompletion();
            AudioService.PlayComplete();
            Vibrate();
            ReminderService.CancelTaskReminder(task);
            TaskCompleted?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            GamificationService.RegisterUncompletion();
            AudioService.PlayWaterDrop();
            await ReminderService.ScheduleTaskReminderAsync(task);
        }

        UpdateCounts();
        await RefreshDailyReminderAsync();

        if (task.IsCompleted)
        {
            await Task.Delay(1200); // Önce parıltı animasyonu bitsin
            await ReviewService.MaybeAskAsync();
        }
    }

    private static void Vibrate()
    {
        try
        {
            HapticFeedback.Default.Perform(HapticFeedbackType.Click);
        }
        catch
        {
        }
    }

    // --- KLASÖRLER ---

    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        if (Shell.Current == null) return;

        string? result = await Shell.Current.DisplayPromptAsync(
            AppStrings.NewFolderTitle, AppStrings.NewFolderMessage, AppStrings.Add, AppStrings.Cancel);

        result = result?.Trim().Replace(",", " "); // Virgül veritabanında ayırıcı olarak kullanılıyor
        if (string.IsNullOrWhiteSpace(result) || result == CategoryChip.AllKey)
            return;

        if (!Categories.Any(c => c.Name == result))
        {
            var folders = SettingsService.Folders;
            folders.Add(result);
            SettingsService.Folders = folders;
            Categories.Add(new CategoryChip(result));
        }

        SelectedCategory = result;
    }

    [RelayCommand]
    private async Task DeleteCategoryAsync()
    {
        if (Shell.Current == null || SelectedCategory == CategoryChip.AllKey) return;

        var folder = SelectedCategory;
        bool confirm = await Shell.Current.DisplayAlertAsync(
            AppStrings.DeleteFolderTitle,
            string.Format(AppStrings.DeleteFolderMessageFormat, folder),
            AppStrings.Delete, AppStrings.Cancel);

        if (!confirm) return;

        // Görevler silinmez, sadece klasörden çıkarılır
        var changed = _allTasks.Where(t => t.Categories.Remove(folder)).ToList();
        if (changed.Count > 0)
            await _databaseService.SaveTasksAsync(changed);

        SettingsService.Folders = SettingsService.Folders.Where(f => f != folder).ToList();

        SelectedCategory = CategoryChip.AllKey;
        RebuildCategories();
        RefreshList();
    }

    [RelayCommand]
    private async Task AddExistingTaskAsync()
    {
        if (Shell.Current == null || SelectedCategory == CategoryChip.AllKey) return;

        var availableTasks = TasksOfPeriod(CurrentPeriod)
            .Where(t => !t.Categories.Contains(SelectedCategory))
            .ToList();

        if (availableTasks.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync(AppStrings.Info, AppStrings.NoMoreTasksToAdd, AppStrings.Ok);
            return;
        }

        // Aynı isimli görevler karışmasın diye başlarına sıra numarası ekliyoruz
        var options = availableTasks.Select(t => $"{t.Sequence}. {t.Title}").ToArray();

        var selected = await Shell.Current.DisplayActionSheetAsync(
            string.Format(AppStrings.SelectTaskToAddFormat, SelectedCategory), AppStrings.Cancel, null, options);

        int index = Array.IndexOf(options, selected);
        if (index < 0) return;

        var selectedTask = availableTasks[index];
        selectedTask.Categories.Add(SelectedCategory);
        await _databaseService.SaveTaskAsync(selectedTask);
        RefreshList();
    }

    // --- 3 NOKTA MENÜSÜ ---

    [ObservableProperty]
    private bool _isOptionsMenuVisible;

    [ObservableProperty]
    private string _optionsStarText = AppStrings.AddStar;

    private TodoItem? _selectedTaskForOptions;

    [RelayCommand]
    private void ShowOptions(TodoItem task)
    {
        _selectedTaskForOptions = task;
        OptionsStarText = task.IsStarred ? AppStrings.RemoveStar : AppStrings.AddStar;
        IsOptionsMenuVisible = true;
    }

    [RelayCommand]
    private void CloseOptions()
    {
        IsOptionsMenuVisible = false;
    }

    [RelayCommand]
    private async Task DeleteTaskAsync()
    {
        var task = _selectedTaskForOptions;
        if (task == null) return;

        AudioService.PlayWaterDrop();
        ReminderService.CancelTaskReminder(task);
        await _databaseService.DeleteTaskAsync(task);

        _allTasks.Remove(task);
        Tasks.Remove(task);
        await CompactSequencesAsync(task.Period); // 1, 2, 4 gibi boşluk kalmasın

        CloseOptions();
        UpdateCounts();
        await RefreshDailyReminderAsync();
    }

    // Silmeden sonra sıra numaralarını 1'den başlayarak yeniden düzenler
    private async Task CompactSequencesAsync(TaskPeriod period)
    {
        var changed = new List<TodoItem>();
        int i = 1;
        foreach (var t in TasksOfPeriod(period))
        {
            if (t.Sequence != i)
            {
                t.Sequence = i;
                changed.Add(t);
            }
            i++;
        }

        if (changed.Count > 0)
            await _databaseService.SaveTasksAsync(changed);
    }

    [RelayCommand]
    private async Task ToggleStarAsync()
    {
        var task = _selectedTaskForOptions;
        if (task == null) return;

        AudioService.PlayWaterDrop();
        task.IsStarred = !task.IsStarred;
        await _databaseService.SaveTaskAsync(task);
        CloseOptions();
    }

    // --- GÖREV DÜZENLEME (başlık + açıklama) ---

    [ObservableProperty]
    private bool _isEditVisible;

    [ObservableProperty]
    private string? _editTitle;

    [ObservableProperty]
    private string? _editDescription;

    [RelayCommand]
    private void EditTask()
    {
        var task = _selectedTaskForOptions;
        if (task == null) return;

        EditTitle = task.Title;
        EditDescription = task.Description;
        IsOptionsMenuVisible = false;
        IsEditVisible = true;
    }

    [RelayCommand]
    private void CancelEdit()
    {
        IsEditVisible = false;
    }

    [RelayCommand]
    private async Task SaveEditAsync()
    {
        var task = _selectedTaskForOptions;
        if (task == null || string.IsNullOrWhiteSpace(EditTitle))
            return;

        task.Title = EditTitle.Trim();
        task.Description = EditDescription?.Trim();
        await _databaseService.SaveTaskAsync(task);
        await ReminderService.ScheduleTaskReminderAsync(task); // Bildirimdeki başlık da güncellensin
        IsEditVisible = false;
    }

    // --- HATIRLATICI ---

    [ObservableProperty]
    private bool _isReminderVisible;

    [ObservableProperty]
    private DateTime _reminderDate = DateTime.Today;

    [ObservableProperty]
    private TimeSpan _reminderTime = new(9, 0, 0);

    [ObservableProperty]
    private bool _selectedTaskHasReminder;

    public DateTime Today => DateTime.Today;

    [RelayCommand]
    private void SetReminder()
    {
        var task = _selectedTaskForOptions;
        if (task == null) return;

        var suggested = task.ReminderAt ?? DateTime.Now.AddHours(1);
        if (suggested < DateTime.Now)
            suggested = DateTime.Now.AddHours(1);

        OnPropertyChanged(nameof(Today));
        ReminderDate = suggested.Date;
        ReminderTime = new TimeSpan(suggested.Hour, suggested.Minute, 0);
        SelectedTaskHasReminder = task.HasReminder;
        IsOptionsMenuVisible = false;
        IsReminderVisible = true;
    }

    [RelayCommand]
    private void CancelReminder()
    {
        IsReminderVisible = false;
    }

    [RelayCommand]
    private async Task SaveReminderAsync()
    {
        var task = _selectedTaskForOptions;
        if (task == null || Shell.Current == null) return;

        var when = ReminderDate.Date.Add(ReminderTime);
        if (when <= DateTime.Now)
        {
            await Shell.Current.DisplayAlertAsync(AppStrings.ReminderTitle, AppStrings.ReminderPast, AppStrings.Ok);
            return;
        }

        if (!await ReminderService.EnsurePermissionAsync())
        {
            await Shell.Current.DisplayAlertAsync(AppStrings.ReminderTitle, AppStrings.NotificationsDenied, AppStrings.Ok);
            return;
        }

        task.ReminderAt = when;
        await _databaseService.SaveTaskAsync(task);
        await ReminderService.ScheduleTaskReminderAsync(task);
        AudioService.PlayWaterDrop();
        IsReminderVisible = false;
    }

    [RelayCommand]
    private async Task RemoveReminderAsync()
    {
        var task = _selectedTaskForOptions;
        if (task == null) return;

        ReminderService.CancelTaskReminder(task);
        task.ReminderAt = null;
        await _databaseService.SaveTaskAsync(task);
        IsReminderVisible = false;
    }

    // --- SIRALAMA (basılı tutup sürükle) ---
    // Liste ekranda zaten yeni sırada; biz sadece sıra numaralarını yeni sıraya göre dağıtıyoruz.
    // Klasör filtresi açıkken diğer görevlerin sırası bozulmasın diye mevcut numaralar yeniden kullanılır.
    [RelayCommand]
    private async Task ReorderCompletedAsync()
    {
        var numbers = Tasks.Select(t => t.Sequence).OrderBy(n => n).ToList();
        var changed = new List<TodoItem>();

        for (int i = 0; i < Tasks.Count; i++)
        {
            if (Tasks[i].Sequence != numbers[i])
            {
                Tasks[i].Sequence = numbers[i];
                changed.Add(Tasks[i]);
            }
        }

        if (changed.Count > 0)
        {
            await _databaseService.SaveTasksAsync(changed);
            AudioService.PlayWaterDrop();
        }
    }
}
