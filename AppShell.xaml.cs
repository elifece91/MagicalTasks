namespace ToDoListApp;

public partial class AppShell : Shell
{
        public AppShell()
        {
            InitializeComponent();
            
            // Yeni sayfalarımızın rotalarını (yollarını) sisteme kaydediyoruz
            Routing.RegisterRoute(nameof(Views.AddTaskPage), typeof(Views.AddTaskPage));
            Routing.RegisterRoute(nameof(Views.PeriodsPage), typeof(Views.PeriodsPage));
            Routing.RegisterRoute(nameof(Views.TaskListPage), typeof(Views.TaskListPage));
        Routing.RegisterRoute(nameof(Views.NotesPage), typeof(Views.NotesPage));
        Routing.RegisterRoute("NoteEditorPage", typeof(Views.NoteEditorPage));
        }
}
