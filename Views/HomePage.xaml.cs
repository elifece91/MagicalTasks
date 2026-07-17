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
        await _viewModel.LoadPendingTasksAsync();
    }

    private async void OnViewTasksClicked(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(nameof(PeriodsPage));
    }

    private async void OnNotesClicked(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(nameof(NotesPage));
    }
}