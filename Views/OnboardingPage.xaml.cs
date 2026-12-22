using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.Views;

// İlk açılışta gösterilen 3 adımlı tanıtım
public partial class OnboardingPage : ContentPage
{
    // Her adımda ağaç biraz daha büyür: tohum, çiçekli ağaç, peri ağacı
    private readonly (double Growth, string Title, string Text)[] _steps =
    {
        (0.6, AppStrings.Onb1Title, AppStrings.Onb1Text),
        (4.2, AppStrings.Onb2Title, AppStrings.Onb2Text),
        (6.0, AppStrings.Onb3Title, AppStrings.Onb3Text),
    };

    private int _index;
    private bool _finishing;

    public OnboardingPage()
    {
        InitializeComponent();
        ShowStep(0, animate: false);
    }

    private async void ShowStep(int index, bool animate = true)
    {
        _index = Math.Clamp(index, 0, _steps.Length - 1);
        var step = _steps[_index];

        if (animate)
            await StepContent.FadeToAsync(0, 150);

        StepTree.Growth = step.Growth;
        StepTitle.Text = step.Title;
        StepText.Text = step.Text;

        bool last = _index == _steps.Length - 1;
        NextButton.Text = last ? AppStrings.Begin : AppStrings.Next;
        SkipButton.IsVisible = !last;

        var dots = new[] { Dot0, Dot1, Dot2 };
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].Color = i == _index ? ThemeService.GetColor("Highlight", Colors.Gold) : Color.FromArgb("#66FFFFFF");
            dots[i].WidthRequest = i == _index ? 24 : 10;
        }

        if (animate)
            await StepContent.FadeToAsync(1, 200);
    }

    private void OnSwipedLeft(object? sender, SwipedEventArgs e)
    {
        if (_index < _steps.Length - 1)
        {
            AudioService.PlayWaterDrop();
            ShowStep(_index + 1);
        }
    }

    private void OnSwipedRight(object? sender, SwipedEventArgs e)
    {
        if (_index > 0)
            ShowStep(_index - 1);
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        if (_index < _steps.Length - 1)
            ShowStep(_index + 1);
        else
            await FinishAsync();
    }

    private async void OnFinishClicked(object? sender, EventArgs e) => await FinishAsync();

    private async Task FinishAsync()
    {
        if (_finishing) return;
        _finishing = true;

        bool firstTime = !SettingsService.OnboardingDone;
        SettingsService.OnboardingDone = true;

        // İlk kurulumda bildirim izni isteyip günlük hatırlatmayı (09:00) açıyoruz
        if (firstTime && await ReminderService.EnsurePermissionAsync())
            SettingsService.DailyReminderEnabled = true;

        await Navigation.PopModalAsync();
    }

    // Android geri tuşu tanıtımı atlamış sayılır
    protected override bool OnBackButtonPressed()
    {
        _ = FinishAsync();
        return true;
    }
}
