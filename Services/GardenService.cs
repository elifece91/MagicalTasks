using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Büyülü ağacın bir büyüme aşaması: MinTasks tamamlanan görevle ulaşılır
public sealed record GardenStage(int Level, int MinTasks, string NameEn, string NameTr, string DescEn, string DescTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    public string Description => AppStrings.IsTurkish ? DescTr : DescEn;
}

// Başarımın koşulunu kontrol etmek için gereken sayılar
public sealed record GardenStats(int TotalCompleted, int BestStreak, int PerfectDays, int NotesCreated, int ThemesBought, int ForestTrees);

public sealed record Achievement(string Id, string Icon, string TitleEn, string TitleTr, string DescEn, string DescTr,
    int Reward, Func<GardenStats, bool> IsMet)
{
    public string Title => AppStrings.IsTurkish ? TitleTr : TitleEn;
    public string Description => AppStrings.IsTurkish ? DescTr : DescEn;
}

// Peri Bahçesi: ağacın büyümesi, başarımlar ve tema dükkânı
public static class GardenService
{
    public static IReadOnlyList<GardenStage> Stages { get; } =
    [
        new(0, 0,   "Magic Seed",          "Büyülü Tohum",       "A tiny seed glows in the soil. Complete tasks to wake it up.", "Toprakta minik bir tohum parlıyor. Görev tamamladıkça uyanacak."),
        new(1, 3,   "Sprout",              "Filiz",              "Two little leaves reach for the moonlight.", "İki küçük yaprak ay ışığına uzanıyor."),
        new(2, 10,  "Young Sapling",       "Genç Fidan",         "Your sapling grows stronger with every task.", "Fidanın her görevle biraz daha güçleniyor."),
        new(3, 25,  "Budding Tree",        "Tomurcuklu Ağaç",    "Glowing buds appear on the branches.", "Dallarda ışıldayan tomurcuklar belirdi."),
        new(4, 50,  "Blossom Tree",        "Çiçekli Ağaç",       "Magical flowers bloom and fireflies gather.", "Büyülü çiçekler açtı, ateşböcekleri toplanıyor."),
        new(5, 100, "Fairy Tree",          "Peri Ağacı",         "A fairy has made your tree her home!", "Bir peri ağacını kendine yuva yaptı!"),
        new(6, 250, "Ancient Tree of Light", "Kadim Işık Ağacı", "A legendary tree that lights up the whole realm.", "Tüm diyarı aydınlatan efsanevi bir ağaç."),
    ];

    public static IReadOnlyList<Achievement> Achievements { get; } =
    [
        new("first_task", Icons.Check,  "First Spell",        "İlk Büyü",           "Complete your first task", "İlk görevini tamamla", 10, s => s.TotalCompleted >= 1),
        new("tasks_10",   Icons.Sparkle,"Apprentice",         "Çırak Büyücü",       "Complete 10 tasks", "10 görev tamamla", 15, s => s.TotalCompleted >= 10),
        new("tasks_50",   Icons.Book,   "Spellcaster",        "Büyü Ustası",        "Complete 50 tasks", "50 görev tamamla", 30, s => s.TotalCompleted >= 50),
        new("tasks_100",  Icons.Castle, "Archmage",           "Baş Büyücü",         "Complete 100 tasks", "100 görev tamamla", 50, s => s.TotalCompleted >= 100),
        new("tasks_250",  Icons.Diamond,"Legend of the Realm","Diyarın Efsanesi",   "Complete 250 tasks", "250 görev tamamla", 100, s => s.TotalCompleted >= 250),
        new("streak_3",   Icons.Fire,   "Warm Embers",        "Sıcak Közler",       "Reach a 3-day streak", "3 günlük seriye ulaş", 15, s => s.BestStreak >= 3),
        new("streak_7",   Icons.Fire,   "Week of Wonders",    "Mucizeler Haftası",  "Reach a 7-day streak", "7 günlük seriye ulaş", 35, s => s.BestStreak >= 7),
        new("streak_30",  Icons.Fire,   "Eternal Flame",      "Sönmeyen Alev",      "Reach a 30-day streak", "30 günlük seriye ulaş", 100, s => s.BestStreak >= 30),
        new("perfect_1",  Icons.Sun,    "Perfect Day",        "Kusursuz Gün",       "Finish all of a day's tasks", "Bir günün tüm görevlerini bitir", 10, s => s.PerfectDays >= 1),
        new("perfect_7",  Icons.Stars,  "Seven Perfect Days", "Yedi Kusursuz Gün",  "Have 7 perfect days", "7 kusursuz gün yaşa", 40, s => s.PerfectDays >= 7),
        new("note_1",     Icons.Scroll, "First Scroll",       "İlk Parşömen",       "Write your first note", "İlk notunu yaz", 10, s => s.NotesCreated >= 1),
        new("note_10",    Icons.Book,   "Keeper of Secrets",  "Sırların Bekçisi",   "Write 10 notes", "10 not yaz", 25, s => s.NotesCreated >= 10),
        new("theme_1",    Icons.Palette,"New Colours",        "Yeni Renkler",       "Unlock a theme in the shop", "Dükkândan bir tema aç", 10, s => s.ThemesBought >= 1),
        new("forest_1",   Icons.Spa,    "Forest Keeper",      "Orman Bekçisi",      "Move your first tree to the Fairy Forest", "İlk ağacını Peri Ormanı'na taşı", 75, s => s.ForestTrees >= 1),
        new("forest_3",   Icons.Spa,    "Grove of Wonders",   "Mucize Korusu",      "Grow 3 trees in the Fairy Forest", "Peri Ormanı'nda 3 ağaç yetiştir", 150, s => s.ForestTrees >= 3),
    ];

