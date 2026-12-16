namespace ToDoListApp.Services;

// Gün gün kaç görev tamamlandığını tutar (istatistik ekranı ve grafikler için).
// Telefonda "2026-12-16:3,2026-12-15:5" biçiminde saklanır; son ~400 gün tutulur.
public static class StatsService
{
    private const int KeepDays = 400;

    private static string Key(DateTime day) => day.ToString("yyyy-MM-dd");

    private static Dictionary<string, int> Load()
    {
        var map = new Dictionary<string, int>();
        foreach (var part in SettingsService.CompletionHistory.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split(':');
            if (kv.Length == 2 && int.TryParse(kv[1], out int n) && n > 0)
                map[kv[0]] = n;
        }
        return map;
    }

    private static void Save(Dictionary<string, int> map)
    {
        var oldest = Key(DateTime.Today.AddDays(-KeepDays));
        SettingsService.CompletionHistory = string.Join(",",
            map.Where(kv => kv.Value > 0 && string.CompareOrdinal(kv.Key, oldest) >= 0)
               .OrderByDescending(kv => kv.Key)
               .Select(kv => $"{kv.Key}:{kv.Value}"));
    }

    public static void RecordCompletion(DateTime day) => Change(day, +1);

    // Tik kaldırılınca, görevin tamamlandığı günden düşülür
    public static void RecordUncompletion(DateTime day) => Change(day, -1);

    private static void Change(DateTime day, int delta)
    {
        var map = Load();
        var key = Key(day);
        map.TryGetValue(key, out int n);
        map[key] = Math.Max(0, n + delta);
        Save(map);
    }

    public static int CountOn(DateTime day) => Load().TryGetValue(Key(day), out int n) ? n : 0;

    // Bugün dahil son "days" gün, eskiden yeniye
    public static IReadOnlyList<(DateTime Day, int Count)> LastDays(int days)
    {
        var map = Load();
        var list = new List<(DateTime, int)>(days);
        for (int i = days - 1; i >= 0; i--)
        {
            var d = DateTime.Today.AddDays(-i);
            list.Add((d, map.TryGetValue(Key(d), out int n) ? n : 0));
        }
        return list;
    }

    public static int SumSince(DateTime start)
    {
        var from = Key(start.Date);
        return Load().Where(kv => string.CompareOrdinal(kv.Key, from) >= 0).Sum(kv => kv.Value);
    }

    // İki tarih arası (ikisi de dahil)
    public static int SumBetween(DateTime start, DateTime end)
    {
        string from = Key(start.Date), to = Key(end.Date);
        return Load().Where(kv => string.CompareOrdinal(kv.Key, from) >= 0 && string.CompareOrdinal(kv.Key, to) <= 0)
                     .Sum(kv => kv.Value);
    }

    // Haftanın ilk günü (kültüre göre Pazartesi ya da Pazar)
    public static DateTime StartOfWeek(DateTime day, DayOfWeek first)
    {
        int diff = ((int)day.DayOfWeek - (int)first + 7) % 7;
        return day.Date.AddDays(-diff);
    }

    // En çok görev tamamlanan gün (son 400 gün içinde)
    public static (DateTime Day, int Count)? BestDay()
    {
        var best = Load().OrderByDescending(kv => kv.Value).ThenByDescending(kv => kv.Key).FirstOrDefault();
        if (best.Key is null || !DateTime.TryParse(best.Key, out var d))
            return null;
        return (d, best.Value);
    }

    public static int ActiveDays => Load().Count;
}
