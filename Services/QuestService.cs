using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Haftalık büyü görevi: hedef sayıya ulaşınca ödülü toplanır
public sealed record Quest(string Id, string Icon, int Goal, int Reward, string TitleEn, string TitleTr, Func<int> Progress)
{
    public string Title => string.Format(AppStrings.IsTurkish ? TitleTr : TitleEn, Goal);
}

// Her hafta havuzdan 3 görev seçilir (haftaya göre sabit; herkes için hafta başında yenilenir)
public static class QuestService
{
    public const int PerWeek = 3;

    private static DateTime WeekStart => StatsService.StartOfWeek(DateTime.Today, AppStrings.Culture.DateTimeFormat.FirstDayOfWeek);
    private static string WeekKey => WeekStart.ToString("yyyy-MM-dd");

    private static int Pref(string k) => Preferences.Default.Get(k, 0);

    // Hafta başındaki sayaçlar: haftalık ilerleme bunlardan farkla hesaplanır
    private static void EnsureWeek()
    {
        if (Preferences.Default.Get("QuestWeek", string.Empty) == WeekKey) return;
        Preferences.Default.Set("QuestWeek", WeekKey);
        Preferences.Default.Set("QuestPerfectStart", SettingsService.PerfectDays);
        Preferences.Default.Set("QuestNotesStart", SettingsService.NotesCreated);
        Preferences.Default.Set("QuestClaimed", string.Empty);
    }

    private static int TasksThisWeek() => StatsService.SumSince(WeekStart);

    private static int ActiveDaysThisWeek()
    {
        int n = 0;
        for (var d = WeekStart; d <= DateTime.Today; d = d.AddDays(1))
            if (StatsService.CountOn(d) > 0) n++;
        return n;
    }

    private static int BestDayThisWeek()
    {
        int best = 0;
        for (var d = WeekStart; d <= DateTime.Today; d = d.AddDays(1))
            best = Math.Max(best, StatsService.CountOn(d));
        return best;
    }

    private static readonly Quest[] Pool =
    [
        new("tasks15", Icons.TaskAlt, 15, 40, "Complete {0} tasks this week", "Bu hafta {0} görev tamamla", TasksThisWeek),
        new("tasks25", Icons.Stars, 25, 60, "Complete {0} tasks this week", "Bu hafta {0} görev tamamla", TasksThisWeek),
        new("days4", Icons.Calendar, 4, 40, "Cast spells on {0} different days", "{0} farklı günde görev yap", ActiveDaysThisWeek),
        new("days6", Icons.Fire, 6, 60, "Cast spells on {0} different days", "{0} farklı günde görev yap", ActiveDaysThisWeek),
        new("perfect2", Icons.Sun, 2, 45, "Have {0} perfect days", "{0} kusursuz gün yaşa", () => SettingsService.PerfectDays - Pref("QuestPerfectStart")),
        new("notes3", Icons.Scroll, 3, 30, "Write {0} notes", "{0} not yaz", () => SettingsService.NotesCreated - Pref("QuestNotesStart")),
        new("bigday5", Icons.Sparkle, 5, 35, "Finish {0} tasks in a single day", "Bir günde {0} görev bitir", BestDayThisWeek),
    ];

    // Bu haftanın görevleri: aynı türden iki görev (ör. 15 ve 25 görev) aynı haftaya düşmez
    public static IReadOnlyList<Quest> ThisWeek
    {
        get
        {
            EnsureWeek();
            var rnd = new Random(WeekStart.Year * 1000 + WeekStart.DayOfYear);
            var picked = new List<Quest>();
            foreach (var q in Pool.OrderBy(_ => rnd.Next()))
            {
                string family = new string(q.Id.TakeWhile(char.IsLetter).ToArray());
                if (picked.Any(p => p.Id.StartsWith(family))) continue;
                picked.Add(q);
                if (picked.Count == PerWeek) break;
            }
            return picked;
        }
    }

    private static HashSet<string> Claimed =>
        Preferences.Default.Get("QuestClaimed", string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();

    public static bool IsClaimed(Quest q) => Claimed.Contains(q.Id);

    public static int ProgressOf(Quest q) => Math.Clamp(q.Progress(), 0, q.Goal);

    public static bool IsDone(Quest q) => ProgressOf(q) >= q.Goal;

    public static bool HasClaimable => ThisWeek.Any(q => IsDone(q) && !IsClaimed(q));

    public static bool Claim(Quest q)
    {
        EnsureWeek();
        if (!IsDone(q) || IsClaimed(q)) return false;
        var c = Claimed;
        c.Add(q.Id);
        Preferences.Default.Set("QuestClaimed", string.Join(",", c));
        GamificationService.Grant(q.Reward);
        FairyService.QuestsClaimedTotal += 1;
        return true;
    }

    // Haftanın bitmesine kalan gün
    public static int DaysLeft => Math.Max(1, (WeekStart.AddDays(7) - DateTime.Today).Days);
}
