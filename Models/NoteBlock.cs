using System.Text.Json;

namespace ToDoListApp.Models;

// Notun bir parçası: metin, başlık, madde, kontrol maddesi, fotoğraf ya da ses kaydı
public sealed class NoteBlock
{
    public const string TextType = "text";
    public const string HeadingType = "heading";
    public const string BulletType = "bullet";
    public const string CheckType = "check";
    public const string ImageType = "image";
    public const string AudioType = "audio";

    public string Type { get; set; } = TextType;
    public string Text { get; set; } = string.Empty;
    public bool Checked { get; set; }

    // Fotoğraf / ses dosyasının adı (note_media klasöründe)
    public string File { get; set; } = string.Empty;
    public double Seconds { get; set; }
    public double Aspect { get; set; } = 1.33; // fotoğraf genişlik / yükseklik

    public bool IsTextual => Type is TextType or HeadingType or BulletType or CheckType;

    private static readonly JsonSerializerOptions Json = new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };

    public static List<NoteBlock> Parse(string? json, string fallbackText)
    {
        if (!string.IsNullOrWhiteSpace(json))
        {
            try
            {
                var list = JsonSerializer.Deserialize<List<NoteBlock>>(json);
                if (list is { Count: > 0 }) return list;
            }
            catch { }
        }
        // Eski düz metin notlar tek bir metin bloğuna dönüşür
        return [new NoteBlock { Type = TextType, Text = fallbackText ?? string.Empty }];
    }

    public static string Serialize(IEnumerable<NoteBlock> blocks) => JsonSerializer.Serialize(blocks, Json);

    // Arama, önizleme ve yedek için düz metin karşılığı
    public static string ToPlainText(IEnumerable<NoteBlock> blocks) => string.Join("\n", blocks
        .Where(b => b.IsTextual && !string.IsNullOrWhiteSpace(b.Text))
        .Select(b => b.Type switch
        {
            BulletType => "• " + b.Text,
            CheckType => (b.Checked ? "☑ " : "☐ ") + b.Text,
            _ => b.Text,
        }));
}
