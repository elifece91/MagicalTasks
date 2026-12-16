using ToDoListApp.Services;

namespace ToDoListApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var window = new Window(new AppShell());

		// Uygulama arka plana geçince şelale sesi dursun, geri dönünce devam etsin
		window.Stopped += (_, _) => AudioService.PauseAmbient();
		window.Resumed += async (_, _) =>
		{
			await AudioService.StartAmbientAsync();
			AppEvents.RaiseResumed(); // Gün değişmiş olabilir: listeler yenilensin
		};

		return window;
	}
}
