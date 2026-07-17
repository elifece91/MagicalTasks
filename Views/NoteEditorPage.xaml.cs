using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class NoteEditorPage : ContentPage
{
    public NoteEditorPage(NoteEditorViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
