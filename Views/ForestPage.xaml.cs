using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class ForestPage : ContentPage
{
    private readonly ForestViewModel _viewModel;

    public ForestPage(ForestViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Load();

        // Yıldız Tohumu hazırsa hafifçe nabız gibi atar
        if (_viewModel.StarSeedReady)
        {
            await SeedIcon.ScaleToAsync(1.3, 300, Easing.CubicOut);
            await SeedIcon.ScaleToAsync(1, 400, Easing.SpringOut);
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
