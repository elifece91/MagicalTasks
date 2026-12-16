using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class TodayPage : ContentPage
{
    private readonly TodayViewModel _viewModel;
    private readonly TaskService _taskService;

    public TodayPage(TodayViewModel viewModel, TaskService taskService)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _taskService = taskService;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        // İlk açılışta kısa tanıtımı göster
        if (!SettingsService.OnboardingDone)
        {
            await Navigation.PushModalAsync(new OnboardingPage());
            return; // Tanıtım kapanınca OnAppearing tekrar çalışır
        }

        _taskService.TaskCompleted -= OnTaskCompleted;
        _taskService.TaskCompleted += OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        AppEvents.Resumed += OnAppResumed;
        Toast.Attach();

        await _viewModel.LoadAsync();
        await AudioService.StartAmbientAsync();
        ShowUndoIfNeeded();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _taskService.TaskCompleted -= OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        UndoBar.Hide();
        Toast.Detach();
    }

    // Düzenleyicide görev silindiyse buraya dönünce "Geri al" çubuğunu göster
    private void ShowUndoIfNeeded()
    {
        if (_taskService.RecentlyDeleted == null)
            return;

        UndoBar.Show(AppStrings.TaskDeleted,
            async () =>
            {
                await _viewModel.UndoDeleteAsync();
                await _viewModel.LoadAsync();
            },
            _taskService.ForgetDeleted);
    }

    private async void OnAppResumed(object? sender, EventArgs e) => await _viewModel.LoadAsync();

    private async void OnTaskCompleted(object? sender, TodoItem e) => await Sparkles.PlayAsync();
}
