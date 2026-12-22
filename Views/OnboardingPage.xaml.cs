using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.Views;

// İlk açılış hikâyesi: Lumi kendini tanıtır, adını sorar ve sana adınla seslenerek Peri Diyarı'nı anlatır
public partial class OnboardingPage : ContentPage
{
    private enum Scene { LumiBig, Name, Rank, Seed, Ranks, Friends, Final }

    private readonly Scene[] _steps = [Scene.LumiBig, Scene.Name, Scene.Rank, Scene.Seed, Scene.Ranks, Scene.Friends, Scene.Final];
    private readonly List<BoxView> _dots = new();

    private int _index;
    private bool _finishing;
    private CancellationTokenSource? _typing;
    private string _fullText = string.Empty;

    private static string Name => SettingsService.DisplayName;

    public OnboardingPage()
    {
        InitializeComponent();
        NameEntry.Text = SettingsService.PlayerName;
        foreach (var _ in _steps)
        {
            var dot = new BoxView { WidthRequest = 8, HeightRequest = 8, CornerRadius = 4 };
            _dots.Add(dot);
            Dots.Children.Add(dot);
        }
        ShowStep(0, animate: false);
    }

    private string TextFor(Scene s) => s switch
    {
        Scene.LumiBig => AppStrings.Story1,
        Scene.Name => AppStrings.Story2,
        Scene.Rank => string.Format(AppStrings.Story3, Name),
        Scene.Seed => string.Format(AppStrings.Story4, Name),
        Scene.Ranks => AppStrings.Story5,
        Scene.Friends => AppStrings.Story6,
        _ => string.Format(AppStrings.Story7, Name),
    };

    private async void ShowStep(int index, bool animate = true)
    {
        _index = Math.Clamp(index, 0, _steps.Length - 1);
        var scene = _steps[_index];

        bool last = _index == _steps.Length - 1;
        NextButton.Text = last ? AppStrings.StoryBegin : scene == Scene.Name ? AppStrings.StoryContinue : AppStrings.Next;
        SkipButton.IsVisible = !last;
        StepTitle.IsVisible = scene is Scene.LumiBig or Scene.Name;
        NameBox.IsVisible = scene == Scene.Name;

        for (int i = 0; i < _dots.Count; i++)
        {
            _dots[i].Color = i == _index ? ThemeService.GetColor("Highlight", Colors.Gold) : Color.FromArgb("#66FFFFFF");
            _dots[i].WidthRequest = i == _index ? 22 : 8;
        }

        // Sahne düzeni: Lumi nerede, hangi öğeler görünür
        bool tree = scene is Scene.Seed or Scene.Final;
        bool small = scene is Scene.Seed or Scene.Friends or Scene.Final;
        double lumiX = scene == Scene.Final ? -125 : tree ? -105 : 0;
        double lumiY = scene == Scene.Final ? -95 : tree ? -55 : scene == Scene.Friends ? -50 : scene is Scene.Rank or Scene.Ranks ? -22 : 0;
        uint ms = animate ? 450u : 0u;

        if (scene == Scene.Rank)
            RankLabel.Text = $"✨ {Name} · {RankService.Ranks[0].Name}";
        else if (scene == Scene.Ranks)
            RankLabel.Text = $"{RankService.Ranks[0].Name}  →  {RankService.Ranks[^1].Name}";

        StepTree.Growth = scene == Scene.Final ? 6.0 : 0.6;
        await Task.WhenAll(
            Lumi.TranslateToAsync(lumiX, lumiY, ms, Easing.CubicInOut),
            Lumi.ScaleToAsync(scene == Scene.Final ? 0.48 : small ? 0.58 : 1.0, ms, Easing.CubicInOut),
            StepTree.FadeToAsync(tree ? 1 : 0, ms),
            Friends.FadeToAsync(scene == Scene.Friends ? 1 : 0, ms),
            RankBadge.FadeToAsync(scene is Scene.Rank or Scene.Ranks ? 1 : 0, ms));

        await TypeAsync(TextFor(scene));

        // Tohum adımında yazı bitince ağaç büyümeye başlar
        if (scene == Scene.Seed && _steps[_index] == Scene.Seed)
            StepTree.Growth = 4.2;
        if (scene == Scene.Name)
            NameEntry.Focus();
    }

    // Daktilo gibi yazar; Lumi konuşurken hafifçe zıplar
    private async Task TypeAsync(string text)
    {
        _typing?.Cancel();
        var cts = new CancellationTokenSource();
        _typing = cts;
        _fullText = text;
        StepText.Text = string.Empty;
        _ = BounceAsync();

        try
        {
            for (int i = 1; i <= text.Length; i++)
            {
                StepText.Text = text[..i];
                await Task.Delay(char.IsWhiteSpace(text[i - 1]) ? 10 : 22, cts.Token);
            }
        }
        catch (TaskCanceledException) { }
        finally
        {
            if (_typing == cts) StepText.Text = text;
        }
    }

    private async Task BounceAsync()
    {
        double s = Lumi.Scale;
        await Lumi.ScaleToAsync(s * 1.07, 160, Easing.SinOut);
        await Lumi.ScaleToAsync(s, 220, Easing.SinIn);
    }

    private void OnBubbleTapped(object? sender, TappedEventArgs e)
    {
        _typing?.Cancel();
        StepText.Text = _fullText;
    }

    private async void OnNextClicked(object? sender, EventArgs e)
    {
        // Yazı henüz bitmediyse önce tamamla
        if (StepText.Text != _fullText)
        {
            OnBubbleTapped(null, null!);
            return;
        }

        AudioService.PlayWaterDrop();
        if (_steps[_index] == Scene.Name)
        {
            SettingsService.PlayerName = NameEntry.Text ?? string.Empty;
            NameEntry.Unfocus();
            _ = NameEntry.HideSoftInputAsync(CancellationToken.None);
        }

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
        _typing?.Cancel();

        if (_steps[_index] == Scene.Name && !string.IsNullOrWhiteSpace(NameEntry.Text))
            SettingsService.PlayerName = NameEntry.Text;

        bool firstTime = !SettingsService.OnboardingDone;
        SettingsService.OnboardingDone = true;
        SettingsService.NameAsked = true;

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
