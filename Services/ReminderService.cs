using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Bildirimler: günlük özet + göreve özel hatırlatıcılar
public static class ReminderService
{
    // Günlük özet: önümüzdeki 7 günün her biri için ayrı bildirim (1..7) + uygulama hiç açılmazsa 8. günden itibaren tekrarlayan genel bildirim (8)
    private const int DailySummaryFirstId = 1;
    private const int DailySummaryDays = 7;
    private const int DailyFallbackId = 8;

    // Göreve özel hatırlatıcılar: her görev için 8 yuva (gün gün tekrar için)
    private const int TaskReminderBase = 100000;
    private const int SlotsPerTask = 8;
    private const int LegacyTaskReminderOffset = 1000;

    private static AndroidOptions AndroidStyle => new()
    {
        IconSmallName = new AndroidIcon("ic_stat_sparkle"),
        Color = new AndroidColor(unchecked((int)0xFFFF1493)) // Neon pembe
    };

    // Bildirim izni ister. Kullanıcı izin verirse true döner.
    public static async Task<bool> EnsurePermissionAsync()
    {
        try
        {
            if (await LocalNotificationCenter.Current.AreNotificationsEnabled())
                return true;

            return await LocalNotificationCenter.Current.RequestNotificationPermission();
        }
        catch
        {
            return false;
        }
    }

    // Günlük özet bildirimlerini yeniden kurar. Her gün için o gün bekleyecek görev sayısı ayrı hesaplanır.
    public static async Task RefreshDailyReminderAsync(IReadOnlyCollection<TodoItem> tasks)
    {
        try
        {
            for (int id = DailySummaryFirstId; id <= DailyFallbackId; id++)
                LocalNotificationCenter.Current.Cancel(id);

            if (!SettingsService.DailyReminderEnabled)
                return;

            if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
                return;

            var time = SettingsService.DailyReminderTime;

            for (int i = 0; i < DailySummaryDays; i++)
            {
                var day = DateTime.Today.AddDays(i);
                var when = day.Add(time);
                if (when <= DateTime.Now)
                    continue;

                int pending = TaskSchedule.PendingCountOn(tasks, day);
                string text = pending switch
                {
                    0 => AppStrings.DailyNotifEmpty,
                    1 => AppStrings.DailyNotifPendingOne,
                    _ => string.Format(AppStrings.DailyNotifPendingFormat, pending)
                };

                await ShowAsync(DailySummaryFirstId + i, AppStrings.DailyNotifTitle, text, when, NotificationRepeat.No);
            }

            // Kullanıcı bir hafta uygulamayı açmazsa her gün genel bir hatırlatma gelsin
            await ShowAsync(DailyFallbackId, AppStrings.DailyNotifTitle, AppStrings.DailyNotifMissYou,
                DateTime.Today.AddDays(DailySummaryDays).Add(time), NotificationRepeat.Daily);
        }
        catch
        {
            // Bildirim kurulamazsa uygulama çalışmaya devam eder
        }
    }

    // Göreve özel hatırlatıcıyı kurar. Günlük görevler her gün (ya da seçili günlerde), haftalık görevler her hafta tekrarlar.
    public static async Task ScheduleTaskReminderAsync(TodoItem task)
    {
        try
        {
            CancelTaskReminder(task);

            if (task.ReminderAt is not DateTime reminder)
                return;

            var now = DateTime.Now;
            var title = task.Title ?? string.Empty;

            switch (task.Period)
            {
                case TaskPeriod.Daily:
                {
                    var time = reminder.TimeOfDay;
                    bool doneToday = task.IsCompleted;

                    if (task.RepeatDays == 0)
                    {
                        var next = DateTime.Today.Add(time);
                        if (next <= now || doneToday)
                            next = next.AddDays(1);
                        await ShowAsync(SlotId(task, 0), AppStrings.TaskReminderTitle, title, next, NotificationRepeat.Daily);
                    }
                    else
                    {
                        foreach (var day in Enum.GetValues<DayOfWeek>().Where(task.RepeatsOn))
                        {
                            var next = NextWeekday(day, time, now);
                            if (doneToday && next.Date == DateTime.Today)
                                next = next.AddDays(7);
                            await ShowAsync(SlotId(task, (int)day + 1), AppStrings.TaskReminderTitle, title, next, NotificationRepeat.Weekly);
                        }
                    }
                    break;
                }

                case TaskPeriod.Weekly:
                {
                    var next = NextWeekday(reminder.DayOfWeek, reminder.TimeOfDay, now);
                    // Bu hafta zaten tamamlandıysa bir sonraki haftadan başla
                    if (task.IsCompleted && next < TaskSchedule.WeekStart(now).AddDays(7))
                        next = next.AddDays(7);
                    await ShowAsync(SlotId(task, 0), AppStrings.TaskReminderTitle, title, next, NotificationRepeat.Weekly);
                    break;
                }

                default:
                    if (reminder > now && !task.IsCompleted)
                        await ShowAsync(SlotId(task, 0), AppStrings.TaskReminderTitle, title, reminder, NotificationRepeat.No);
                    break;
            }
        }
        catch
        {
        }
    }

    public static void CancelTaskReminder(TodoItem task)
    {
        try
        {
            for (int slot = 0; slot < SlotsPerTask; slot++)
                LocalNotificationCenter.Current.Cancel(SlotId(task, slot));
            LocalNotificationCenter.Current.Cancel(LegacyTaskReminderOffset + task.Id);
        }
        catch
        {
        }
    }

    // Yedekten dönünce ya da sürüm güncellenince tüm hatırlatıcıları baştan kurar
    public static async Task RescheduleAllAsync(IReadOnlyCollection<TodoItem> tasks)
    {
        try
        {
            LocalNotificationCenter.Current.CancelAll();
        }
        catch
        {
        }

        foreach (var task in tasks)
            await ScheduleTaskReminderAsync(task);

        await RefreshDailyReminderAsync(tasks);
    }

    private static int SlotId(TodoItem task, int slot) => TaskReminderBase + task.Id * SlotsPerTask + slot;

    // Verilen haftanın gününün, şu andan sonraki ilk saati
    private static DateTime NextWeekday(DayOfWeek day, TimeSpan time, DateTime now)
    {
        int diff = ((int)day - (int)now.DayOfWeek + 7) % 7;
        var next = now.Date.AddDays(diff).Add(time);
        if (next <= now)
            next = next.AddDays(7);
        return next;
    }

    private static Task ShowAsync(int id, string title, string text, DateTime when, NotificationRepeat repeat)
    {
        var request = new NotificationRequest
        {
            NotificationId = id,
            Title = title,
            Description = text,
            Android = AndroidStyle,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = when,
                RepeatType = repeat
            }
        };
        return LocalNotificationCenter.Current.Show(request);
    }
}
