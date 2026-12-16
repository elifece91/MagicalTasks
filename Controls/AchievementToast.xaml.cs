using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.Controls;

// Bekleyen başarımları sırayla gösterir. Sayfa görünürken Attach, kaybolurken Detach çağrılır.
public partial class AchievementToast : ContentView
{
    private bool _showing;
    private bool _attached;

    public AchievementToast()
    {
        InitializeComponent();
    }

    public void Attach()
    {
        if (_attached) return;
        _attached = true;
        GardenService.AchievementUnlocked += OnUnlocked;
        OnUnlocked();
    }

    public void Detach()
    {
        _attached = false;
        GardenService.AchievementUnlocked -= OnUnlocked;
    }

    private void OnUnlocked() => MainThread.BeginInvokeOnMainThread(async () => await ShowQueueAsync());

    private async Task ShowQueueAsync()
    {
        if (_showing) return;
        _showing = true;
        try
        {
            // Görev tikinin parıltısıyla çakışmasın
            await Task.Delay(700);
            while (_attached && Window is not null && GardenService.TakePending() is { } a)
            {
                IconLabel.Text = a.Icon;
                TitleLabel.Text = a.Title;
                RewardLabel.Text = string.Format(AppStrings.RewardFormat, a.Reward);

                Opacity = 0;
                TranslationY = -40;
                IsVisible = true;
                await Task.WhenAll(this.FadeToAsync(1, 250), this.TranslateToAsync(0, 0, 350, Easing.SpringOut));
                await Task.Delay(3000);
                await Task.WhenAll(this.FadeToAsync(0, 250), this.TranslateToAsync(0, -40, 250, Easing.CubicIn));
                IsVisible = false;
            }
        }
        finally
        {
            _showing = false;
        }
    }
}
