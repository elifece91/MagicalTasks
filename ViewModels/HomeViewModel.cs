using CommunityToolkit.Mvvm.ComponentModel;
using System.Threading.Tasks;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    [ObservableProperty]
    private string _pendingTasksText = "Loading tasks...";

    public HomeViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task LoadPendingTasksAsync()
    {
        var tasks = await _databaseService.GetTasksAsync();
        
        // Sadece 'Daily' olan ve tamamlanmamış (gelecekte eklenecek IsCompleted özelliği için, 
        // şimdilik tüm Daily görevleri sayıyoruz) görevleri filtrele.
        int count = tasks.Count(t => t.Period == Models.TaskPeriod.Daily);

        if (count == 0)
        {
            PendingTasksText = "You have no pending tasks today.";
        }
        else if (count == 1)
        {
            PendingTasksText = "You have 1 pending task today.";
        }
        else
        {
            PendingTasksText = $"You have {count} pending tasks today.";
        }
    }
}
