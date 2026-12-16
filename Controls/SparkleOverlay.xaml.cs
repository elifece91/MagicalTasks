using ToDoListApp.Services;
namespace ToDoListApp.Controls;

public partial class SparkleOverlay : ContentView
{
    private static readonly string[] SparkleSymbols = { "✨", "⭐", "✦", "✨", "💫", "✦", "⭐", "✨" };

    public SparkleOverlay()
    {
        InitializeComponent();
    }

    public async Task PlayAsync()
    {
        try
        {
            SparkleLayer.Children.Clear();
            var animations = new List<Task>();
            int count = SparkleSymbols.Length;

            for (int i = 0; i < count; i++)
            {
                var sparkle = new Label
                {
                    Text = SparkleSymbols[i],
                    FontSize = Random.Shared.Next(22, 34),
                    TextColor = i % 2 == 0 ? ThemeService.GetColor("Highlight", Colors.Gold) : ThemeService.GetColor("Accent", Colors.HotPink),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Scale = 0.3,
                    InputTransparent = true
                };
                SparkleLayer.Children.Add(sparkle);

                double angle = (2 * Math.PI / count) * i + Random.Shared.NextDouble() * 0.4;
                double distance = 110 + Random.Shared.Next(0, 50);

                animations.Add(sparkle.TranslateToAsync(Math.Cos(angle) * distance, Math.Sin(angle) * distance, 700, Easing.CubicOut));
                animations.Add(sparkle.ScaleToAsync(1.3, 700, Easing.CubicOut));
                animations.Add(sparkle.FadeToAsync(0, 800, Easing.CubicIn));
            }

            ManaLabel.TranslationY = 0;
            ManaLabel.Opacity = 1;
            ManaLabel.Scale = 0.8;
            animations.Add(ManaLabel.TranslateToAsync(0, -90, 1000, Easing.CubicOut));
            animations.Add(ManaLabel.ScaleToAsync(1.1, 400, Easing.SpringOut));
            animations.Add(FadeOutLaterAsync());

            await Task.WhenAll(animations);
            SparkleLayer.Children.Clear();
        }
        catch
        {
            // Animasyon hatası uygulamayı durdurmasın
        }
    }

    private async Task FadeOutLaterAsync()
    {
        await Task.Delay(500);
        await ManaLabel.FadeToAsync(0, 500);
    }
}
