using System.Text.Json.Serialization;

namespace ToDoListApp.Models;

// Yedek dosyasının (JSON) içeriği
public class BackupData
{
    public const int CurrentVersion = 2;

    public int Version { get; set; } = CurrentVersion;
    public DateTime ExportedAt { get; set; } = DateTime.Now;
    public List<TodoItem> Tasks { get; set; } = new();
    public List<NoteItem> Notes { get; set; } = new();
    public List<string> Folders { get; set; } = new();
    // Büyü Kitabı klasörleri (eski yedeklerde yok)
    public List<NoteFolder>? NoteFolders { get; set; }

    // Sürüm 2: Peri Tozu ve seri de yedeklenir (eski yedeklerde boş gelir)
    public ProgressData? Progress { get; set; }
}

public class ProgressData
{
    public int Mana { get; set; }
    public int Streak { get; set; }
    public string LastCompletionDay { get; set; } = string.Empty;
    public int TotalCompleted { get; set; }
    public int BestStreak { get; set; }
    public int PerfectDays { get; set; }
    public int NotesCreated { get; set; }
    public List<string> UnlockedThemes { get; set; } = new();
    public List<string> Achievements { get; set; } = new();
    public string ThemeKey { get; set; } = string.Empty;
    public string CompletionHistory { get; set; } = string.Empty;
    public int Vitality { get; set; } = 100;
    public string VitalityCheckedThrough { get; set; } = string.Empty;
    public bool VacationMode { get; set; }
    public string TreeSpecies { get; set; } = "light";
    public int TreePoints { get; set; }
    public List<ForestTree> Forest { get; set; } = new();
    public List<string> UnlockedSpecies { get; set; } = new();
    public string OwnedDecor { get; set; } = string.Empty;
    public string HiddenDecor { get; set; } = string.Empty;
}

// JSON dönüşümünü derleme anında hazırlar (Release modunda da güvenle çalışır)
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(BackupData))]
public partial class BackupJsonContext : JsonSerializerContext
{
}
