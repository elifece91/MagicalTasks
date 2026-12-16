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
        _viewModel.TaskDeleted -= OnTaskDeleted;
        _viewModel.TaskDeleted += OnTaskDeleted;
        Toast.Attach();

        _viewModel.LoadTasksCommand.Execute(null);

        // Düzenleyicide görev silindiyse "Geri al" çubuğunu göster
        ShowUndoIfNeeded();
    }

    private void ShowUndoIfNeeded()
    {
        if (_taskService.RecentlyDeleted != null)
            UndoBar.Show(AppStrings.TaskDeleted, _viewModel.UndoDeleteAsync, _taskService.ForgetDeleted);
    }

    private void OnTaskDeleted(object? sender, EventArgs e) => ShowUndoIfNeeded();

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _taskService.TaskCompleted -= OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        _viewModel.TaskDeleted -= OnTaskDeleted;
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

    // Karta dokununca düzenleyici açılır (dokunma tanıyıcısı kaydırmayı engellediği için seçim kullanılıyor)
    private void OnTaskSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not CollectionView cv || e.CurrentSelection.FirstOrDefault() is not TodoItem task)
            return;
        cv.SelectedItem = null;
        _viewModel.OpenTaskCommand.Execute(task);
    }
}
