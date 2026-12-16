using ToDoListApp.Models;
using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class PeriodsPage : ContentPage
{
    private readonly TaskListViewModel _viewModel;

    public PeriodsPage(TaskListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.LoadTasksCommand.Execute(null); // Görev sayılarını güncelle
    }

    private Task OpenPeriodAsync(TaskPeriod period)
    {
        AudioService.PlayWaterDrop();
        return Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period={period}");
    }

    private async void OnOnceTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync(TaskPeriod.None);

    private async void OnDailyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync(TaskPeriod.Daily);

    private async void OnWeeklyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync(TaskPeriod.Weekly);

    private async void OnMonthlyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync(TaskPeriod.Monthly);

    private async void OnYearlyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync(TaskPeriod.Yearly);

    // Arama sonucuna dokununca düzenleyici açılır
    private void OnSearchResultSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (sender is not CollectionView cv || e.CurrentSelection.FirstOrDefault() is not TodoItem task)
            return;
        cv.SelectedItem = null;
        _viewModel.OpenTaskCommand.Execute(task);
    }
}
