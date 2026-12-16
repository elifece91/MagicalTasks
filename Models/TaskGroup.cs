using System.Collections.ObjectModel;

namespace ToDoListApp.Models;

// Bugün ekranındaki bölümler (Gecikenler, Günlük rutin...)
public class TaskGroup : ObservableCollection<TodoItem>
{
    public TaskGroup(string title, string icon, IEnumerable<TodoItem> items, bool isWarning = false) : base(items)
    {
        Title = title;
        Icon = icon;
        IsWarning = isWarning;
    }

    public string Title { get; }
    public string Icon { get; }
    public bool IsWarning { get; }
}
