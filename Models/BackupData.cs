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

    // Sürüm 2: Peri Tozu ve seri de yedeklenir (eski yedeklerde boş gelir)
    public ProgressData? Progress { get; set; }
}

public class ProgressData
{
    public int Mana { get; set; }
    public int Streak { get; set; }
    public string LastCompletionDay { get; set; } = string.Empty;
    public int TotalCompleted { get; set; }
}

// JSON dönüşümünü derleme anında hazırlar (Release modunda da güvenle çalışır)
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(BackupData))]
public partial class BackupJsonContext : JsonSerializerContext
{
}
