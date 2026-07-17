using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class TaskListPage : ContentPage
{
	private readonly TaskListViewModel _viewModel;

	public TaskListPage(TaskListViewModel viewModel)
	{
		InitializeComponent();
		_viewModel = viewModel;
		BindingContext = viewModel;
	}

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadTasksCommand.Execute(null);
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}