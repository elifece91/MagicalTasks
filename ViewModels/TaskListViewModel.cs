using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

[QueryProperty("PeriodString", "Period")]
public partial class TaskListViewModel : ObservableObject
{
    // 1. Veritabanı Servisini içeri alıyoruz
    private readonly DatabaseService _databaseService;

    // Sisteme girilen TÜM görevleri burada saklıyoruz
    private List<TodoItem> _allTasks = new();

    // Sadece ekranda (o anki periyot ve kategoride) gösterilecek görevler
    [ObservableProperty]
    private ObservableCollection<TodoItem> _tasks = new();

    // Üst tarafta listelenecek özel kategoriler (Folder)
    [ObservableProperty]
    private ObservableCollection<string> _categories = new();

    // Şipşak ekleme kutusundaki yazı
    [ObservableProperty]
    private string? _newTaskTitle;

    // Şu an seçili olan kategori (Varsayılan olarak "All")
    private string _selectedCategory = "All";
    public string SelectedCategory
    {
        get => _selectedCategory;
        set 
        {
            if (SetProperty(ref _selectedCategory, value))
            {
                RefreshList();
            }
        }
    }

    // Sayfaya dışarıdan (PeriodsPage'den) gelen dönem bilgisi (Daily, Weekly vs.)
    private string _periodString = "Daily";
    public string PeriodString
    {
        get => _periodString;
        set 
        {
            if (SetProperty(ref _periodString, value))
            {
                SelectedCategory = "All"; 
                RefreshList();
            }
        }
    }

    // 2. Aşçımız (ViewModel) mutfağa girdiğinde veritabanı motorunu (DatabaseService) çalıştırır
    public TaskListViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
        Categories.Add("All");
        
