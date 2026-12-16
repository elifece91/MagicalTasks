using ToDoListApp.Services;

namespace ToDoListApp.Models;

// Ayarlar'daki tema seçicinin bir öğesi
public sealed class ThemeOption(MagicTheme theme, bool isSelected)
{
    public MagicTheme Theme { get; } = theme;
    public string Name => Theme.Name;
    public bool IsSelected { get; } = isSelected;
    public Color RingColor => IsSelected ? Theme.HighlightColor : Colors.Transparent;

    public Brush Swatch { get; } = new LinearGradientBrush(
        [new GradientStop(theme.AccentColor, 0f), new GradientStop(theme.HighlightColor, 1f)],
        new Point(0, 0), new Point(1, 1));
}
