using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.Models;

// Tema seçicinin / büyülü dükkânın bir öğesi
public sealed class ThemeOption(MagicTheme theme)
{
    public MagicTheme Theme { get; } = theme;
    public string Name => Theme.Name;
    public bool IsSelected { get; } = theme.Key == ThemeService.Current.Key;
    public bool IsOwned { get; } = GardenService.IsOwned(theme);
    public bool IsLocked => !IsOwned;
    public bool ShowCheck => IsSelected;
    public string CostText => Theme.Cost.ToString();
    public Color RingColor => IsSelected ? Theme.HighlightColor : Colors.Transparent;
    public double SwatchOpacity => IsOwned ? 1.0 : 0.45;

    public bool IsTrial { get; } = ThemeService.Trial?.Key == theme.Key;
    public bool ShowStatus => IsOwned || IsTrial;

    public string StatusText => IsTrial ? string.Format(AppStrings.ShopTrialLeftFormat, Math.Max(1, (int)Math.Ceiling(ThemeService.TrialLeft.TotalHours)))
        : IsSelected ? AppStrings.ShopInUse : IsOwned ? AppStrings.ShopOwned : string.Empty;

    public Brush Swatch { get; } = new LinearGradientBrush(
        [new GradientStop(theme.AccentColor, 0f), new GradientStop(theme.HighlightColor, 1f)],
        new Point(0, 0), new Point(1, 1));
}
