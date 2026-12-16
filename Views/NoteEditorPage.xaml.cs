using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class NoteEditorPage : ContentPage
{
    private readonly NoteEditorViewModel _viewModel;

    public NoteEditorPage(NoteEditorViewModel viewModel)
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

    // Sayfa başka bir yolla kapanırsa (ör. sekme değişimi) yazılanlar yine kaydedilsin
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        await _viewModel.PersistAsync();
    }
}
