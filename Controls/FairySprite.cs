using Microsoft.Maui.Graphics.Platform;
using ToDoListApp.Services;
using IImage = Microsoft.Maui.Graphics.IImage;

namespace ToDoListApp.Controls;

// Peri görselleri (Resources/Raw/fairies) + kodla çizilen, çırpınan saydam kanatlar.
// Görseller sağa uçar pozdadır; sola giderken aynalanır.
public static class FairySprite
{
    private static readonly Dictionary<string, IImage?> Cache = new();
    private static readonly HashSet<string> Loading = new();

    // Bir görsel yüklenince açık olan çizimler yenilensin
    public static event Action? ImageLoaded;

    // Kanatların bağlandığı sırt noktası (görselin içinde, 0..1)
    private static PointF Anchor(string key) => key switch
    {
        "lumi" => new(0.53f, 0.33f),
        "nilu" => new(0.57f, 0.31f),
        "ember" => new(0.51f, 0.34f),
        "flora" => new(0.56f, 0.32f),
        "selene" => new(0.63f, 0.32f),
        _ => new(0.55f, 0.33f),
    };

    private static IImage? Get(string key)
    {
        if (Cache.TryGetValue(key, out var img)) return img;
        if (Loading.Add(key)) _ = LoadAsync(key);
        return null;
    }

    private static async Task LoadAsync(string key)
    {
        try
        {
            using var s = await FileSystem.OpenAppPackageFileAsync($"fairies/fairy_{key}.png");
            var ms = new MemoryStream();
            await s.CopyToAsync(ms);
            ms.Position = 0;
            Cache[key] = PlatformImage.FromStream(ms);
        }
        catch
        {
            Cache[key] = null;
        }
        MainThread.BeginInvokeOnMainThread(() => ImageLoaded?.Invoke());
    }

    // (x, y) merkezli, verilen yükseklikte peri çizer. Görsel henüz yoksa basit periye döner.
    public static void Draw(ICanvas canvas, string key, float x, float y, float height, float t, bool facingRight, float flapSpeed = 1f)
    {
        var fairy = FairyService.Get(key);
        var img = Get(key);
        if (img is null)
        {
            MagicTreeDrawable.DrawFairy(canvas, x, y, t, fairy.BodyColor, fairy.GlowColor);
            return;
        }

        float h = height, w = h * img.Width / img.Height;
        float left = -w / 2, top = -h / 2;
        var a = Anchor(key);
        float ax = left + a.X * w, ay = top + a.Y * h;
        var glow = fairy.GlowColor;
        var body = fairy.BodyColor;

        canvas.SaveState();
        canvas.Translate(x, y);
        if (!facingRight) canvas.Scale(-1, 1);

        // Yumuşak ışık halesi (iç içe soluk halkalar)
        float pulse = 0.85f + 0.15f * MathF.Sin(t * 3f);
        for (int i = 4; i >= 1; i--)
        {
            canvas.FillColor = glow.WithAlpha(0.045f * pulse);
            canvas.FillCircle(0, 0, h * 0.14f * i);
        }

        // Kanatlar: arkadaki biraz soluk, öndeki parlak; ikisi de gövdenin arkasında
        float flap = MathF.Sin(t * 17f * flapSpeed);
        DrawWingPair(canvas, ax, ay, h, -108f + flap * 16f, flap, glow, body, 0.55f);
        DrawWingPair(canvas, ax - h * 0.02f, ay + h * 0.01f, h, -140f + flap * 13f, flap, glow, body, 0.9f);

        canvas.DrawImage(img, left, top, w, h);

        // Peri tozu izi (arkasında)
        for (int i = 1; i <= 6; i++)
        {
            float tx = left + w * 0.15f - i * h * 0.06f;
            float ty = h * 0.12f + i * h * 0.035f + MathF.Sin(t * 3f + i) * h * 0.02f;
            canvas.FillColor = (i % 2 == 0 ? body : glow).WithAlpha(0.8f - i * 0.12f);
            canvas.FillCircle(tx, ty, Math.Max(0.8f, h * 0.022f - i * h * 0.002f));
        }
        canvas.RestoreState();
    }

    // Üstte büyük, altta küçük kanat: sırt noktasından geriye ve yukarı açılır
    private static void DrawWingPair(ICanvas canvas, float ax, float ay, float h, float angleDeg, float flap, Color glow, Color body, float strength)
    {
        float len = h * 0.54f * (0.82f + 0.18f * flap);
        canvas.SaveState();
        canvas.Translate(ax, ay);
        canvas.Rotate(angleDeg);
        DrawWing(canvas, len, len * 0.46f, glow, body, strength);
        canvas.Rotate(-58f);
        DrawWing(canvas, len * 0.6f, len * 0.6f * 0.5f, glow, body, strength * 0.9f);
        canvas.RestoreState();
    }

    // Yerel eksen: x boyunca kanat uzunluğu (sırttan uca), y genişlik
    private static void DrawWing(ICanvas canvas, float l, float wd, Color glow, Color body, float strength)
    {
        var path = new PathF();
        path.MoveTo(0, 0);
        path.CurveTo(l * 0.18f, -wd * 0.95f, l * 0.82f, -wd * 0.9f, l, -wd * 0.12f);
        path.CurveTo(l * 1.03f, wd * 0.28f, l * 0.5f, wd * 0.5f, 0, 0);
        path.Close();

        canvas.FillColor = glow.WithAlpha(0.34f * strength);
        canvas.FillPath(path);

        // İç parıltı
        var inner = new PathF();
        inner.MoveTo(l * 0.08f, -wd * 0.05f);
        inner.CurveTo(l * 0.25f, -wd * 0.6f, l * 0.7f, -wd * 0.6f, l * 0.88f, -wd * 0.15f);
        inner.CurveTo(l * 0.6f, wd * 0.1f, l * 0.3f, wd * 0.12f, l * 0.08f, -wd * 0.05f);
        inner.Close();
        canvas.FillColor = Colors.White.WithAlpha(0.22f * strength);
        canvas.FillPath(inner);

        canvas.StrokeColor = glow.WithAlpha(0.85f * strength);
        canvas.StrokeSize = Math.Max(0.8f, l * 0.018f);
        canvas.DrawPath(path);

        // Damarlar
        canvas.StrokeColor = body.WithAlpha(0.45f * strength);
        canvas.StrokeSize = Math.Max(0.6f, l * 0.01f);
        canvas.DrawLine(0, 0, l * 0.92f, -wd * 0.2f);
        canvas.DrawLine(l * 0.3f, -wd * 0.08f, l * 0.62f, -wd * 0.62f);
        canvas.DrawLine(l * 0.5f, -wd * 0.12f, l * 0.8f, wd * 0.12f);
    }
}
