using ToDoListApp.Services;

namespace ToDoListApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();


		// Seçili büyülü tema, sayfalar oluşturulmadan önce uygulanır
		ThemeService.ApplySaved();
		ThemeService.ThemeChanged += OnThemeChanged;
	}

	// Gölgeler ve bazı fırçalar sayfa oluşurken okunur: kabuğu yeniden kurup aynı sekmeye dönüyoruz
	private void OnThemeChanged()
	{
		MainThread.BeginInvokeOnMainThread(async () =>
		{
			if (Windows.FirstOrDefault() is not { } window)
				return;
			// Tema değiştirilen sekmeye (Ayarlar ya da Bahçe) geri dön
			var route = Shell.Current?.CurrentItem?.CurrentItem?.CurrentItem?.Route ?? "SettingsPage";
			var shell = new AppShell();
			window.Page = shell;
			await shell.GoToAsync("//" + route, false);
		});
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new AppShell());

		// Uygulama arka plana geçince şelale sesi dursun, geri dönünce devam etsin
		window.Stopped += (_, _) => AudioService.PauseAmbient();
		window.Resumed += async (_, _) =>
		{
			await AudioService.StartAmbientAsync();
			ThemeService.CheckTrialExpired(); // Tema denemesi bittiyse eski temaya dön
			AppEvents.RaiseResumed(); // Gün değişmiş olabilir: listeler yenilensin
		};

		window.Created += (_, _) => ThemeService.ApplySaved(); // durum çubuğu rengi için

		return window;
	}
}
