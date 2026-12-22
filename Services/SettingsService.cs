using System.Text.Json;

namespace ToDoListApp.Services;

// Kullanıcı ayarları ve küçük bilgiler telefonda (Preferences) saklanır.
public static class SettingsService
{
    public static bool SoundEffectsEnabled
    {
        get => Preferences.Default.Get(nameof(SoundEffectsEnabled), true);
        set => Preferences.Default.Set(nameof(SoundEffectsEnabled), value);
    }

    public static bool AmbientEnabled
    {
        get => Preferences.Default.Get(nameof(AmbientEnabled), false);
        set => Preferences.Default.Set(nameof(AmbientEnabled), value);
    }

    public static bool DailyReminderEnabled
    {
        get => Preferences.Default.Get(nameof(DailyReminderEnabled), false);
        set => Preferences.Default.Set(nameof(DailyReminderEnabled), value);
    }

    // Varsayılan hatırlatma saati: 09:00
    public static TimeSpan DailyReminderTime
    {
        get => TimeSpan.FromTicks(Preferences.Default.Get(nameof(DailyReminderTime), TimeSpan.FromHours(9).Ticks));
        set => Preferences.Default.Set(nameof(DailyReminderTime), value.Ticks);
    }

    // Veri düzeni sürümü (güncellemelerde tek seferlik dönüşümler için)
    public static int DataVersion
    {
        get => Preferences.Default.Get(nameof(DataVersion), 1);
        set => Preferences.Default.Set(nameof(DataVersion), value);
    }

    // Görev listelerinde tamamlananları gizle
    public static bool HideCompleted
    {
        get => Preferences.Default.Get(nameof(HideCompleted), false);
        set => Preferences.Default.Set(nameof(HideCompleted), value);
    }

    // Seçili büyülü tema (ThemeService.Themes içindeki Key)
    public static string ThemeKey
    {
        get => Preferences.Default.Get(nameof(ThemeKey), "fairy");
        set => Preferences.Default.Set(nameof(ThemeKey), value);
    }

    // Oyuncunun peri adı (tanıtımda Lumi sorar)
    public static string PlayerName
    {
        get => Preferences.Default.Get(nameof(PlayerName), string.Empty);
        set => Preferences.Default.Set(nameof(PlayerName), (value ?? string.Empty).Trim());
    }

    // Peri sana adınla seslenir; ad girilmediyse "küçük peri"
    public static string DisplayName => string.IsNullOrWhiteSpace(PlayerName) ? Resources.Strings.AppStrings.DefaultPlayerName : PlayerName;

    // Tanıtımı eski sürümde görmüş kullanıcılara adları bir kez sorulur
    public static bool NameAsked
    {
        get => Preferences.Default.Get(nameof(NameAsked), false);
        set => Preferences.Default.Set(nameof(NameAsked), value);
    }

    public static bool OnboardingDone
    {
        get => Preferences.Default.Get(nameof(OnboardingDone), false);
        set => Preferences.Default.Set(nameof(OnboardingDone), value);
    }

