namespace ToDoListApp;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        // Sekmelerin içinden açılan alt sayfalar (sekme sayfaları XAML'de tanımlı)
        Routing.RegisterRoute(nameof(Views.TaskListPage), typeof(Views.TaskListPage));
        Routing.RegisterRoute(nameof(Views.TaskEditorPage), typeof(Views.TaskEditorPage));
        Routing.RegisterRoute(nameof(Views.NoteEditorPage), typeof(Views.NoteEditorPage));
        Routing.RegisterRoute(nameof(Views.StatsPage), typeof(Views.StatsPage));
        Routing.RegisterRoute(nameof(Views.ForestPage), typeof(Views.ForestPage));
    }
}
