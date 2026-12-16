using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Parşömen renkleri: kartın zeminini hafifçe boyar, çerçeveyi renklendirir
public sealed record NoteColor(string Key, string NameEn, string NameTr, Color Stroke, Color Tint)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
}

public static class NoteColors
{
    public static readonly IReadOnlyList<NoteColor> All =
    [
        new("", "Moonlight", "Ay ışığı", Colors.Transparent, Colors.Transparent),
        new("rose", "Rose Elixir", "Gül iksiri", Color.FromArgb("#FF7AA8"), Color.FromArgb("#993D0A24")),
        new("amber", "Dragon Amber", "Ejder kehribarı", Color.FromArgb("#FFB347"), Color.FromArgb("#99402404")),
        new("emerald", "Elf Leaf", "Elf yaprağı", Color.FromArgb("#4FE3A0"), Color.FromArgb("#99053B26")),
        new("sky", "Sky Crystal", "Gök kristali", Color.FromArgb("#6FC8FF"), Color.FromArgb("#9906243F")),
        new("violet", "Wizard Violet", "Büyücü moru", Color.FromArgb("#B58CFF"), Color.FromArgb("#99230F45")),
    ];

    public static NoteColor Get(string? key) => All.FirstOrDefault(c => c.Key == (key ?? "")) ?? All[0];
}
