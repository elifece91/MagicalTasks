using Microsoft.Extensions.Logging;

namespace ToDoListApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("GreatVibes.ttf", "FantasyFont");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

        // Dependency Injection Kayıtları (State Loss yaşamamak için)
        builder.Services.AddSingleton<Services.DatabaseService>();
        builder.Services.AddSingleton<ViewModels.HomeViewModel>();
        builder.Services.AddTransient<Views.HomePage>();
        builder.Services.AddSingleton<ViewModels.TaskListViewModel>();
        builder.Services.AddTransient<Views.TaskListPage>();
        builder.Services.AddTransient<Views.PeriodsPage>();
        
        // Notes Feature
        builder.Services.AddSingleton<ViewModels.NotesViewModel>();
        builder.Services.AddTransient<Views.NotesPage>();
        builder.Services.AddTransient<ViewModels.NoteEditorViewModel>();
        builder.Services.AddTransient<Views.NoteEditorPage>();

		return builder.Build();
	}
}
