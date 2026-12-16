using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class TaskListPage : ContentPage
{
    private readonly TaskListViewModel _viewModel;
    private static readonly string[] SparkleSymbols = { "✨", "⭐", "✦", "✨", "💫", "✦", "⭐", "✨" };

    public TaskListPage(TaskListViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.TaskCompleted += OnTaskCompleted;
        _viewModel.LoadTasksCommand.Execute(null);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.TaskCompleted -= OnTaskCompleted;
    }

    private void OnReorderCompleted(object? sender, EventArgs e)
    {
        _viewModel.ReorderCompletedCommand.Execute(null);
    }

    // Görev tamamlanınca ekranın ortasından parıltılar saçılır ve "+10 Mana" yazısı yükselir
    private async void OnTaskCompleted(object? sender, EventArgs e)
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
                    TextColor = i % 2 == 0 ? Color.FromArgb("#FFD700") : Color.FromArgb("#FF69B4"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Scale = 0.3,
                    Opacity = 1,
                    InputTransparent = true
                };
                SparkleLayer.Children.Add(sparkle);

                double angle = (2 * Math.PI / count) * i + Random.Shared.NextDouble() * 0.4;
                double distance = 110 + Random.Shared.Next(0, 50);
                double x = Math.Cos(angle) * distance;
                double y = Math.Sin(angle) * distance;

                animations.Add(sparkle.TranslateToAsync(x, y, 700, Easing.CubicOut));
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

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
