using ToDoListApp.Services;

namespace ToDoListApp.Controls;

// Sayfaların arka planında süzülen büyülü efektler (ateşböcekleri, peri tozu, kar...).
// Dokunmaları engellemez; yalnızca sayfa ekrandayken ~24 fps ile çizilir.
public class AmbientEffectsView : GraphicsView
{
    private readonly AmbientEffectsDrawable _drawable = new();
    private IDispatcherTimer? _timer;
    private Page? _page;
    private static readonly DateTime Start = DateTime.Now;

    public AmbientEffectsView()
    {
        Drawable = _drawable;
        InputTransparent = true;
        BackgroundColor = Colors.Transparent;
        Loaded += OnLoaded;
        Unloaded += (_, _) => Detach();
    }

    private void OnLoaded(object? sender, EventArgs e)
    {
        _page = FindPage();
        if (_page != null)
        {
            _page.Appearing += OnAppearing;
            _page.Disappearing += OnDisappearing;
        }
        EffectService.Changed += OnEffectChanged;
        OnEffectChanged();
    }

    private void Detach()
    {
        StopTimer();
        EffectService.Changed -= OnEffectChanged;
        if (_page != null)
        {
            _page.Appearing -= OnAppearing;
            _page.Disappearing -= OnDisappearing;
            _page = null;
        }
    }

    private Page? FindPage()
    {
        Element? e = Parent;
        while (e != null && e is not Page) e = e.Parent;
        return e as Page;
    }

    private void OnAppearing(object? sender, EventArgs e) => OnEffectChanged();
    private void OnDisappearing(object? sender, EventArgs e) => StopTimer();

    private void OnEffectChanged()
    {
        _drawable.Effect = EffectService.ActiveKey;
        IsVisible = _drawable.Effect != "none";
        if (IsVisible) StartTimer(); else StopTimer();
    }

    private void StartTimer()
    {
        if (_timer != null || Dispatcher is null) return;
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(42);
        _timer.Tick += (_, _) =>
        {
            _drawable.Time = (float)(DateTime.Now - Start).TotalSeconds;
            Invalidate();
        };
        _timer.Start();
    }

    private void StopTimer()
    {
        _timer?.Stop();
        _timer = null;
    }
}

internal sealed class AmbientEffectsDrawable : IDrawable
{
    public float Time { get; set; }
    public string Effect { get; set; } = "fireflies";

    // Parçacıklar zamana bağlı formüllerle hesaplanır: durum tutulmaz, bellek ayrılmaz
    private static float Hash(int i, int salt)
    {
        float v = MathF.Sin(i * 12.9898f + salt * 78.233f) * 43758.5453f;
        return v - MathF.Floor(v);
    }

    public void Draw(ICanvas canvas, RectF rect)
    {
        float w = rect.Width, h = rect.Height, t = Time;
        if (w <= 0 || h <= 0) return;
        var accent = ThemeService.GetColor("Accent", Colors.DeepPink);
        var highlight = ThemeService.GetColor("Highlight", Colors.Gold);

        switch (Effect)
        {
            case "dust": DrawDust(canvas, w, h, t, highlight, accent); break;
            case "stars": DrawStars(canvas, w, h, t, highlight); break;
            case "snow": DrawSnow(canvas, w, h, t); break;
            case "petals": DrawPetals(canvas, w, h, t); break;
            case "wisps": DrawWisps(canvas, w, h, t, accent, highlight); break;
            default: DrawFireflies(canvas, w, h, t); break;
        }
    }

    private static void Glow(ICanvas c, float x, float y, float r, Color col, float a)
    {
        c.FillColor = col.WithAlpha(0.12f * a);
        c.FillCircle(x, y, r * 4f);
        c.FillColor = col.WithAlpha(0.28f * a);
        c.FillCircle(x, y, r * 2f);
        c.FillColor = col.WithAlpha(0.95f * a);
        c.FillCircle(x, y, r);
    }

    // Ateşböcekleri: yavaşça dolaşır, ara ara yanıp söner
    private static void DrawFireflies(ICanvas c, float w, float h, float t)
    {
        var col = Color.FromArgb("#E9FF9C");
        for (int i = 0; i < 22; i++)
        {
            float sx = Hash(i, 1), sy = Hash(i, 2), sp = 0.04f + 0.06f * Hash(i, 3), ph = Hash(i, 4) * 6.28f;
            float x = w * (sx + 0.08f * MathF.Sin(t * sp * 6 + ph) + 0.03f * MathF.Sin(t * 1.3f + ph));
            float y = h * (sy + 0.06f * MathF.Cos(t * sp * 5 + ph * 1.7f));
            float blink = MathF.Max(0, MathF.Sin(t * (0.6f + Hash(i, 5)) + ph));
            Glow(c, (x % w + w) % w, (y % h + h) % h, 2.6f + 1.2f * Hash(i, 6), col, 0.35f + 0.65f * blink * blink);
        }
    }