    // Kullanıcının oluşturduğu klasörler (içinde görev olmasa bile kaybolmasın diye)
    public static List<string> Folders
    {
        get
        {
            var json = Preferences.Default.Get(nameof(Folders), string.Empty);
            if (string.IsNullOrEmpty(json))
                return new List<string>();
            try
            {
                return JsonSerializer.Deserialize<List<string>>(json) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }
        set => Preferences.Default.Set(nameof(Folders), JsonSerializer.Serialize(value));
    }

    // --- Mana & Seri ---
    // --- Peri Bahçesi ---
    public static int BestStreak
    {
        get => Preferences.Default.Get(nameof(BestStreak), 0);
        set => Preferences.Default.Set(nameof(BestStreak), value);
    }

    public static int PerfectDays
    {
        get => Preferences.Default.Get(nameof(PerfectDays), 0);
        set => Preferences.Default.Set(nameof(PerfectDays), value);
    }

    public static string LastPerfectDay
    {
        get => Preferences.Default.Get(nameof(LastPerfectDay), string.Empty);
        set => Preferences.Default.Set(nameof(LastPerfectDay), value);
    }

    public static int NotesCreated
    {
        get => Preferences.Default.Get(nameof(NotesCreated), 0);
        set => Preferences.Default.Set(nameof(NotesCreated), value);
    }

    // Peri Tozu ile açılan temalar (virgülle ayrılmış anahtarlar)
    public static List<string> UnlockedThemes
    {
        get => Split(Preferences.Default.Get(nameof(UnlockedThemes), string.Empty));
        set => Preferences.Default.Set(nameof(UnlockedThemes), string.Join(",", value));
    }

    // Ağacın canlılığı (VitalityService yönetir)
    public static int Vitality
    {
        get => Preferences.Default.Get(nameof(Vitality), 100);
        set => Preferences.Default.Set(nameof(Vitality), value);
    }

    public static string VitalityCheckedThrough
    {
        get => Preferences.Default.Get(nameof(VitalityCheckedThrough), string.Empty);
        set => Preferences.Default.Set(nameof(VitalityCheckedThrough), value);
    }

    public static bool VacationMode
    {
        get => Preferences.Default.Get(nameof(VacationMode), false);
        set => Preferences.Default.Set(nameof(VacationMode), value);
    }

    // Gün gün tamamlanan görev sayısı (StatsService yönetir)
    public static string CompletionHistory
    {
        get => Preferences.Default.Get(nameof(CompletionHistory), string.Empty);
        set => Preferences.Default.Set(nameof(CompletionHistory), value);
    }

    // Kazanılmış başarımlar
    public static List<string> Achievements
    {
        get => Split(Preferences.Default.Get(nameof(Achievements), string.Empty));
        set => Preferences.Default.Set(nameof(Achievements), string.Join(",", value));
    }

    private static List<string> Split(string raw) =>
        raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct().ToList();

    public static int Mana
    {
        get => Preferences.Default.Get(nameof(Mana), 0);
        set => Preferences.Default.Set(nameof(Mana), value);
    }

    public static int Streak
    {
        get => Preferences.Default.Get(nameof(Streak), 0);
        set => Preferences.Default.Set(nameof(Streak), value);
    }

    // Son görev tamamlanan gün (yyyy-MM-dd)
    public static string LastCompletionDay
    {
        get => Preferences.Default.Get(nameof(LastCompletionDay), string.Empty);
        set => Preferences.Default.Set(nameof(LastCompletionDay), value);
    }

    public static int TotalCompleted
    {
        get => Preferences.Default.Get(nameof(TotalCompleted), 0);
        set => Preferences.Default.Set(nameof(TotalCompleted), value);
    }

    // Puanlama isteğinin gösterildiği son tamamlanan-görev sayısı (0 = hiç gösterilmedi)
    public static int ReviewAskedAt
    {
        get => Preferences.Default.Get(nameof(ReviewAskedAt), 0);
        set => Preferences.Default.Set(nameof(ReviewAskedAt), value);
    }

    public static bool ReviewDone
    {
        get => Preferences.Default.Get(nameof(ReviewDone), false);
        set => Preferences.Default.Set(nameof(ReviewDone), value);
    }

    // --- Seri kurtarma (StreakRescueService yönetir) ---
    // Bugün görev yapılıp seri 1'e düştüyse eski seri burada saklanır, kurtarılabilsin diye
    public static int RescuableStreak
    {
        get => Preferences.Default.Get(nameof(RescuableStreak), 0);
        set => Preferences.Default.Set(nameof(RescuableStreak), value);
    }

    public static string RescuableDay
    {
        get => Preferences.Default.Get(nameof(RescuableDay), string.Empty);
        set => Preferences.Default.Set(nameof(RescuableDay), value);
    }

    // Kullanıcı "vazgeç" dediyse o gün bir daha sorulmaz
    public static string RescueDeclinedDay
    {
        get => Preferences.Default.Get(nameof(RescueDeclinedDay), string.Empty);
        set => Preferences.Default.Set(nameof(RescueDeclinedDay), value);
    }

    public static string RescueMonth
    {
        get => Preferences.Default.Get(nameof(RescueMonth), string.Empty);
        set => Preferences.Default.Set(nameof(RescueMonth), value);
    }

    public static int RescueCount
    {
        get => Preferences.Default.Get(nameof(RescueCount), 0);
        set => Preferences.Default.Set(nameof(RescueCount), value);
    }

    // --- Ödüllü reklam günlük sınırı (AdService yönetir) ---
    public static string AdRewardDay
    {
        get => Preferences.Default.Get(nameof(AdRewardDay), string.Empty);
        set => Preferences.Default.Set(nameof(AdRewardDay), value);
    }

    public static int AdRewardCount
    {
        get => Preferences.Default.Get(nameof(AdRewardCount), 0);
        set => Preferences.Default.Set(nameof(AdRewardCount), value);
    }

    // --- Günlük ödüller (RewardService yönetir) ---
    public static string ChestDay
    {
        get => Preferences.Default.Get(nameof(ChestDay), string.Empty);
        set => Preferences.Default.Set(nameof(ChestDay), value);
    }

    public static string ExtraChestDay
    {
        get => Preferences.Default.Get(nameof(ExtraChestDay), string.Empty);
        set => Preferences.Default.Set(nameof(ExtraChestDay), value);
    }

    public static int LastChestReward
    {
        get => Preferences.Default.Get(nameof(LastChestReward), 0);
        set => Preferences.Default.Set(nameof(LastChestReward), value);
    }

    public static string FirstBonusDay
    {
        get => Preferences.Default.Get(nameof(FirstBonusDay), string.Empty);
        set => Preferences.Default.Set(nameof(FirstBonusDay), value);
    }

    public static string FirstBonusClosedDay
    {
        get => Preferences.Default.Get(nameof(FirstBonusClosedDay), string.Empty);
        set => Preferences.Default.Set(nameof(FirstBonusClosedDay), value);
    }

    public static string FreeWaterDay
    {
        get => Preferences.Default.Get(nameof(FreeWaterDay), string.Empty);
        set => Preferences.Default.Set(nameof(FreeWaterDay), value);
    }

    // --- Peri Ormanı (ForestService yönetir) ---
    // Şu anki ağaç ışıltılı (nadir altın) mı
    public static bool TreeShiny
    {
        get => Preferences.Default.Get(nameof(TreeShiny), false);
        set => Preferences.Default.Set(nameof(TreeShiny), value);
    }

    public static string TreeSpecies
    {
        get => Preferences.Default.Get(nameof(TreeSpecies), "light");
        set => Preferences.Default.Set(nameof(TreeSpecies), value);
    }

    public static List<Models.ForestTree> Forest
    {
        get
        {
            var raw = Preferences.Default.Get(nameof(Forest), string.Empty);
            if (string.IsNullOrEmpty(raw)) return new();
            try { return JsonSerializer.Deserialize<List<Models.ForestTree>>(raw) ?? new(); }
            catch { return new(); }
        }
        set => Preferences.Default.Set(nameof(Forest), JsonSerializer.Serialize(value));
    }

    public static HashSet<string> UnlockedSpecies
    {
        get => Preferences.Default.Get(nameof(UnlockedSpecies), "light")
            .Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
        set => Preferences.Default.Set(nameof(UnlockedSpecies), string.Join(",", value));
    }

    // --- Reklamla tema denemesi (ThemeService yönetir) ---
    public static string TrialThemeKey
    {
        get => Preferences.Default.Get(nameof(TrialThemeKey), string.Empty);
        set => Preferences.Default.Set(nameof(TrialThemeKey), value);
    }

    public static long TrialThemeUntil
    {
        get => Preferences.Default.Get(nameof(TrialThemeUntil), 0L);
        set => Preferences.Default.Set(nameof(TrialThemeUntil), value);
    }

    // --- Ekonomi ve büyüme (3. tur) ---
    public static string PaidTasksDay
    {
        get => Preferences.Default.Get(nameof(PaidTasksDay), string.Empty);
        set => Preferences.Default.Set(nameof(PaidTasksDay), value);
    }

    public static int PaidTasksToday
    {
        get => Preferences.Default.Get(nameof(PaidTasksToday), 0);
        set => Preferences.Default.Set(nameof(PaidTasksToday), value);
    }

    // Şu anki ağacın büyüme puanı (günde en fazla 3)
    public static int TreePoints
    {
        get => Preferences.Default.Get(nameof(TreePoints), 0);
        set => Preferences.Default.Set(nameof(TreePoints), value);
    }

    public static string TreePointsDay
    {
        get => Preferences.Default.Get(nameof(TreePointsDay), string.Empty);
        set => Preferences.Default.Set(nameof(TreePointsDay), value);
    }

    public static int TreePointsToday
    {
        get => Preferences.Default.Get(nameof(TreePointsToday), 0);
        set => Preferences.Default.Set(nameof(TreePointsToday), value);
    }

    // Kış uykusundaki günler (virgüllü yyyy-MM-dd)
    public static string RestDays
    {
        get => Preferences.Default.Get(nameof(RestDays), string.Empty);
        set => Preferences.Default.Set(nameof(RestDays), value);
    }

    public static string RestMonth
    {
        get => Preferences.Default.Get(nameof(RestMonth), string.Empty);
        set => Preferences.Default.Set(nameof(RestMonth), value);
    }

    public static int RestCount
    {
        get => Preferences.Default.Get(nameof(RestCount), 0);
        set => Preferences.Default.Set(nameof(RestCount), value);
    }

    // --- Ortam sesi ---
    public static string AmbientSound
    {
        get => Preferences.Default.Get(nameof(AmbientSound), "stream");
        set => Preferences.Default.Set(nameof(AmbientSound), value);
    }

    public static double AmbientVolume
    {
        get => Preferences.Default.Get(nameof(AmbientVolume), 0.45);
        set => Preferences.Default.Set(nameof(AmbientVolume), value);
    }
}
