using Android.App;
using Android.Appwidget;
using Android.Content;
using Android.Widget;
using ToDoListApp.Services;

namespace ToDoListApp;

// Ana ekran widget'ı: bugünün ilerlemesi ve sıradaki görevler. Dokununca uygulama açılır.
[BroadcastReceiver(Label = "@string/widget_label", Exported = true)]
[IntentFilter(new[] { AppWidgetManager.ActionAppwidgetUpdate })]
[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/today_widget_info")]
public class TodayWidgetProvider : AppWidgetProvider
{
    private static readonly int[] LineIds =
    [
        Resource.Id.widget_line1, Resource.Id.widget_line2, Resource.Id.widget_line3, Resource.Id.widget_line4
    ];

    public override void OnUpdate(Context? context, AppWidgetManager? appWidgetManager, int[]? appWidgetIds)
    {
        if (context == null || appWidgetManager == null || appWidgetIds == null)
            return;
        foreach (int id in appWidgetIds)
            appWidgetManager.UpdateAppWidget(id, Build(context));
    }

    public static void UpdateAll(Context context)
    {
        var manager = AppWidgetManager.GetInstance(context);
        if (manager == null) return;
        var ids = manager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(TodayWidgetProvider))));
        if (ids == null || ids.Length == 0) return;
        var views = Build(context);
        foreach (int id in ids)
            manager.UpdateAppWidget(id, views);
    }

    private static RemoteViews Build(Context context)
    {
        var prefs = context.GetSharedPreferences(context.PackageName + "_preferences", FileCreationMode.Private)!;
        string Get(string key, string fallback = "") => prefs.GetString(key, fallback) ?? fallback;

        var views = new RemoteViews(context.PackageName, Resource.Layout.today_widget);

        views.SetTextViewText(Resource.Id.widget_title, Get("WidgetTitle", "Magical Tasks"));
        if (TryColor(Get("WidgetHighlight"), out var highlight))
            views.SetTextColor(Resource.Id.widget_title, highlight);

        bool fresh = Get("WidgetDate") == DateTime.Today.ToString("yyyy-MM-dd");
        int done = fresh ? prefs.GetInt("WidgetDone", 0) : 0;
        int total = fresh ? prefs.GetInt("WidgetTotal", 0) : 0;
        var lines = fresh
            ? Get("WidgetLines").Split(WidgetService.Separator, StringSplitOptions.RemoveEmptyEntries)
            : [];

        views.SetTextViewText(Resource.Id.widget_count, fresh ? Get("WidgetCount") : string.Empty);
        views.SetProgressBar(Resource.Id.widget_progress, Math.Max(1, total), done, false);
        views.SetViewVisibility(Resource.Id.widget_progress, total > 0 ? Android.Views.ViewStates.Visible : Android.Views.ViewStates.Gone);

        bool hasAccent = TryColor(Get("WidgetAccent"), out var accent);
        for (int i = 0; i < LineIds.Length; i++)
        {
            if (i < lines.Length)
            {
                views.SetTextViewText(LineIds[i], "✦  " + lines[i]);
                views.SetViewVisibility(LineIds[i], Android.Views.ViewStates.Visible);
            }
            else
            {
                views.SetViewVisibility(LineIds[i], Android.Views.ViewStates.Gone);
            }
        }

        int more = fresh ? prefs.GetInt("WidgetMore", 0) : 0;
        string footer = !fresh ? Get("WidgetNewDay", "✨")
            : lines.Length == 0 ? Get("WidgetEmpty")
            : more > 0 ? string.Format(Get("WidgetMoreFormat", "+{0}"), more)
            : string.Empty;
        views.SetTextViewText(Resource.Id.widget_footer, footer);
        views.SetViewVisibility(Resource.Id.widget_footer, string.IsNullOrEmpty(footer) ? Android.Views.ViewStates.Gone : Android.Views.ViewStates.Visible);
        if (hasAccent)
            views.SetTextColor(Resource.Id.widget_footer, accent);

        var launch = context.PackageManager?.GetLaunchIntentForPackage(context.PackageName!);
        if (launch != null)
        {
            // Uygulama açıksa hangi sekmede kaldıysa değil, Bugün ekranında açılsın
            launch.PutExtra(MainActivity.ExtraOpenToday, true);
            launch.AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop | ActivityFlags.ClearTop);
            var flags = PendingIntentFlags.UpdateCurrent;
            if (OperatingSystem.IsAndroidVersionAtLeast(23))
                flags |= PendingIntentFlags.Immutable;
            var pending = PendingIntent.GetActivity(context, 0, launch, flags);
            views.SetOnClickPendingIntent(Resource.Id.widget_root, pending);
        }
        return views;
    }

    // Uygulama renkleri "#RRGGBB" biçiminde kaydeder
    private static bool TryColor(string hex, out Android.Graphics.Color color)
    {
        color = default;
        if (string.IsNullOrEmpty(hex)) return false;
        try
        {
            color = Android.Graphics.Color.ParseColor(hex);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