    // Ekranda gösterilmeyi bekleyen yeni başarımlar (bildirimi o an açık olan sayfa gösterir)
    private static readonly Queue<Achievement> _pending = new();
    public static event Action? AchievementUnlocked;

    public static Achievement? TakePending() => _pending.Count > 0 ? _pending.Dequeue() : null;

    // --- Büyüme ---
    // Ağaç görev sayısıyla değil emek verilen günlerle büyür: her görev 1 puan, ama günde en fazla 3 puan.
    public const int PointsPerDay = 3;
    // Flora yanındaysa ağaç günde bir büyü fazla büyür
    public static int DailyCap => PointsPerDay + FairyService.GrowthBonus;

    // Aşamaların ağacın toplam hedefine oranı (tohum, filiz, fidan, tomurcuk, çiçek, peri, kadim)
    private static readonly double[] StageFractions = [0, 0.05, 0.15, 0.30, 0.50, 0.75, 1.0];

    // Her ağacın tam büyümesi için gereken gün: ilki 1 hafta, sonrakiler giderek uzar
    private static readonly int[] DaysPerTree = [7, 10, 14, 21, 30];

    public static int TreeIndex => SettingsService.Forest.Count;
    public static int TreeDays => DaysPerTree[Math.Min(TreeIndex, DaysPerTree.Length - 1)];
    public static int TreeGoal => TreeDays * PointsPerDay;

    public static int Growth => Math.Min(SettingsService.TreePoints, TreeGoal);

    public static int StageMin(GardenStage s) => (int)Math.Round(StageFractions[s.Level] * TreeGoal);

    // Görev tamamlanınca: derin uykudaki ağaç büyümez (önce uyandırılmalı), günde en fazla 3 puan
    public static void OnTaskCompleted(bool wasDormant)
    {
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        if (SettingsService.TreePointsDay != today)
        {
            SettingsService.TreePointsDay = today;
            SettingsService.TreePointsToday = 0;
        }
        if (wasDormant || SettingsService.TreePointsToday >= DailyCap) return;
        SettingsService.TreePointsToday += 1;
        SettingsService.TreePoints += 1;
    }

    public static void OnTaskUncompleted()
    {
        if (SettingsService.TreePointsDay != DateTime.Today.ToString("yyyy-MM-dd") || SettingsService.TreePointsToday <= 0) return;
        SettingsService.TreePointsToday -= 1;
        SettingsService.TreePoints = Math.Max(0, SettingsService.TreePoints - 1);
    }

    // Bugün ağaç için kaç puan daha kazanılabilir
    public static int PointsLeftToday =>
        SettingsService.TreePointsDay == DateTime.Today.ToString("yyyy-MM-dd")
            ? Math.Max(0, DailyCap - SettingsService.TreePointsToday)
            : DailyCap;

    // Aşama adı: son aşamada ağacın türüne özgü efsanevi ad
    public static string StageNameFor(GardenStage stage) =>
        stage.Level == Stages.Count - 1 ? ForestService.CurrentSpecies.AncientName : stage.Name;

    public static GardenStage CurrentStage => Stages.Last(s => Growth >= StageMin(s));

    public static GardenStage? NextStage => Stages.FirstOrDefault(s => StageMin(s) > Growth);

    public static int PointsToNext => NextStage is { } n ? StageMin(n) - Growth : 0;
    public static int PointsToMax => Math.Max(0, TreeGoal - Growth);

