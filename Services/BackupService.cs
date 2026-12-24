using System.Text.Json;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Görev ve notları bir JSON dosyasına yedekler / geri yükler
public class BackupService
{
    private readonly DatabaseService _databaseService;

    public BackupService(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    // Yedek dosyası oluşturup paylaşım ekranını açar (Drive'a, e-postaya, dosyalara kaydedilebilir)
    public async Task ExportAsync()
    {
        var data = new BackupData
        {
            ExportedAt = DateTime.Now,
            Tasks = await _databaseService.GetTasksAsync(),
            Notes = await _databaseService.GetNotesAsync(),
            Folders = SettingsService.Folders,
            NoteFolders = await _databaseService.GetNoteFoldersAsync(),
            Progress = new ProgressData
            {
                Mana = SettingsService.Mana,
                Streak = SettingsService.Streak,
                LastCompletionDay = SettingsService.LastCompletionDay,
                TotalCompleted = SettingsService.TotalCompleted,
                BestStreak = SettingsService.BestStreak,
                PerfectDays = SettingsService.PerfectDays,
                NotesCreated = SettingsService.NotesCreated,
                UnlockedThemes = SettingsService.UnlockedThemes,
                Achievements = SettingsService.Achievements,
                CompletionHistory = SettingsService.CompletionHistory,
                Vitality = SettingsService.Vitality,
                VitalityCheckedThrough = SettingsService.VitalityCheckedThrough,
                VacationMode = SettingsService.VacationMode,
                TreeSpecies = SettingsService.TreeSpecies,
                TreePoints = SettingsService.TreePoints,
                Forest = SettingsService.Forest,
                UnlockedSpecies = SettingsService.UnlockedSpecies.ToList(),
                OwnedDecor = DecorationService.OwnedRaw,
                HiddenDecor = DecorationService.HiddenRaw,
                ThemeKey = SettingsService.ThemeKey
            }
        };

        var fileName = $"MagicalTasks-backup-{DateTime.Now:yyyy-MM-dd}.json";
        var path = Path.Combine(FileSystem.CacheDirectory, fileName);

        await using (var stream = File.Create(path))
        {
            await JsonSerializer.SerializeAsync(stream, data, BackupJsonContext.Default.BackupData);
        }

        await Share.Default.RequestAsync(new ShareFileRequest
        {
            Title = AppStrings.ExportShareTitle,
            File = new ShareFile(path, "application/json")
        });
    }

    // Kullanıcının seçtiği yedek dosyasını okur. Okuyamazsa null döner.
    public async Task<BackupData?> PickBackupAsync()
    {
        var jsonType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
        {
            { DevicePlatform.Android, new[] { "application/json", "application/octet-stream", "text/plain" } },
            { DevicePlatform.iOS, new[] { "public.json", "public.text" } },
            { DevicePlatform.MacCatalyst, new[] { "public.json", "public.text" } },
            { DevicePlatform.WinUI, new[] { ".json" } },
        });

        var file = await FilePicker.Default.PickAsync(new PickOptions { FileTypes = jsonType });
        if (file == null)
            return null; // Kullanıcı vazgeçti

        try
        {
            await using var stream = await file.OpenReadAsync();
            var data = await JsonSerializer.DeserializeAsync(stream, BackupJsonContext.Default.BackupData);
            if (data == null || data.Version < 1)
                throw new InvalidDataException();
            return data;
        }
        catch
        {
            throw new InvalidDataException(AppStrings.ImportFailed);
        }
    }

    public async Task RestoreAsync(BackupData data)
    {
        await _databaseService.ReplaceAllAsync(data.Tasks, data.Notes, data.NoteFolders);
        SettingsService.Folders = data.Folders
            .Where(f => !string.IsNullOrWhiteSpace(f) && f != CategoryChip.AllKey)
            .Distinct()
            .ToList();

        if (data.Progress is { } p)
        {
            SettingsService.Mana = p.Mana;
            SettingsService.Streak = p.Streak;
            SettingsService.LastCompletionDay = p.LastCompletionDay;
            SettingsService.TotalCompleted = p.TotalCompleted;
            SettingsService.BestStreak = Math.Max(p.BestStreak, p.Streak);
            SettingsService.PerfectDays = p.PerfectDays;
            SettingsService.NotesCreated = Math.Max(p.NotesCreated, data.Notes.Count);
            SettingsService.UnlockedThemes = p.UnlockedThemes ?? new();
            SettingsService.Achievements = p.Achievements ?? new();
            SettingsService.CompletionHistory = p.CompletionHistory ?? string.Empty;
            SettingsService.Vitality = Math.Clamp(p.Vitality, 0, VitalityService.Max);
            SettingsService.VitalityCheckedThrough = p.VitalityCheckedThrough ?? string.Empty;
            SettingsService.VacationMode = p.VacationMode;
            SettingsService.TreeSpecies = TreeSpecies.Get(p.TreeSpecies).Key;
            SettingsService.TreePoints = Math.Max(0, p.TreePoints);
            SettingsService.Forest = p.Forest ?? new();
            SettingsService.UnlockedSpecies = (p.UnlockedSpecies ?? new()).Append("light").ToHashSet();
            DecorationService.OwnedRaw = p.OwnedDecor;
            DecorationService.HiddenRaw = p.HiddenDecor;
            if (ThemeService.Themes.FirstOrDefault(t => t.Key == p.ThemeKey) is { } theme && GardenService.IsOwned(theme))
                ThemeService.Select(theme);
        }

        await ReminderService.RescheduleAllAsync(data.Tasks, data.Notes);
    }
}
