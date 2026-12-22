using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.Views;

// Bir gün kaçırılınca açılan "alevin sönmek üzere" ekranı
public partial class StreakRescuePage : ContentPage
{
    private bool _closing;
    private bool _busy;
    private bool _animating = true;

    public StreakRescuePage()
    {
        InitializeComponent();
        StreakLabel.Text = string.Format(AppStrings.RescueStreakFormat, StreakRescueService.RescuableStreak);
        UpdateButtons();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _ = FlickerAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _animating = false;
    }

    private void UpdateButtons()
    {
        bool afford = StreakRescueService.CanAffordDust;
        DustButton.Text = afford
            ? (StreakRescueService.CurrentCost == 0 ? AppStrings.RescueFreeShield : string.Format(AppStrings.RescueDustFormat, StreakRescueService.CurrentCost))
            : string.Format(AppStrings.RescueNotEnoughFormat, StreakRescueService.CurrentCost, GamificationService.Mana);
        DustButton.IsEnabled = afford;
        DustButton.Opacity = afford ? 1 : 0.55;

        bool ad = AdService.CanShowRewarded;
        AdButton.Text = ad ? AppStrings.RescueAd : AppStrings.RescueAdLimit;
        AdButton.IsEnabled = ad;
        AdButton.Opacity = ad ? 1 : 0.55;

        LeftLabel.Text = string.Format(AppStrings.RescueLeftFormat, StreakRescueService.LeftThisMonth);
    }

    // Alev hafifçe titreyip nefes alır; sönmek üzere olduğu için ara ara kararır
    private async Task FlickerAsync()
    {
        var rnd = new Random();
        while (_animating)
        {
            double s = 0.92 + rnd.NextDouble() * 0.16;
            double o = 0.55 + rnd.NextDouble() * 0.45;
            await Task.WhenAll(
                Flame.ScaleToAsync(s, 260, Easing.SinInOut),
                Flame.FadeToAsync(o, 260),
                Glow.ScaleToAsync(s * 1.05, 260, Easing.SinInOut));
        }
    }

    private async void OnDustClicked(object? sender, EventArgs e)
    {
        if (_busy) return;
        _busy = true;
        if (StreakRescueService.RescueWithDust())
            await ShowSavedAsync();
        else
            UpdateButtons();
        _busy = false;
    }

    private async void OnAdClicked(object? sender, EventArgs e)
    {
        if (_busy) return;
        _busy = true;
        if (await StreakRescueService.RescueWithAdAsync())
            await ShowSavedAsync();
        else
            UpdateButtons();
        _busy = false;
    }

    private async Task ShowSavedAsync()
    {
        AudioService.PlayComplete();
        _animating = false;

        bool countedToday = SettingsService.LastCompletionDay == DateTime.Today.ToString("yyyy-MM-dd");
        int streak = SettingsService.Streak;
        TitleLabel.Text = AppStrings.RescueDoneTitle;
        StreakLabel.Text = string.Format(AppStrings.RescueStreakFormat, streak);
        BodyLabel.Text = countedToday
            ? string.Format(AppStrings.RescueDoneTodayFormat, streak)
            : string.Format(AppStrings.RescueDoneFormat, streak);
        ChoiceStack.IsVisible = false;
        DoneButton.IsVisible = true;

        // Alev canlanır
        await Task.WhenAll(Flame.FadeToAsync(1, 200), Glow.FadeToAsync(1, 200));
        await Task.WhenAll(Flame.ScaleToAsync(1.35, 250, Easing.CubicOut), Glow.ScaleToAsync(1.5, 250, Easing.CubicOut));
        await Task.WhenAll(Flame.ScaleToAsync(1.1, 300, Easing.SpringOut), Glow.ScaleToAsync(1.2, 300, Easing.SpringOut));
    }

    private async void OnDeclineClicked(object? sender, EventArgs e)
    {
        StreakRescueService.Decline();
        await CloseAsync();
    }

    private async void OnDoneClicked(object? sender, EventArgs e) => await CloseAsync();

    private async Task CloseAsync()
    {
        if (_closing) return;
        _closing = true;
        await Navigation.PopModalAsync();
    }

    // Geri tuşu "vazgeç" sayılır (kurtarıldıysa sadece kapatır)
    protected override bool OnBackButtonPressed()
    {
        if (!DoneButton.IsVisible)
            StreakRescueService.Decline();
        _ = CloseAsync();
        return true;
    }
}
