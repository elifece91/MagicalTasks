using ToDoListApp.Models;

namespace ToDoListApp.Services;

// Peri Ormanı: en yüce hâline ulaşan ağaç ormana taşınır, Yıldız Tohumu ile yeni bir tür dikilir
public static class ForestService
{
    public static TreeSpecies CurrentSpecies => TreeSpecies.Get(SettingsService.TreeSpecies);

    public static IReadOnlyList<ForestTree> Trees => SettingsService.Forest;

    // Ağaç son aşamaya ulaştıysa Yıldız Tohumu hazırdır
    // TEST modunda her an yeni ağaç dikilebilir (türleri incelemek için)
    public static bool StarSeedReady => AppConfig.UnlockAll || GardenService.NextStage is null;

    public static bool IsUnlocked(TreeSpecies s) => AppConfig.UnlockAll || s.Cost == 0 || SettingsService.UnlockedSpecies.Contains(s.Key);

    public enum PlantResult { Planted, NotReady, NotEnoughDust, NotInSeason }

    // Işıltılı ağaç şansı: 1/10 (test modunda incelemek için 1/3)
    public static int ShinyOdds => AppConfig.UnlockAll ? 3 : 10;
    public static bool CurrentShiny => SettingsService.TreeShiny;

    // Türün yıldızı: o türden ormana kaç ağaç taşındı (en fazla 5)
    public const int MaxStars = 5;
    public static int StarsFor(string key) => Math.Min(MaxStars, Trees.Count(t => t.Species == key));
    public static string StarsText(int stars) => new string('★', stars) + new string('☆', MaxStars - stars);

    // Bu ay dikilebilen mevsimlik tür
    public static TreeSpecies? SeasonalNow => TreeSpecies.All.FirstOrDefault(s => s.IsSeasonal && s.IsAvailable);
    public static int SeasonDaysLeft => DateTime.DaysInMonth(DateTime.Today.Year, DateTime.Today.Month) - DateTime.Today.Day + 1;

    public static PlantResult Plant(TreeSpecies species)
    {
        if (!StarSeedReady) return PlantResult.NotReady;
        if (!species.IsAvailable) return PlantResult.NotInSeason;

        if (!IsUnlocked(species))
        {
            if (!GamificationService.TrySpend(species.Cost)) return PlantResult.NotEnoughDust;
            var unlocked = SettingsService.UnlockedSpecies;
            unlocked.Add(species.Key);
            SettingsService.UnlockedSpecies = unlocked;
        }

        // Yalnızca tam büyümüş ağaç ormana taşınır (test modunda yarım ağaç sadece değiştirilir)
        if (GardenService.NextStage is null)
        {
            var forest = SettingsService.Forest;
            forest.Add(new ForestTree { Species = SettingsService.TreeSpecies, Completed = DateTime.Today.ToString("yyyy-MM-dd"), Shiny = SettingsService.TreeShiny });
            SettingsService.Forest = forest;
        }

        // Yeni ağaç sıfırdan büyür, canlılığı tam başlar
        SettingsService.TreeSpecies = species.Key;
        SettingsService.TreePoints = 0;
        SettingsService.TreePointsToday = 0;
        SettingsService.Vitality = VitalityService.Max;
        SettingsService.TreeShiny = Random.Shared.Next(ShinyOdds) == 0;

        GardenService.CheckAchievements();
        return PlantResult.Planted;
    }
}
