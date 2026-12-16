namespace ToDoListApp.Services;

// Uygulama genelindeki olaylar (ör. uygulama arka plandan dönünce listeler yenilensin: gün değişmiş olabilir)
public static class AppEvents
{
    public static event EventHandler? Resumed;

    public static void RaiseResumed() => Resumed?.Invoke(null, EventArgs.Empty);
}
