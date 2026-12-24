using ToDoListApp.Resources;

namespace ToDoListApp.Views;

// Not fotoğraflarını uygulama içinde tam ekran gösterir: iki parmakla yakınlaştır, sürükle, çift dokun
public class ImageViewerPage : ContentPage
{
    private readonly Image _image;
    private double _scale = 1, _startScale = 1, _x, _y, _startX, _startY;

    public ImageViewerPage(string path)
    {
        BackgroundColor = Colors.Black;
        Shell.SetPresentationMode(this, PresentationMode.ModalAnimated);

        _image = new Image { Source = ImageSource.FromFile(path), Aspect = Aspect.AspectFit };

        var pinch = new PinchGestureRecognizer();
        pinch.PinchUpdated += OnPinch;
        var pan = new PanGestureRecognizer();
        pan.PanUpdated += OnPan;
        var doubleTap = new TapGestureRecognizer { NumberOfTapsRequired = 2 };
        doubleTap.Tapped += (_, _) => _ = SetScaleAsync(_scale > 1.05 ? 1 : 2.5);

        var surface = new Grid { BackgroundColor = Colors.Black, Children = { _image } };
        surface.GestureRecognizers.Add(pinch);
        surface.GestureRecognizers.Add(pan);
        surface.GestureRecognizers.Add(doubleTap);

        var close = new Border
        {
            WidthRequest = 46, HeightRequest = 46, StrokeThickness = 0,
            BackgroundColor = Color.FromArgb("#66000000"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 23 },
            HorizontalOptions = LayoutOptions.End, VerticalOptions = LayoutOptions.Start,
            Margin = new Thickness(0, 46, 16, 0),
            Content = new Label
            {
                Text = Icons.Close, FontFamily = "Icons", FontSize = 26, TextColor = Colors.White,
                HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center,
            },
        };
        var closeTap = new TapGestureRecognizer();
        closeTap.Tapped += async (_, _) => await CloseAsync();
        close.GestureRecognizers.Add(closeTap);

        Content = new Grid { Children = { surface, close } };
    }

    protected override bool OnBackButtonPressed()
    {
        _ = CloseAsync();
        return true;
    }

    private async Task CloseAsync()
    {
        if (Navigation.ModalStack.Contains(this))
            await Navigation.PopModalAsync();
    }

    private async Task SetScaleAsync(double scale)
    {
        _scale = scale;
        if (scale <= 1) { _x = _y = 0; }
        await Task.WhenAll(_image.ScaleToAsync(scale, 180, Easing.CubicOut),
                           _image.TranslateToAsync(_x, _y, 180, Easing.CubicOut));
    }

    private void OnPinch(object? sender, PinchGestureUpdatedEventArgs e)
    {
        switch (e.Status)
        {
            case GestureStatus.Started:
                _startScale = _scale;
                break;
            case GestureStatus.Running:
                _scale = Math.Clamp(_scale * e.Scale, 1, 5);
                _image.Scale = _scale;
                break;
            case GestureStatus.Completed:
            case GestureStatus.Canceled:
                if (_scale < 1.05) _ = SetScaleAsync(1);
                else ClampPan();
                break;
        }
    }

    private void OnPan(object? sender, PanUpdatedEventArgs e)
    {
        if (_scale <= 1.01) return;
        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _startX = _x; _startY = _y;
                break;
            case GestureStatus.Running:
                _x = _startX + e.TotalX;
                _y = _startY + e.TotalY;
                ClampPan();
                break;
        }
    }

    private void ClampPan()
    {
        double maxX = Width * (_scale - 1) / 2, maxY = Height * (_scale - 1) / 2;
        _x = Math.Clamp(_x, -maxX, maxX);
        _y = Math.Clamp(_y, -maxY, maxY);
        _image.TranslationX = _x;
        _image.TranslationY = _y;
    }
}