        // Uygulama açılır açılmaz veritabanından görevleri yükle (CS4014 uyarısını '_ =' ile çözdük)
        _ = LoadTasksAsync();
    }

    // 3. Veritabanındaki tüm görevleri okuyup hafızaya alma işlemi
    [RelayCommand]
    private async Task LoadTasksAsync()
    {
        _allTasks = await _databaseService.GetTasksAsync();
        
        // Görevler yüklendikten sonra listedeki kategorileri (Folder) de oluştur
        foreach (var task in _allTasks)
        {
            foreach (var category in task.Categories)
            {
                if (!Categories.Contains(category))
                {
                    Categories.Add(category);
                }
            }
        }

        RefreshList();
        UpdateCounts();
    }

    // Dönemler (Periods) sayfası için dinamik görev sayıları
    public string DailyTaskCountText => GetCountText(TaskPeriod.Daily);
    public string WeeklyTaskCountText => GetCountText(TaskPeriod.Weekly);
    public string MonthlyTaskCountText => GetCountText(TaskPeriod.Monthly);
    public string YearlyTaskCountText => GetCountText(TaskPeriod.Yearly);

    private string GetCountText(TaskPeriod period)
    {
        int count = _allTasks.Count(t => t.Period == period);
        return count == 0 ? "No tasks" : $"{count} Tasks";
    }

    private void UpdateCounts()
    {
        OnPropertyChanged(nameof(DailyTaskCountText));
        OnPropertyChanged(nameof(WeeklyTaskCountText));
        OnPropertyChanged(nameof(MonthlyTaskCountText));
        OnPropertyChanged(nameof(YearlyTaskCountText));
    }

    [RelayCommand]
    private void SelectCategory(string category)
    {
        SelectedCategory = category;
    }

    private void RefreshList()
    {
        if (!Enum.TryParse<TaskPeriod>(PeriodString, out var currentPeriod))
            currentPeriod = TaskPeriod.Daily;

        var filtered = _allTasks.Where(t => t.Period == currentPeriod).OrderBy(t => t.Sequence).ToList();

        if (SelectedCategory != "All")
        {
            filtered = filtered.Where(t => t.Categories.Contains(SelectedCategory)).ToList();
        }

        Tasks.Clear();
        foreach (var task in filtered)
        {
            Tasks.Add(task);
        }
    }

    // 4. Görev eklerken artık bunu KALICI olarak veritabanına kaydediyoruz
    [RelayCommand]
    private async Task AddTaskAsync()
    {
        if (string.IsNullOrWhiteSpace(NewTaskTitle))
            return;

        Services.AudioService.PlayWaterDrop();

        Enum.TryParse<TaskPeriod>(PeriodString, out var currentPeriod);

        var task = new TodoItem
        {
            Title = NewTaskTitle,
            Description = "",
            Categories = new List<string> { "All" }, 
            Period = currentPeriod,
            Sequence = _allTasks.Count(t => t.Period == currentPeriod) + 1,
            IsCompleted = false
        };

        if (SelectedCategory != "All" && !task.Categories.Contains(SelectedCategory))
        {
            task.Categories.Add(SelectedCategory);
        }

        // SİHİRLİ DOKUNUŞ: Görevi veritabanına yaz
        await _databaseService.SaveTaskAsync(task);
        
        // Hafızadaki listemizi güncelle
        await LoadTasksAsync();
        
        NewTaskTitle = string.Empty;
    }

    [RelayCommand]
    private async Task AddCategoryAsync()
    {
        if (Shell.Current == null) return;
        
        string result = await Shell.Current.DisplayPromptAsync("New Folder", "Type a category name (e.g. Movies, Groceries):", "Add", "Cancel");
        
        if (!string.IsNullOrWhiteSpace(result) && !Categories.Contains(result))
        {
            Categories.Add(result);
            SelectedCategory = result; // Yeni klasöre geç
        }
    }

    [RelayCommand]
    private async Task AddExistingTaskAsync()
    {
        if (Shell.Current == null || SelectedCategory == "All") return;

        Enum.TryParse<TaskPeriod>(PeriodString, out var currentPeriod);
        
        var availableTasks = _allTasks
            .Where(t => t.Period == currentPeriod && !t.Categories.Contains(SelectedCategory))
            .ToList();

        if (availableTasks.Count == 0)
        {
            await Shell.Current.DisplayAlertAsync("Info", "Eklenebilecek başka görev yok.", "OK");
            return;
        }

        var taskNames = availableTasks.Select(t => t.Title).ToArray();
        
        var selectedTitle = await Shell.Current.DisplayActionSheetAsync("Select a task to add to " + SelectedCategory, "Cancel", null, taskNames);
        
        if (selectedTitle != "Cancel" && !string.IsNullOrEmpty(selectedTitle))
        {
            var selectedTask = availableTasks.FirstOrDefault(t => t.Title == selectedTitle);
            if (selectedTask != null)
            {
                selectedTask.Categories.Add(SelectedCategory);
                
                // 5. Seçilen görevin yeni kategorisini veritabanında "Güncelle"
                await _databaseService.SaveTaskAsync(selectedTask);
                
                await LoadTasksAsync();
            }
        }
    }

    // --- AŞAMA 10: 3 NOKTA MENÜSÜ VE CUSTOM POPUPLAR ---
    
    [ObservableProperty]
    private bool _isOptionsMenuVisible;
    
    [ObservableProperty]
    private string _optionsStarText = "Add Star ⭐";
    
    [ObservableProperty]
    private bool _isPromptVisible;
    
    [ObservableProperty]
    private string? _tempDescription;
    
    private TodoItem? _selectedTaskForOptions;

    [RelayCommand]
    private void ShowOptions(TodoItem task)
    {
        _selectedTaskForOptions = task;
        OptionsStarText = task.IsStarred ? "Unstar" : "Add Star ⭐";
        IsOptionsMenuVisible = true;
    }

    [RelayCommand]
    private void CloseOptions()
    {
        IsOptionsMenuVisible = false;
        _selectedTaskForOptions = null;
    }

    [RelayCommand]
    private async Task DeleteTaskAsync()
    {
        if (_selectedTaskForOptions != null)
        {
            Services.AudioService.PlayWaterDrop();
            await _databaseService.DeleteTaskAsync(_selectedTaskForOptions);
            await LoadTasksAsync();
            CloseOptions();
        }
    }

    [RelayCommand]
    private async Task ToggleStarAsync()
    {
        if (_selectedTaskForOptions != null)
        {
            Services.AudioService.PlayWaterDrop();
            _selectedTaskForOptions.IsStarred = !_selectedTaskForOptions.IsStarred;
            await _databaseService.SaveTaskAsync(_selectedTaskForOptions);
            await LoadTasksAsync();
            CloseOptions();
        }
    }

    [RelayCommand]
    private void AddDescription()
    {
        if (_selectedTaskForOptions != null)
        {
            TempDescription = _selectedTaskForOptions.Description;
            IsOptionsMenuVisible = false; // Menüyü kapat
            IsPromptVisible = true;       // Promptu aç
        }
    }

    [RelayCommand]
    private void CancelPrompt()
    {
        IsPromptVisible = false;
    }

    [RelayCommand]
    private async Task SavePromptAsync()
    {
        if (_selectedTaskForOptions != null)
        {
            _selectedTaskForOptions.Description = TempDescription;
            await _databaseService.SaveTaskAsync(_selectedTaskForOptions);
            await LoadTasksAsync();
            IsPromptVisible = false;
        }
    }

    // --- AŞAMA 10: SÜRÜKLE BIRAK (DRAG & DROP) ---
    private TodoItem? _draggedTask;

    [RelayCommand]
    private void DragStarting(TodoItem task)
    {
        _draggedTask = task;
    }

    [RelayCommand]
    private async Task DropAsync(TodoItem targetTask)
    {
        if (_draggedTask == null || _draggedTask == targetTask)
            return;

        int oldIndex = Tasks.IndexOf(_draggedTask);
        int newIndex = Tasks.IndexOf(targetTask);

        if (oldIndex < 0 || newIndex < 0)
            return;

        // Görsel olarak listeyi güncelle
        Tasks.Move(oldIndex, newIndex);

        // Sequence (Sıralama) değerlerini yeniden hesapla
        for (int i = 0; i < Tasks.Count; i++)
        {
            Tasks[i].Sequence = i + 1;
            await _databaseService.SaveTaskAsync(Tasks[i]); // Veritabanına kaydet
        }

        // UI'daki rakamların da güncellenmesi için listeyi yeniden yükle
        await LoadTasksAsync();

        _draggedTask = null;
    }
}
