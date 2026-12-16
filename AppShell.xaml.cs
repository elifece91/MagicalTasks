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
    }
}
