using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class TaskEditorPage : ContentPage
{
    private readonly TaskEditorViewModel _viewModel;

    public TaskEditorPage(TaskEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    // Android geri tuşu / geri hareketi: önce kaydet, sonra dön
    protected override bool OnBackButtonPressed()
    {
        _viewModel.DoneCommand.Execute(null);
        return true;
    }

    // Başka bir yolla kapanırsa da değişiklikler kaybolmasın
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.SaveAsync();
    }
}
