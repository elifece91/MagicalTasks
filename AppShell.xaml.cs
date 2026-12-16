namespace ToDoListApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Sayfaların rotalarını (yollarını) sisteme kaydediyoruz
        Routing.RegisterRoute(nameof(Views.PeriodsPage), typeof(Views.PeriodsPage));
        Routing.RegisterRoute(nameof(Views.TaskListPage), typeof(Views.TaskListPage));
        Routing.RegisterRoute(nameof(Views.NotesPage), typeof(Views.NotesPage));
        Routing.RegisterRoute(nameof(Views.NoteEditorPage), typeof(Views.NoteEditorPage));
        Routing.RegisterRoute(nameof(Views.SettingsPage), typeof(Views.SettingsPage));
    }
}
