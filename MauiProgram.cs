using Microsoft.Extensions.Logging;
using Plugin.LocalNotification;

namespace ToDoListApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			// Hatırlatıcı bildirimleri. Android 8+ kanalsız bildirimi sessizce düşürür: varsayılan kanalı açıkça kur
			.UseLocalNotification(config => config.AddAndroid(android => android.AddChannel(
				new Plugin.LocalNotification.Core.Models.AndroidOption.AndroidNotificationChannelRequest
				{
					Id = Plugin.LocalNotification.Core.Models.AndroidOption.AndroidOptions.DefaultChannelId,
					Name = "Magical Tasks",
					Description = "Reminders",
					Importance = Plugin.LocalNotification.Core.Models.AndroidOption.AndroidImportance.High,
				})))
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
				fonts.AddFont("GreatVibes.ttf", "FantasyFont");
				fonts.AddFont("Caveat-Medium.ttf", "NoteCaveat");
				fonts.AddFont("PatrickHand-Regular.ttf", "NotePatrick");
				fonts.AddFont("CormorantGaramond-SemiBold.ttf", "NoteCormorant");
				fonts.AddFont("MaterialIconsRound-Regular.otf", "Icons");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

        // Dependency Injection Kayıtları
        builder.Services.AddSingleton<Services.DatabaseService>();
        builder.Services.AddSingleton<Services.TaskService>();
        builder.Services.AddSingleton<Services.BackupService>();

        // Bugün
        builder.Services.AddSingleton<ViewModels.TodayViewModel>();
        builder.Services.AddTransient<Views.TodayPage>();

        // Görevler
        builder.Services.AddSingleton<ViewModels.TaskListViewModel>();
        builder.Services.AddTransient<Views.TaskListPage>();
        builder.Services.AddTransient<Views.PeriodsPage>();
        builder.Services.AddTransient<ViewModels.TaskEditorViewModel>();
        builder.Services.AddTransient<Views.TaskEditorPage>();

        // Notlar
        builder.Services.AddSingleton<ViewModels.NotesViewModel>();
        builder.Services.AddTransient<Views.NotesPage>();
        builder.Services.AddTransient<ViewModels.NoteEditorViewModel>();
        builder.Services.AddTransient<Views.NoteEditorPage>();

        // Ayarlar
        builder.Services.AddTransient<ViewModels.GardenViewModel>();
        builder.Services.AddTransient<Views.GardenPage>();
        builder.Services.AddTransient<ViewModels.StatsViewModel>();
        builder.Services.AddTransient<Views.StatsPage>();
        builder.Services.AddTransient<ViewModels.ForestViewModel>();
        builder.Services.AddTransient<Views.ForestPage>();
        builder.Services.AddTransient<ViewModels.SettingsViewModel>();
        builder.Services.AddTransient<Views.SettingsPage>();

#if ANDROID
		// Not editöründe Android'in pembe alt çizgisi görünmesin (Entry'de yalnız ClassId="Plain" olanlarda)
		Microsoft.Maui.Handlers.EditorHandler.Mapper.AppendToMapping("NoUnderline", (handler, _) =>
			handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent));
		Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
		{
			if (view is Entry { ClassId: "Plain" })
				handler.PlatformView.BackgroundTintList = Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
		});
#endif
		return builder.Build();
	}
}