    // Tam büyümeye kalan en az gün (günde 3 puanla)
    public static int DaysToMax => (int)Math.Ceiling(PointsToMax / (double)DailyCap);

    // Mevcut aşamadan bir sonrakine ne kadar ilerlendi (0..1)
    public static double StageProgress
    {
        get
        {
            var next = NextStage;
            if (next is null) return 1;
            var cur = CurrentStage;
            return (double)(Growth - StageMin(cur)) / Math.Max(1, StageMin(next) - StageMin(cur));
        }
    }

    // Çizim için sürekli büyüme değeri: 2.5 = 2. aşama ile 3. aşamanın ortası
    public static double GrowthValue => CurrentStage.Level + (NextStage is null ? 0 : StageProgress);

    // --- Başarımlar ---
    public static GardenStats Stats => new(
        SettingsService.TotalCompleted, SettingsService.BestStreak, SettingsService.PerfectDays,
        SettingsService.NotesCreated, SettingsService.UnlockedThemes.Count, SettingsService.Forest.Count);

    public static bool IsEarned(Achievement a) => SettingsService.Achievements.Contains(a.Id);

    // Yeni karşılanan başarımları kaydeder, ödüllerini verir ve bildirim kuyruğuna ekler
    public static void CheckAchievements()
    {
        var stats = Stats;
        var earned = SettingsService.Achievements;
        var fresh = Achievements.Where(a => !earned.Contains(a.Id) && a.IsMet(stats)).ToList();
        if (fresh.Count == 0)
            return;

        foreach (var a in fresh)
        {
            earned.Add(a.Id);
            GamificationService.Grant(a.Reward);
            _pending.Enqueue(a);
        }
        SettingsService.Achievements = earned;
        AchievementUnlocked?.Invoke();
    }

    // Bugünün tüm görevleri bitince bir kez sayılır
    public static void RegisterPerfectDay()
    {
        var today = DateTime.Today.ToString("yyyy-MM-dd");
        if (SettingsService.LastPerfectDay == today)
            return;
        SettingsService.LastPerfectDay = today;
        SettingsService.PerfectDays += 1;
        RankService.OnPerfectDay();
        CheckAchievements();
    }

    public static void RegisterNoteCreated()
    {
        SettingsService.NotesCreated += 1;
        CheckAchievements();
    }

    // --- Dükkân ---
    public static bool IsOwned(MagicTheme theme) =>
        AppConfig.UnlockAll || theme.Cost == 0 || theme.Key == SettingsService.ThemeKey || SettingsService.UnlockedThemes.Contains(theme.Key);

    public static bool TryBuy(MagicTheme theme)
    {
        if (IsOwned(theme))
            return true;
        if (!GamificationService.TrySpend(theme.Cost))
            return false;

        var owned = SettingsService.UnlockedThemes;
        owned.Add(theme.Key);
        SettingsService.UnlockedThemes = owned;
        CheckAchievements();
        return true;
    }

    // Temaya dokunulunca: sahipse seç, değilse satın almayı öner. Hem Ayarlar hem Bahçe kullanır.
    public static async Task PickThemeAsync(MagicTheme theme)
    {
        var page = Shell.Current?.CurrentPage;
        if (page is null)
            return;

        if (!IsOwned(theme))
        {
            bool afford = GamificationService.Mana >= theme.Cost;
            bool isTrial = ThemeService.Trial?.Key == theme.Key;
            bool canTry = !isTrial && AdService.CanShowRewarded;

            // Satın al ya da reklam izleyip 24 saat dene
            var buyText = afford
                ? string.Format(AppStrings.ShopBuyFormat, theme.Cost)
                : string.Format(AppStrings.ShopNeedFormat, theme.Cost - GamificationService.Mana);
            var options = new List<string> { buyText };
            if (canTry) options.Add(AppStrings.ShopTrial);

            var choice = await page.DisplayActionSheetAsync(theme.Name, AppStrings.Cancel, null, options.ToArray());
            if (choice == AppStrings.ShopTrial)
            {
                if (await AdService.ShowRewardedAsync(AdService.PlacementThemeTrial))
                {
                    AudioService.PlayComplete();
                    ThemeService.StartTrial(theme);
                }
                return;
            }
            if (choice != buyText)
                return;
            if (!afford)
            {
                await page.DisplayAlertAsync(theme.Name,
                    string.Format(AppStrings.ShopNotEnoughFormat, theme.Cost, theme.Cost - GamificationService.Mana),
                    AppStrings.Ok);
                return;
            }
            if (!TryBuy(theme))
                return;
            AudioService.PlayComplete();
        }

        ThemeService.Select(theme);
    }
}
