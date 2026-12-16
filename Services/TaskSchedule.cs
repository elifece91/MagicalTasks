using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Tekrarlayan görevlerin "dönem" hesapları: bugün, bu hafta, bu ay, bu yıl ne zaman başladı?
public static class TaskSchedule
{
    public static DateTime PeriodStart(TaskPeriod period, DateTime now) => period switch
    {
        TaskPeriod.Daily => now.Date,
        TaskPeriod.Weekly => WeekStart(now),
        TaskPeriod.Monthly => new DateTime(now.Year, now.Month, 1),
        TaskPeriod.Yearly => new DateTime(now.Year, 1, 1),
        _ => DateTime.MinValue
    };

    // Haftanın ilk günü dile göre (Türkçe'de Pazartesi)
    public static DateTime WeekStart(DateTime now)
    {
        var first = AppStrings.Culture.DateTimeFormat.FirstDayOfWeek;
        int diff = ((int)now.DayOfWeek - (int)first + 7) % 7;
        return now.Date.AddDays(-diff);
    }

    // Tamamlanmış tekrarlayan görevin yeni dönemi başladıysa yeniden açılması gerekir
    public static bool NeedsReset(TodoItem task, DateTime now) =>
        task.Period != TaskPeriod.None &&
        task.IsCompleted &&
        (task.CompletedAt ?? DateTime.MinValue) < PeriodStart(task.Period, now);

    // Verilen gün için "yapılacak" sayılan görevler (bildirimdeki sayı ve Bugün ekranı için)
    public static bool IsDueOn(TodoItem task, DateTime day)
    {
        day = day.Date;
        return task.Period switch
        {
            TaskPeriod.Daily => task.IsScheduledOn(day),
            TaskPeriod.None => task.DueDate.HasValue && task.DueDate.Value <= day,
            _ => false
        };
    }

    // İleriki bir gün için bekleyen görev sayısı: o güne kadar günlük görevler sıfırlanmış olacağı için hepsi sayılır
    public static int PendingCountOn(IEnumerable<TodoItem> tasks, DateTime day)
    {
        bool isToday = day.Date == DateTime.Today;
        return tasks.Count(t =>
            IsDueOn(t, day) &&
            (t.Period == TaskPeriod.Daily ? (!isToday || !t.IsCompleted) : !t.IsCompleted));
    }
}
