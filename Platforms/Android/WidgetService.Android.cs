namespace ToDoListApp.Services;

public static partial class WidgetService
{
    static partial void PlatformRefresh() => TodayWidgetProvider.UpdateAll(Platform.AppContext);
}
