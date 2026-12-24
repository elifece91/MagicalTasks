using ToDoListApp.Models;

namespace ToDoListApp.Services;

// Görevlerle ilgili tüm işlemler tek yerde: Bugün ekranı ve görev listeleri aynı kuralları kullanır.
public class TaskService
{
    private const int CurrentDataVersion = 3; // 3: hatırlatıcılar geç teslim toleransıyla yeniden kurulur
    private static readonly TimeSpan UndoWindow = TimeSpan.FromSeconds(8);

    private readonly DatabaseService _db;

    // Görev tamamlanınca sayfalar parıltı animasyonunu oynatsın diye haber verir
    public event EventHandler<TodoItem>? TaskCompleted;

    // "Geri al" için son silinen görev
    private TodoItem? _deletedTask;
    private DateTime _deletedAt;

    public TaskService(DatabaseService db)
    {
        _db = db;
    }

    // Tüm görevleri getirir. Yeni dönemi başlamış tekrarlayan görevleri burada yeniden açar.
    public async Task<List<TodoItem>> GetAllAsync()
    {
        var tasks = await _db.GetTasksAsync();
        var now = DateTime.Now;
        var changed = new List<TodoItem>();

        foreach (var task in tasks)
        {
            if (task.IsCompleted && task.CompletedAt == null)
            {
                // Eski sürümden gelen tamamlanmış görev: bu dönemde tamamlanmış say
                task.CompletedAt = now;
                changed.Add(task);
            }
            else if (TaskSchedule.NeedsReset(task, now))
            {
                task.IsCompleted = false;
                task.CompletedAt = null;
                foreach (var sub in task.Subtasks)
                    sub.IsDone = false; // Yeni dönemde alt adımlar da baştan
                changed.Add(task);
            }
        }

        if (changed.Count > 0)
            await _db.SaveTasksAsync(changed);

        // Sürüm yükseltmesinden sonra hatırlatıcıları yeni düzene göre bir kez baştan kur
        if (SettingsService.DataVersion < CurrentDataVersion)
        {
            SettingsService.DataVersion = CurrentDataVersion;
            await ReminderService.RescheduleAllAsync(tasks, await _db.GetNotesAsync());
        }

        return tasks;
    }

    public async Task<TodoItem?> GetAsync(int id) =>
        (await GetAllAsync()).FirstOrDefault(t => t.Id == id);

    public async Task<int> NextSequenceAsync(TaskPeriod period)
    {
        var tasks = await _db.GetTasksAsync();
        var inPeriod = tasks.Where(t => t.Period == period).ToList();
        return inPeriod.Count == 0 ? 1 : inPeriod.Max(t => t.Sequence) + 1;
    }

    public async Task<TodoItem> AddAsync(string title, TaskPeriod period, DateTime? dueDate = null, string? folder = null)
    {
        var task = new TodoItem
        {
            Title = title.Trim(),
            Description = string.Empty,
            Period = period,
            DueDate = period == TaskPeriod.None ? dueDate : null,
            Sequence = await NextSequenceAsync(period),
            CreatedAt = DateTime.Now
        };

        if (!string.IsNullOrWhiteSpace(folder))
            task.Categories.Add(folder);

        await _db.SaveTaskAsync(task);
        AudioService.PlayWaterDrop();
        await RefreshDailyNotificationsAsync();
        return task;
    }

    // Düzenleme sonrası kaydet: hatırlatıcı ve günlük özet de güncellenir
    public async Task SaveAsync(TodoItem task)
    {
        await _db.SaveTaskAsync(task);
        await ReminderService.ScheduleTaskReminderAsync(task);
        await RefreshDailyNotificationsAsync();
    }

