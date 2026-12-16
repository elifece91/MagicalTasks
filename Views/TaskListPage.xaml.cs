using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class TaskListPage : ContentPage
{
    private readonly TaskListViewModel _viewModel;
    private readonly TaskService _taskService;

    public TaskListPage(TaskListViewModel viewModel, TaskService taskService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _taskService = taskService;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _taskService.TaskCompleted -= OnTaskCompleted;
        _taskService.TaskCompleted += OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        AppEvents.Resumed += OnAppResumed;
        Toast.Attach();

        _viewModel.LoadTasksCommand.Execute(null);

        // Düzenleyicide görev silindiyse "Geri al" çubuğunu göster
        if (_taskService.RecentlyDeleted != null)
            UndoBar.Show(AppStrings.TaskDeleted, _viewModel.UndoDeleteAsync, _taskService.ForgetDeleted);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _taskService.TaskCompleted -= OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        UndoBar.Hide();
        Toast.Detach();
    }

    private void OnAppResumed(object? sender, EventArgs e) => _viewModel.LoadTasksCommand.Execute(null);

    private void OnReorderCompleted(object? sender, EventArgs e)
    {
        _viewModel.ReorderCompletedCommand.Execute(null);
    }

    private async void OnTaskCompleted(object? sender, TodoItem e) => await Sparkles.PlayAsync();

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
