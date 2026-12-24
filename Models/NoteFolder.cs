using SQLite;

namespace ToDoListApp.Models;

// Büyü Kitabı klasörü (ör. Okul, İş, Tarifler)
public class NoteFolder
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Color { get; set; } = "#B89CFF";
    public string Icon { get; set; } = Resources.Icons.Book;
    public int Sequence { get; set; }

    // Klasör renkleri (kitap kapakları)
    public static IReadOnlyList<string> Palette { get; } =
        ["#B89CFF", "#7FB8FF", "#6FD3C4", "#9BE07A", "#FFD86B", "#FFA86B", "#FF8FA8", "#E0A3FF"];
}
