namespace ToDoListApp.Services;

// Ekran klavyesinin yüksekliği (dp). Android bunu MainActivity'den bildirir.
public static class KeyboardService
{
    public static double Height { get; private set; }
    public static event Action<double>? HeightChanged;

    public static void Report(double heightDp)
    {
        if (Math.Abs(heightDp - Height) < 1) return;
        Height = heightDp;
        HeightChanged?.Invoke(heightDp);
    }
}
