using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class PeriodsPage : ContentPage
{
    public PeriodsPage(TaskListViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private async void OnDailyTapped(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period=Daily");
    }


    private async void OnBackClicked(object? sender, EventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }

    private async void OnWeeklyTapped(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period=Weekly");
    }

    private async void OnMonthlyTapped(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period=Monthly");
    }

    private async void OnYearlyTapped(object? sender, TappedEventArgs e)
    {
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync($"{nameof(TaskListPage)}?Period=Yearly");
    }
}