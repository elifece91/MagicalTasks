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
    private readonly TaskService _taskService;

    // Sisteme girilen TÜM görevler
    private List<TodoItem> _allTasks = new();

    // Ekranda (o anki dönem ve klasörde) gösterilen görevler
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

    // Tamamlananları gizle / göster
    [ObservableProperty]
    private string _completedToggleText = string.Empty;

    [ObservableProperty]
    private bool _hasCompleted;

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

    // Dönemler sayfasından gelen dönem bilgisi (None, Daily, Weekly...)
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

    public TaskListViewModel(TaskService taskService)
    {
        _taskService = taskService;
    }

    [RelayCommand]
    private async Task LoadTasksAsync()
    {
        _allTasks = await _taskService.GetAllAsync();
        RebuildCategories();
        RefreshList();
        UpdateCounts();
        RunSearch();
    }

    // --- ARAMA (Görevler sayfası) ---

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private bool _isSearching;

    [ObservableProperty]
    private bool _noSearchResults;

    public ObservableCollection<TodoItem> SearchResults { get; } = new();

    public bool ShowPeriods => !IsSearching;

    partial void OnIsSearchingChanged(bool value) => OnPropertyChanged(nameof(ShowPeriods));

    partial void OnSearchTextChanged(string value) => RunSearch();

    private void RunSearch()
    {
        var query = SearchText?.Trim() ?? string.Empty;
        IsSearching = query.Length > 0;
        SearchResults.Clear();
        if (!IsSearching)
        {
            NoSearchResults = false;
            return;
        }

        bool Has(string? text) => !string.IsNullOrEmpty(text) &&
            text.Contains(query, StringComparison.CurrentCultureIgnoreCase);

        var matches = _allTasks
            .Where(t => Has(t.Title) || Has(t.Description) ||
                        t.Subtasks.Any(st => Has(st.Text)) || t.Categories.Any(Has))
            .OrderBy(t => t.IsCompleted)
            .ThenBy(t => t.Period)
            .ThenBy(t => t.Sequence)
            .Take(60);

        foreach (var task in matches)
            SearchResults.Add(task);
        NoSearchResults = SearchResults.Count == 0;
    }

    [RelayCommand]
    private void ClearSearch() => SearchText = string.Empty;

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

        int completed = filtered.Count(t => t.IsCompleted);
        HasCompleted = completed > 0;
        CompletedToggleText = SettingsService.HideCompleted
            ? string.Format(AppStrings.ShowCompletedFormat, completed)
            : AppStrings.HideCompleted;

        if (SettingsService.HideCompleted)
            filtered = filtered.Where(t => !t.IsCompleted).ToList();

        Tasks.Clear();
        foreach (var task in filtered)
            Tasks.Add(task);
    }

    // --- Dönemler (Periods) sayfası için görev sayıları ---
    public string OnceTaskCountText => GetCountText(TaskPeriod.None);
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
        OnPropertyChanged(nameof(OnceTaskCountText));
        OnPropertyChanged(nameof(DailyTaskCountText));
        OnPropertyChanged(nameof(WeeklyTaskCountText));
        OnPropertyChanged(nameof(MonthlyTaskCountText));
        OnPropertyChanged(nameof(YearlyTaskCountText));
    }

    [RelayCommand]
    private void SelectCategory(CategoryChip chip)
    {
        if (chip != null)
            SelectedCategory = chip.Name;
    }

    [RelayCommand]
    private void ToggleHideCompleted()
    {
        SettingsService.HideCompleted = !SettingsService.HideCompleted;
        AudioService.PlayWaterDrop();
        RefreshList();
    }

    // --- GÖREV EKLEME ---

    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
            return;

        var folder = SelectedCategory != CategoryChip.AllKey ? SelectedCategory : null;
        var task = await _taskService.AddAsync(NewTaskTitle, CurrentPeriod, folder: folder);

        _allTasks.Add(task);
        Tasks.Add(task);
        NewTaskTitle = string.Empty;
        UpdateCounts();
    }

    // --- TAMAMLAMA (TİK) ---

    [RelayCommand]
    private async Task ToggleCompleteAsync(TodoItem task)
    {
        if (task == null)
            return;

        await _taskService.ToggleCompleteAsync(task);
        UpdateCounts();

        // Tamamlananlar gizliyse, tik animasyonu görünsün diye biraz bekleyip listeden çıkar
        if (SettingsService.HideCompleted && task.IsCompleted)
        {
            await Task.Delay(600);
            RefreshList();
        }
        else
        {
            int completed = Tasks.Count(t => t.IsCompleted);
            HasCompleted = completed > 0;
        }
    }

    // --- DÜZENLEME ---

    [RelayCommand]
    private async Task OpenTaskAsync(TodoItem task)
    {
        if (task == null || Shell.Current == null) return;
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(Views.TaskEditorPage)}?TaskId={task.Id}");
    }

    // Sola kaydırarak silme: sayfa "Geri al" çubuğunu göstersin diye haber verir
    public event EventHandler? TaskDeleted;

    [RelayCommand]
    private async Task DeleteTaskAsync(TodoItem task)
    {
        if (task == null) return;
        await _taskService.DeleteAsync(task);
        await LoadTasksAsync();
        TaskDeleted?.Invoke(this, EventArgs.Empty);
    }

    public async Task UndoDeleteAsync()
    {
        await _taskService.UndoDeleteAsync();
        await LoadTasksAsync();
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
            await _taskService.SaveOrderAsync(changed);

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
        await _taskService.SaveOrderAsync(new[] { selectedTask });
        RefreshList();
    }

    // --- SIRALAMA (basılı tutup sürükle) ---
    // Liste ekranda zaten yeni sırada; biz sadece sıra numaralarını yeni sıraya göre dağıtıyoruz.
    // Klasör filtresi ya da gizlenen tamamlananlar varken diğer görevlerin sırası bozulmasın diye mevcut numaralar yeniden kullanılır.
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
            await _taskService.SaveOrderAsync(changed);
            AudioService.PlayWaterDrop();
        }
    }
}
