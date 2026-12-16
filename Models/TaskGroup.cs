using System.Collections.ObjectModel;

namespace ToDoListApp.Models;

// Bugün ekranındaki bölümler (Gecikenler, Günlük rutin...)
public class TaskGroup : ObservableCollection<TodoItem>
{
    public TaskGroup(string title, IEnumerable<TodoItem> items) : base(items)
    {
        Title = title;
    }

    public string Title { get; }
}
