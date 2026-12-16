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

    private Task OpenPeriodAsync(string period)
    {
        AudioService.PlayWaterDrop();
        return Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period={period}");
    }

    private async void OnDailyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync("Daily");

    private async void OnWeeklyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync("Weekly");

    private async void OnMonthlyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync("Monthly");

    private async void OnYearlyTapped(object? sender, TappedEventArgs e) => await OpenPeriodAsync("Yearly");

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
