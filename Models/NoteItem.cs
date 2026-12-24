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

    // Not blokları (JSON). Boşsa Content tek bir metin bloğu sayılır (eski notlar)
    public string BlocksJson { get; set; } = string.Empty;

    // Büyü Kitabı klasörü (0 = klasörsüz)
    public int FolderId { get; set; }

    public bool IsArchived { get; set; }

    // Sayfa (parşömen) arka planı ve yazı tipi
    public string PaperKey { get; set; } = string.Empty;
    public string FontKey { get; set; } = string.Empty;

    // Not hatırlatıcısı (tek seferlik)
    public DateTime? ReminderAt { get; set; }

    [Ignore, JsonIgnore]
    public bool HasUpcomingReminder => ReminderAt is DateTime r && r > DateTime.Now;

    private List<NoteBlock>? _blocksCache;
    private string? _blocksCacheKey;

    [Ignore, JsonIgnore]
    public List<NoteBlock> Blocks
    {
        get
        {
            if (_blocksCache == null || _blocksCacheKey != BlocksJson)
            {
                _blocksCache = NoteBlock.Parse(BlocksJson, Content);
                _blocksCacheKey = BlocksJson;
            }
            return _blocksCache;
        }
    }

    // Liste önizlemesi: ilk fotoğraf, ses kaydı, kontrol listesi ilerlemesi
    [Ignore, JsonIgnore]
    public string? FirstImagePath => Blocks.FirstOrDefault(b => b.Type == NoteBlock.ImageType && !string.IsNullOrEmpty(b.File)) is { } b
        ? Services.NoteMediaService.PathOf(b.File) : null;

    [Ignore, JsonIgnore]
    public bool HasImage => FirstImagePath != null;

    [Ignore, JsonIgnore]
    public bool HasAudio => Blocks.Any(b => b.Type == NoteBlock.AudioType);

    [Ignore, JsonIgnore]
    public string CheckProgress
    {
        get
        {
            var checks = Blocks.Where(b => b.Type == NoteBlock.CheckType).ToList();
            return checks.Count == 0 ? string.Empty : $"{checks.Count(c => c.Checked)}/{checks.Count}";
        }
    }

    [Ignore, JsonIgnore]
    public bool HasChecks => CheckProgress.Length > 0;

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