    // Peri tozu yağmuru: altın ve pembe kıvılcımlar süzülerek düşer
    private static void DrawDust(ICanvas c, float w, float h, float t, Color highlight, Color accent)
    {
        for (int i = 0; i < 34; i++)
        {
            float speed = 18 + 26 * Hash(i, 3);
            float y = (Hash(i, 2) * h + t * speed) % (h + 20) - 10;
            float x = Hash(i, 1) * w + 14 * MathF.Sin(t * 0.8f + i);
            float tw = 0.5f + 0.5f * MathF.Sin(t * (2 + 3 * Hash(i, 4)) + i);
            var col = i % 3 == 0 ? accent : highlight;
            float r = 1.2f + 1.6f * Hash(i, 5);
            c.FillColor = col.WithAlpha(0.2f * tw);
            c.FillCircle(x, y, r * 3);
            c.StrokeColor = col.WithAlpha(0.9f * tw);
            c.StrokeSize = 1;
            c.DrawLine(x - r * 2.2f, y, x + r * 2.2f, y);
            c.DrawLine(x, y - r * 2.2f, x, y + r * 2.2f);
        }
    }

    // Yıldız kayması: üstte göz kırpan yıldızlar, arada bir kayan yıldız
    private static void DrawStars(ICanvas c, float w, float h, float t, Color highlight)
    {
        for (int i = 0; i < 26; i++)
        {
            float x = Hash(i, 1) * w, y = Hash(i, 2) * h * 0.55f;
            float tw = 0.3f + 0.7f * MathF.Max(0, MathF.Sin(t * (0.8f + 1.5f * Hash(i, 3)) + i * 2));
            c.FillColor = Colors.White.WithAlpha(0.8f * tw);
            c.FillCircle(x, y, 1.1f + Hash(i, 4));
        }
        const float period = 5.5f;
        int n = (int)(t / period);
        float p = (t % period) / 1.1f; // kayış ~1.1 sn sürer
        if (p < 1)
        {
            float sx = w * (0.2f + 0.7f * Hash(n, 7)), sy = h * (0.05f + 0.25f * Hash(n, 8));
            float len = w * 0.35f;
            float hx = sx - len * p, hy = sy + len * 0.45f * p;
            float a = MathF.Sin(MathF.PI * p);
            for (int k = 0; k < 10; k++)
            {
                float f = k / 10f;
                c.FillColor = highlight.WithAlpha(a * (1 - f) * 0.8f);
                c.FillCircle(hx + len * 0.25f * f, hy - len * 0.11f * f, 2.2f * (1 - f));
            }
            Glow(c, hx, hy, 2f, Colors.White, a);
        }
    }

    // Kar: yumuşak tanecikler sallanarak düşer
    private static void DrawSnow(ICanvas c, float w, float h, float t)
    {
        for (int i = 0; i < 40; i++)
        {
            float speed = 20 + 30 * Hash(i, 3);
            float y = (Hash(i, 2) * h + t * speed) % (h + 20) - 10;
            float x = Hash(i, 1) * w + 18 * MathF.Sin(t * (0.5f + Hash(i, 4)) + i);
            float r = 1.4f + 2.2f * Hash(i, 5);
            c.FillColor = Colors.White.WithAlpha(0.35f + 0.4f * Hash(i, 6));
            c.FillCircle(x, y, r);
        }
    }

    // Uçuşan yapraklar: pembe çiçek yaprakları çapraz süzülür
    private static void DrawPetals(ICanvas c, float w, float h, float t)
    {
        var cols = new[] { Color.FromArgb("#FFB3D1"), Color.FromArgb("#FFD6E7"), Color.FromArgb("#F29BC1") };
        for (int i = 0; i < 18; i++)
        {
            float speed = 22 + 22 * Hash(i, 3);
            float y = (Hash(i, 2) * h + t * speed) % (h + 40) - 20;
            float x = ((Hash(i, 1) * w + t * speed * 0.6f + 30 * MathF.Sin(t * 0.7f + i)) % (w + 40)) - 20;
            float rot = t * (40 + 60 * Hash(i, 4)) + i * 30;
            float s = 4 + 3 * Hash(i, 5);
            c.SaveState();
            c.Rotate(rot, x, y);
            c.FillColor = cols[i % cols.Length].WithAlpha(0.75f);
            c.FillEllipse(x - s, y - s * 0.55f, s * 2, s * 1.1f);
            c.RestoreState();
        }
    }

    // Peri ışıkları: büyük, yumuşak renkli küreler rüya gibi süzülür
    private static void DrawWisps(ICanvas c, float w, float h, float t, Color accent, Color highlight)
    {
        for (int i = 0; i < 7; i++)
        {
            float x = w * (Hash(i, 1) + 0.12f * MathF.Sin(t * 0.15f + i * 1.7f));
            float y = h * (Hash(i, 2) + 0.08f * MathF.Cos(t * 0.12f + i));
            float r = 18 + 26 * Hash(i, 3);
            float pulse = 0.6f + 0.4f * MathF.Sin(t * 0.5f + i);
            var col = i % 2 == 0 ? accent : highlight;
            c.FillColor = col.WithAlpha(0.05f * pulse);
            c.FillCircle(x, y, r * 2.2f);
            c.FillColor = col.WithAlpha(0.09f * pulse);
            c.FillCircle(x, y, r * 1.3f);
            c.FillColor = col.WithAlpha(0.16f * pulse);
            c.FillCircle(x, y, r * 0.6f);
        }
    }
}
