using CommunityToolkit.Mvvm.ComponentModel;
using ToDoListApp.Controls;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class StatsViewModel : ObservableObject
{
    [ObservableProperty] private string _weekText = "0";
    [ObservableProperty] private string _monthText = "0";
    [ObservableProperty] private string _totalText = "0";
    [ObservableProperty] private string _streakText = "0";
    [ObservableProperty] private string _bestStreakText = "0";
    [ObservableProperty] private string _perfectDaysText = "0";
    [ObservableProperty] private string _bestDayText = string.Empty;
    [ObservableProperty] private string _weekCompareText = string.Empty;
    [ObservableProperty] private string _activeDaysText = string.Empty;

    public WeekChartDrawable WeekChart { get; } = new();
    public StarMapDrawable StarMap { get; } = new();

    public void Load()
    {
        var culture = AppStrings.Culture;
        var today = DateTime.Today;
        var weekStart = StatsService.StartOfWeek(today, culture.DateTimeFormat.FirstDayOfWeek);
        int thisWeek = StatsService.SumSince(weekStart);
        // Adil kıyas: geçen haftanın aynı gününe kadar olan kısmı
        int lastWeek = StatsService.SumBetween(weekStart.AddDays(-7), today.AddDays(-7));

        WeekText = thisWeek.ToString();
        MonthText = StatsService.SumSince(new DateTime(today.Year, today.Month, 1)).ToString();
        TotalText = SettingsService.TotalCompleted.ToString();
        StreakText = GamificationService.CurrentStreak.ToString();
        BestStreakText = SettingsService.BestStreak.ToString();
        PerfectDaysText = SettingsService.PerfectDays.ToString();

        WeekCompareText = lastWeek == 0 && thisWeek == 0 ? AppStrings.StatsStartHint
            : thisWeek == lastWeek ? AppStrings.StatsWeekSame
            : thisWeek > lastWeek ? string.Format(AppStrings.StatsWeekUpFormat, thisWeek - lastWeek)
            : string.Format(AppStrings.StatsWeekDownFormat, lastWeek - thisWeek);

        var best = StatsService.BestDay();
        BestDayText = best is null ? string.Empty
            : string.Format(AppStrings.StatsBestDayFormat, best.Value.Day.ToString("d MMMM", culture), best.Value.Count);
        ActiveDaysText = string.Format(AppStrings.StatsActiveDaysFormat, StatsService.ActiveDays);

        WeekChart.Days = StatsService.LastDays(7)
            .Select(d => (culture.DateTimeFormat.GetAbbreviatedDayName(d.Day.DayOfWeek), d.Count, d.Day == today))
            .ToList();
        StarMap.Days = StatsService.LastDays(28);
    }
}
