using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Ana ekran widget'ı için bugünün özetini telefona yazar ve widget'ı yeniler.
// Widget uygulama kapalıyken de çalıştığı için veriyi Preferences'tan okur.
public static partial class WidgetService
{
    public const int MaxLines = 4;
    public const char Separator = '\u001F';

    public static void Publish(TodayPlan plan)
    {
        try
        {
            int total = plan.TodayItems.Count;
            int done = plan.TodayItems.Count(t => t.IsCompleted);
            var pending = plan.TodayItems.Where(t => !t.IsCompleted)
                .Concat(plan.ThisWeek)
                .Select(t => t.Title)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Distinct()
                .ToList();

            var p = Preferences.Default;
            p.Set("WidgetDate", DateTime.Today.ToString("yyyy-MM-dd"));
            p.Set("WidgetDone", done);
            p.Set("WidgetTotal", total);
            p.Set("WidgetMore", Math.Max(0, pending.Count - MaxLines));
            p.Set("WidgetLines", string.Join(Separator, pending.Take(MaxLines)));
            p.Set("WidgetCount", total == 0 ? string.Empty : $"{done}/{total}");
            p.Set("WidgetEmpty", total > 0 && done == total ? AppStrings.WidgetAllDone : AppStrings.WidgetNothing);
            p.Set("WidgetMoreFormat", AppStrings.WidgetMoreFormat);
            p.Set("WidgetNewDay", AppStrings.WidgetNewDay);
            p.Set("WidgetTitle", AppStrings.WidgetTitle);
            p.Set("WidgetAccent", ThemeService.GetColor("Accent", Colors.MediumSeaGreen).ToArgbHex());
            p.Set("WidgetHighlight", ThemeService.GetColor("Highlight", Colors.Gold).ToArgbHex());

            PlatformRefresh();
        }
        catch
        {
            // Widget yenilenemese de uygulama çalışmaya devam etsin
        }
    }

    static partial void PlatformRefresh();
}
