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

    public enum PlantResult { Planted, NotReady, NotEnoughDust }

    public static PlantResult Plant(TreeSpecies species)
    {
        if (!StarSeedReady) return PlantResult.NotReady;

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
            forest.Add(new ForestTree { Species = SettingsService.TreeSpecies, Completed = DateTime.Today.ToString("yyyy-MM-dd") });
            SettingsService.Forest = forest;
        }

        // Yeni ağaç sıfırdan büyür, canlılığı tam başlar
        SettingsService.TreeSpecies = species.Key;
        SettingsService.TreePoints = 0;
        SettingsService.TreePointsToday = 0;
        SettingsService.Vitality = VitalityService.Max;

        GardenService.CheckAchievements();
        return PlantResult.Planted;
    }
}
