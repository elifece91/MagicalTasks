using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class NotesPage : ContentPage
{
    private readonly NotesViewModel _viewModel;

    public NotesPage(NotesViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = _viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadNotesCommand.Execute(null);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
