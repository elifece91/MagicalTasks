using ToDoListApp.Services;

namespace ToDoListApp.Views;

public partial class HomePage : ContentPage
{
    private readonly ViewModels.HomeViewModel _viewModel;

    public HomePage(ViewModels.HomeViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // İlk açılışta kısa tanıtımı göster
        if (!SettingsService.OnboardingDone)
        {
            await Navigation.PushModalAsync(new OnboardingPage());
            return; // Tanıtım kapanınca OnAppearing tekrar çalışır
        }

        await _viewModel.LoadAsync();
        await AudioService.StartAmbientAsync();
    }

    private async void OnViewTasksClicked(object? sender, TappedEventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(nameof(PeriodsPage));
    }

    private async void OnNotesClicked(object? sender, TappedEventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(nameof(NotesPage));
    }

    private async void OnSettingsClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(nameof(SettingsPage));
    }
}
