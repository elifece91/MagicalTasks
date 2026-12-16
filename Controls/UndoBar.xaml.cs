namespace ToDoListApp.Controls;

public partial class UndoBar : ContentView
{
    private static readonly TimeSpan VisibleFor = TimeSpan.FromSeconds(6);

    private CancellationTokenSource? _cts;
    private Func<Task>? _onUndo;
    private Action? _onExpired;

    public UndoBar()
    {
        InitializeComponent();
    }

    // Çubuğu gösterir. Kullanıcı "Geri al"a basarsa onUndo, süre dolarsa onExpired çalışır.
    public async void Show(string message, Func<Task> onUndo, Action? onExpired = null)
    {
        Hide(); // Önceki çubuk varsa sessizce kapat (yenisi aynı işi üstlenir)

        _onUndo = onUndo;
        _onExpired = onExpired;
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        MessageLabel.Text = message;
        Opacity = 0;
        TranslationY = 30;
        IsVisible = true;
        await Task.WhenAll(this.FadeToAsync(1, 180), this.TranslateToAsync(0, 0, 180, Easing.CubicOut));

        try
        {
            await Task.Delay(VisibleFor, token);
        }
        catch (TaskCanceledException)
        {
            return;
        }

        Expire();
    }

    public void Hide()
    {
        _cts?.Cancel();
        _onUndo = null;
        _onExpired = null;
        IsVisible = false;
    }

    private void Expire()
    {
        var expired = _onExpired;
        Hide();
        expired?.Invoke();
    }

    private async void OnUndoClicked(object? sender, EventArgs e)
    {
        var undo = _onUndo;
        Hide();
        if (undo != null)
            await undo();
    }
}
