namespace ToDoListApp.Models;

// Bir görevin içindeki küçük adım (ör. "Malzemeleri topla")
public class SubtaskItem : ObservableModel
{
    private string _text = string.Empty;
    public string Text
    {
        get => _text;
        set => SetField(ref _text, value);
    }

    private bool _isDone;
    public bool IsDone
    {
        get => _isDone;
        set => SetField(ref _isDone, value);
    }

    // Veritabanında tek metin olarak saklanır: her satır "x metin" (bitti) ya da "- metin"
    public static string Encode(IEnumerable<SubtaskItem> items) =>
        string.Join("\n", items.Where(i => !string.IsNullOrWhiteSpace(i.Text))
            .Select(i => (i.IsDone ? "x " : "- ") + i.Text.Replace('\n', ' ').Trim()));

    public static List<SubtaskItem> Decode(string? raw)
    {
        if (string.IsNullOrEmpty(raw))
            return new();
        return raw.Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(l => l.Length > 2)
            .Select(l => new SubtaskItem { IsDone = l.StartsWith("x "), Text = l[2..] })
            .ToList();
    }
}
