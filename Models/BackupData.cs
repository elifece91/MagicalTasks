using System.Text.Json.Serialization;

namespace ToDoListApp.Models;

// Yedek dosyasının (JSON) içeriği
public class BackupData
{
    public int Version { get; set; } = 1;
    public DateTime ExportedAt { get; set; } = DateTime.Now;
    public List<TodoItem> Tasks { get; set; } = new();
    public List<NoteItem> Notes { get; set; } = new();
    public List<string> Folders { get; set; } = new();
}

// JSON dönüşümünü derleme anında hazırlar (Release modunda da güvenle çalışır)
[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(BackupData))]
public partial class BackupJsonContext : JsonSerializerContext
{
}
