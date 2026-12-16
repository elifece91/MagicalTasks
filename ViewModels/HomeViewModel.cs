using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class HomeViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    [ObservableProperty]
    private string _pendingTasksText = string.Empty;

    [ObservableProperty]
    private string _streakText = string.Empty;

    [ObservableProperty]
    private string _manaText = string.Empty;

    [ObservableProperty]
    private bool _hasStreak;

    [ObservableProperty]
    private string _ambientIcon = "🔇";

    public HomeViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    public async Task LoadAsync()
    {
        var tasks = await _databaseService.GetTasksAsync();

        // Sadece tamamlanmamış günlük görevleri say
        int count = tasks.Count(t => t.Period == TaskPeriod.Daily && !t.IsCompleted);

        PendingTasksText = count switch
        {
            0 => AppStrings.PendingNone,
            1 => AppStrings.PendingOne,
            _ => string.Format(AppStrings.PendingManyFormat, count)
        };

        int streak = GamificationService.CurrentStreak;
        HasStreak = streak > 0;
        StreakText = string.Format(AppStrings.StreakFormat, streak);
        ManaText = string.Format(AppStrings.ManaFormat, GamificationService.Mana);
        AmbientIcon = SettingsService.AmbientEnabled ? "🎵" : "🔇";

        await ReminderService.RefreshDailyReminderAsync(count);
    }

    // Şelale sesini aç / kapat
    [RelayCommand]
    private async Task ToggleAmbientAsync()
    {
        SettingsService.AmbientEnabled = !SettingsService.AmbientEnabled;
        AmbientIcon = SettingsService.AmbientEnabled ? "🎵" : "🔇";

        if (SettingsService.AmbientEnabled)
            await AudioService.StartAmbientAsync();
        else
            AudioService.StopAmbient();
    }
}
