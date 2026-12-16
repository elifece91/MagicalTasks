using Plugin.LocalNotification;
using Plugin.LocalNotification.Core.Models;
using Plugin.LocalNotification.Core.Models.AndroidOption;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Bildirimler: günlük hatırlatma + göreve özel hatırlatıcılar
public static class ReminderService
{
    private const int DailyReminderId = 1;
    private const int TaskReminderIdOffset = 1000;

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

    // Günlük hatırlatmayı (her gün aynı saatte) yeniden kurar. Görev sayısı değiştikçe çağrılır.
    public static async Task RefreshDailyReminderAsync(int pendingDailyTasks)
    {
        try
        {
            LocalNotificationCenter.Current.Cancel(DailyReminderId);

            if (!SettingsService.DailyReminderEnabled)
                return;

            if (!await LocalNotificationCenter.Current.AreNotificationsEnabled())
                return;

            var time = SettingsService.DailyReminderTime;
            var next = DateTime.Today.Add(time);
            if (next <= DateTime.Now)
                next = next.AddDays(1);

            string text = pendingDailyTasks switch
            {
                0 => AppStrings.DailyNotifEmpty,
                1 => AppStrings.DailyNotifPendingOne,
                _ => string.Format(AppStrings.DailyNotifPendingFormat, pendingDailyTasks)
            };

            var request = new NotificationRequest
            {
                NotificationId = DailyReminderId,
                Title = AppStrings.DailyNotifTitle,
                Description = text,
                Android = AndroidStyle,
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = next,
                    RepeatType = NotificationRepeat.Daily
                }
            };

            await LocalNotificationCenter.Current.Show(request);
        }
        catch
        {
            // Bildirim kurulamazsa uygulama çalışmaya devam eder
        }
    }

    // Göreve özel hatırlatıcı kurar (görevde ReminderAt doluysa)
    public static async Task ScheduleTaskReminderAsync(TodoItem task)
    {
        try
        {
            CancelTaskReminder(task);

            if (task.ReminderAt is not DateTime when || when <= DateTime.Now || task.IsCompleted)
                return;

            var request = new NotificationRequest
            {
                NotificationId = TaskReminderIdOffset + task.Id,
                Title = AppStrings.TaskReminderTitle,
                Description = task.Title ?? string.Empty,
                Android = AndroidStyle,
                Schedule = new NotificationRequestSchedule
                {
                    NotifyTime = when
                }
            };

            await LocalNotificationCenter.Current.Show(request);
        }
        catch
        {
        }
    }

    public static void CancelTaskReminder(TodoItem task)
    {
        try
        {
            LocalNotificationCenter.Current.Cancel(TaskReminderIdOffset + task.Id);
        }
        catch
        {
        }
    }

    // Yedekten dönünce tüm hatırlatıcıları baştan kurar
    public static async Task RescheduleAllAsync(IEnumerable<TodoItem> tasks)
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

        await RefreshDailyReminderAsync(tasks.Count(t => t.Period == TaskPeriod.Daily && !t.IsCompleted));
    }
}
