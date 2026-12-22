using ToDoListApp.Services;

namespace ToDoListApp.Controls;

// Tek başına süzülen küçük peri (Bugün ekranındaki konuşma balonu ve Bahçe'deki peri listesi için)
public class FairyView : GraphicsView
{
    public static readonly BindableProperty FairyKeyProperty = BindableProperty.Create(
        nameof(FairyKey), typeof(string), typeof(FairyView), "lumi",
        propertyChanged: (b, _, n) => { var v = (FairyView)b; v._drawable.Key = (string?)n ?? "lumi"; v.Invalidate(); });

    public string FairyKey
    {
        get => (string)GetValue(FairyKeyProperty);
        set => SetValue(FairyKeyProperty, value);
    }

    public static readonly BindableProperty IsStaticProperty = BindableProperty.Create(
        nameof(IsStatic), typeof(bool), typeof(FairyView), false);

    public bool IsStatic
    {
        get => (bool)GetValue(IsStaticProperty);
        set => SetValue(IsStaticProperty, value);
    }

    private readonly FairyDrawable _drawable = new();
    private IDispatcherTimer? _timer;
    private readonly DateTime _start = DateTime.Now;

    public FairyView()
    {
        Drawable = _drawable;
        BackgroundColor = Colors.Transparent;
        InputTransparent = true;
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
    }

    private void Start()
    {
        if (IsStatic || _timer != null || Dispatcher is null) { Invalidate(); return; }
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(40);
        _timer.Tick += (_, _) =>
        {
            _drawable.Time = (float)(DateTime.Now - _start).TotalSeconds;
            Invalidate();
        };
        _timer.Start();
    }

    private void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }

    private sealed class FairyDrawable : IDrawable
    {
        public string Key { get; set; } = "lumi";
        public float Time { get; set; } = 1.3f;

        public void Draw(ICanvas canvas, RectF rect)
        {
            var f = FairyService.Get(Key);
            float scale = Math.Min(rect.Width, rect.Height) / 48f;
            canvas.SaveState();
            canvas.Translate(rect.Center.X, rect.Center.Y + 4 * scale);
            canvas.Scale(scale, scale);
            float bob = MathF.Sin(Time * 2.2f) * 3f;
            float drift = MathF.Sin(Time * 0.9f) * 2f;
            MagicTreeDrawable.DrawFairy(canvas, drift, bob, Time, f.BodyColor, f.GlowColor);
            canvas.RestoreState();
        }
    }
}