    // Tik at / kaldır
    public async Task ToggleCompleteAsync(TodoItem task)
    {
        var completedBefore = task.CompletedAt;
        task.IsCompleted = !task.IsCompleted;
        task.CompletedAt = task.IsCompleted ? DateTime.Now : null;
        await _db.SaveTaskAsync(task);

        if (task.IsCompleted)
        {
            VitalityService.Update();
            bool wasDormant = VitalityService.Mood == TreeMood.Dormant;
            GamificationService.RegisterCompletion();
            StatsService.RecordCompletion(DateTime.Today);
            GardenService.OnTaskCompleted(wasDormant);
            VitalityService.OnTaskCompleted();
            FairyService.OnTaskCompleted();
            RankService.OnTaskCompleted();
            GardenService.CheckAchievements();
            AudioService.PlayComplete();
            Vibrate();
            TaskCompleted?.Invoke(this, task);
        }
        else
        {
            GamificationService.RegisterUncompletion();
            GardenService.OnTaskUncompleted();
            RankService.OnTaskUncompleted();
            StatsService.RecordUncompletion((completedBefore ?? DateTime.Now).Date);
            VitalityService.OnTaskUncompleted();
            AudioService.PlayWaterDrop();
        }

        // Tekrarlayan görevde bugünün hatırlatıcısı atlanır, yarından devam eder
        await ReminderService.ScheduleTaskReminderAsync(task);
        await RefreshDailyNotificationsAsync();

        // Beklemeden devam et ki kullanıcı hemen başka görevleri de tikleyebilsin
        if (task.IsCompleted)
            _ = AskForReviewLaterAsync();
    }

    private static async Task AskForReviewLaterAsync()
    {
        try
        {
            await Task.Delay(1200); // Önce parıltı animasyonu bitsin
            await MainThread.InvokeOnMainThreadAsync(ReviewService.MaybeAskAsync);
        }
        catch
        {
        }
    }

    // --- Silme ve geri alma ---

    public async Task DeleteAsync(TodoItem task)
    {
        ReminderService.CancelTaskReminder(task);
        await _db.DeleteTaskAsync(task);
        AudioService.PlayWaterDrop();

        _deletedTask = task;
        _deletedAt = DateTime.Now;

        await RenumberAsync(task.Period);
        await RefreshDailyNotificationsAsync();
    }

    // Az önce silinen görev (geri alma süresi geçmediyse)
    public TodoItem? RecentlyDeleted =>
        _deletedTask != null && DateTime.Now - _deletedAt < UndoWindow ? _deletedTask : null;

    public void ForgetDeleted() => _deletedTask = null;

    public async Task<bool> UndoDeleteAsync()
    {
        var task = _deletedTask;
        _deletedTask = null;
        if (task == null)
            return false;

        await _db.RestoreTaskAsync(task);
        await RenumberAsync(task.Period, restored: task);
        await ReminderService.ScheduleTaskReminderAsync(task);
        await RefreshDailyNotificationsAsync();
        AudioService.PlayWaterDrop();
        return true;
    }

    // Sıra numaralarını 1'den başlayarak düzenler (1, 2, 4 gibi boşluk kalmasın).
    // Geri alınan görev eski yerine yerleşir.
    public async Task RenumberAsync(TaskPeriod period, TodoItem? restored = null)
    {
        var list = (await _db.GetTasksAsync())
            .Where(t => t.Period == period && (restored == null || t.Id != restored.Id))
            .OrderBy(t => t.Sequence)
            .ToList();

        if (restored != null)
            list.Insert(Math.Clamp(restored.Sequence - 1, 0, list.Count), restored);

        var changed = new List<TodoItem>();
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].Sequence != i + 1)
            {
                list[i].Sequence = i + 1;
                changed.Add(list[i]);
            }
        }

        if (changed.Count > 0)
            await _db.SaveTasksAsync(changed);
    }

    public Task SaveOrderAsync(IEnumerable<TodoItem> tasks) => _db.SaveTasksAsync(tasks);

    public async Task RefreshDailyNotificationsAsync()
    {
        var tasks = await _db.GetTasksAsync();
        await ReminderService.RefreshDailyReminderAsync(tasks);
        WidgetService.Publish(new TodayPlan(tasks, DateTime.Today));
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
}
