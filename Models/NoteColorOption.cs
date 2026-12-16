namespace ToDoListApp.Models;

// Not düzenleyicideki renk seçici yuvarlağı
public sealed class NoteColorOption(NoteColor color) : ObservableModel
{
    public NoteColor Color { get; } = color;
    public string Key => Color.Key;
    public bool IsDefault => string.IsNullOrEmpty(Color.Key);
    public Microsoft.Maui.Graphics.Color Fill => IsDefault ? Colors.Transparent : Color.Stroke;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }
}
