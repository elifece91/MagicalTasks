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
        Toast.Attach();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Toast.Detach();
    }

    private void OnReorderCompleted(object? sender, EventArgs e)
    {
        _viewModel.ReorderCompletedCommand.Execute(null);
    }
}
