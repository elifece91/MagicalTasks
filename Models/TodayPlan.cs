namespace ToDoListApp.Models;

// "Bugün" ekranının ve ana ekran widget'ının ortak hesabı
public sealed class TodayPlan
{
    public List<TodoItem> Overdue { get; }
    public List<TodoItem> DueToday { get; }
    public List<TodoItem> Routine { get; }
    public List<TodoItem> ThisWeek { get; }

    // İlerleme sadece bugüne ait olanları sayar (haftalıklar hariç)
    public List<TodoItem> TodayItems { get; }

    public TodayPlan(IEnumerable<TodoItem> all, DateTime today)
    {
        var list = all.ToList();
        Overdue = list.Where(t => t.Period == TaskPeriod.None && !t.IsCompleted && t.DueDate < today)
            .OrderBy(t => t.DueDate).ThenBy(t => t.Sequence).ToList();
        DueToday = list.Where(t => t.Period == TaskPeriod.None && t.DueDate == today)
            .OrderBy(t => t.IsCompleted).ThenBy(t => t.Sequence).ToList();
        Routine = list.Where(t => t.IsScheduledOn(today))
            .OrderBy(t => t.Sequence).ToList();
        ThisWeek = list.Where(t => t.Period == TaskPeriod.Weekly && !t.IsCompleted)
            .OrderBy(t => t.Sequence).ToList();
        TodayItems = Overdue.Concat(DueToday).Concat(Routine).ToList();
    }
}
