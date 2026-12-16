using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class GardenPage : ContentPage
{
    private readonly GardenViewModel _viewModel;

    public GardenPage(GardenViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.Watered += () => Tree.PlayWater();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Load();
        Tree.Start();
        Toast.Attach();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Tree.Stop(); // Sekme görünmüyorken animasyon pil harcamasın
        Toast.Detach();
    }
}
