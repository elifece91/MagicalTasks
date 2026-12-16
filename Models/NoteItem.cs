using System.Text.Json.Serialization;
using SQLite;

namespace ToDoListApp.Models;

public class NoteItem : ObservableModel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public int Sequence { get; set; }

    // Parşömen rengi (boş = varsayılan)
    public string ColorKey { get; set; } = string.Empty;

    [Ignore, JsonIgnore]
    public bool HasColor => !string.IsNullOrEmpty(ColorKey);

    [Ignore, JsonIgnore]
    public Color ColorStroke => NoteColors.Get(ColorKey).Stroke;

    [Ignore, JsonIgnore]
    public Color ColorTint => NoteColors.Get(ColorKey).Tint;

    // Sabitlenen notlar listenin en üstünde durur
    private bool _isPinned;
    public bool IsPinned
    {
        get => _isPinned;
        set => SetField(ref _isPinned, value);
    }
}
