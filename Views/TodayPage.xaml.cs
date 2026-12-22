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
        _viewModel.TaskDeleted -= OnTaskDeleted;
        _viewModel.TaskDeleted += OnTaskDeleted;
        _viewModel.ChestOpened -= OnChestOpened;
        _viewModel.ChestOpened += OnChestOpened;
        Toast.Attach();

        await _viewModel.LoadAsync();
        await AudioService.StartAmbientAsync();
        ShowUndoIfNeeded();

        // Eski sürümden gelenler: Lumi adını bir kez sorar
        if (!SettingsService.NameAsked && string.IsNullOrWhiteSpace(SettingsService.PlayerName))
        {
            SettingsService.NameAsked = true;
            var name = await DisplayPromptAsync(string.Format(AppStrings.NamePromptTitleFormat, FairyService.Active.Name), AppStrings.NamePromptText,
                AppStrings.Save, AppStrings.Cancel, AppStrings.StoryNamePlaceholder, maxLength: 20);
            if (!string.IsNullOrWhiteSpace(name))
            {
                SettingsService.PlayerName = name;
                await _viewModel.LoadAsync();
            }
        }

        await ShowRankChangeAsync();

        // Dün bir gün kaçtıysa seriyi kurtarma şansı (kapanınca OnAppearing tekrar çalışır)
        if (StreakRescueService.ShouldPrompt)
            await Navigation.PushModalAsync(new StreakRescuePage());
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _taskService.TaskCompleted -= OnTaskCompleted;
        AppEvents.Resumed -= OnAppResumed;
        _viewModel.TaskDeleted -= OnTaskDeleted;
        _viewModel.ChestOpened -= OnChestOpened;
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

    private void OnTaskDeleted(object? sender, EventArgs e) => ShowUndoIfNeeded();

    private async void OnAppResumed(object? sender, EventArgs e) => await _viewModel.LoadAsync();

    // Sandık açılınca: sandık zıplar, ışıltılar saçılır
    // Peri rütbesi yükseldiyse kutla, düştüyse nazikçe haber ver
    private async Task ShowRankChangeAsync()
    {
        int change = RankService.TakeRankChange();
        if (change == 0) return;
        var name = RankService.Current.Name;
        if (change > 0)
        {
            AudioService.PlayComplete();
            await DisplayAlertAsync(AppStrings.RankUpTitle, string.Format(AppStrings.RankUpFormat, name), AppStrings.Ok);
        }
        else
            await DisplayAlertAsync(AppStrings.RankDownTitle, string.Format(AppStrings.RankDownFormat, name), AppStrings.Ok);
    }

    private async void OnChestOpened(int amount)
    {
        _ = Sparkles.PlayAsync();
        await ChestIcon.ScaleToAsync(1.6, 180, Easing.CubicOut);
        await ChestIcon.RotateToAsync(-12, 70);
        await ChestIcon.RotateToAsync(12, 70);
        await ChestIcon.RotateToAsync(0, 70);
        await ChestIcon.ScaleToAsync(1, 260, Easing.SpringOut);
    }

    private async void OnTaskCompleted(object? sender, TodoItem e)
    {
        await Sparkles.PlayAsync();
        await ShowRankChangeAsync();
        // Seri bugünkü görevle 1'e düştüyse kurtarma ekranı
        if (StreakRescueService.ShouldPrompt)
            await Navigation.PushModalAsync(new StreakRescuePage());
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
