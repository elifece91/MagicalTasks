namespace ToDoListApp.Controls;

// Not kâğıtlarını çizer.
// Back: sabit zemin ve süsler (ay, çiçekler, yıldızlar). Lines: yazıyla birlikte kayan çizgiler/kareler.
public sealed class PaperDrawable(string key, PaperDrawable.Layer layer, bool preview = false) : IDrawable
{
    [Flags]
    public enum Layer { Back = 1, Lines = 2, Both = Back | Lines }

    public string Key { get; } = key ?? string.Empty;

    // Çizgi aralığı (yazı satırına yakın)
    private const float LineGap = 34f, LineTop = 62f, GridGap = 22f;

    public void Draw(ICanvas canvas, RectF r)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        if (layer.HasFlag(Layer.Back)) DrawBack(canvas, r);
        if (layer.HasFlag(Layer.Lines)) DrawLines(canvas, r);
    }

    private void DrawBack(ICanvas c, RectF r)
    {
        switch (Key)
        {
            case "lined":
            case "grid":
                Fill(c, r, "#1B2140", "#151A33");
                break;
            case "parchment":
                DrawParchment(c, r);
                break;
            case "starry":
                Fill(c, r, "#0C1233", "#1E1546");
                Stars(c, r, 70, 11, "#FFFFFF");
                Sparkles(c, r, 6, 23);
                break;
            case "moon":
                Fill(c, r, "#0F1838", "#24305C");
                Stars(c, r, 35, 5, "#DDE6FF");
                DrawMoon(c, r);
                break;
            case "flowers":
                Fill(c, r, "#1C1532", "#2B1B3C");
                Stars(c, r, 22, 9, "#FFE6F4");
                DrawFlowers(c, r);
                break;
            default:
                if (preview) Fill(c, r, "#2A2550", "#141433");
                break;
        }
    }

    private void DrawLines(ICanvas c, RectF r)
    {
        float scale = preview ? 0.45f : 1f;
        if (Key == "lined")
        {
            c.StrokeColor = Color.FromArgb("#5C8FD6").WithAlpha(0.32f);
            c.StrokeSize = 1;
            for (float y = LineTop * scale; y < r.Height; y += LineGap * scale)
                c.DrawLine(r.Left, r.Top + y, r.Right, r.Top + y);
            // Kenar çizgisi
            c.StrokeColor = Color.FromArgb("#FF7A9C").WithAlpha(0.35f);
            c.DrawLine(r.Left + 3, r.Top, r.Left + 3, r.Bottom);
        }
        else if (Key == "grid")
        {
            c.StrokeColor = Color.FromArgb("#7FA6E0").WithAlpha(0.2f);
            c.StrokeSize = 1;
            float g = GridGap * scale;
            for (float y = g; y < r.Height; y += g) c.DrawLine(r.Left, r.Top + y, r.Right, r.Top + y);
            for (float x = g; x < r.Width; x += g) c.DrawLine(r.Left + x, r.Top, r.Left + x, r.Bottom);
        }
    }

    private static void Fill(ICanvas c, RectF r, string top, string bottom)
    {
        c.SaveState();
        c.SetFillPaint(new LinearGradientPaint([new PaintGradientStop(0, Color.FromArgb(top)), new PaintGradientStop(1, Color.FromArgb(bottom))],
            new Point(0, 0), new Point(0.3, 1)), r);
        c.FillRectangle(r);
        c.RestoreState();
    }

    private static void Stars(ICanvas c, RectF r, int count, int seed, string color)
    {
        var rnd = new Random(seed);
        var baseColor = Color.FromArgb(color);
        // Alana göre yoğunluk (küçük önizlemede de benzer görünsün)
        int n = (int)Math.Clamp(count * r.Width * r.Height / (340f * 560f), 6, count * 2);
        for (int i = 0; i < n; i++)
        {
            float x = r.Left + (float)rnd.NextDouble() * r.Width;
            float y = r.Top + (float)rnd.NextDouble() * r.Height;
            float s = 0.6f + (float)rnd.NextDouble() * 1.3f;
            c.FillColor = baseColor.WithAlpha(0.25f + (float)rnd.NextDouble() * 0.6f);
            c.FillCircle(x, y, s);
        }
    }

    private static void Sparkles(ICanvas c, RectF r, int count, int seed)
    {
        var rnd = new Random(seed);
        for (int i = 0; i < count; i++)
        {
            float x = r.Left + (float)rnd.NextDouble() * r.Width;
            float y = r.Top + (float)rnd.NextDouble() * r.Height;
            float s = (3 + (float)rnd.NextDouble() * 4) * Math.Min(1f, r.Width / 300f + 0.4f);
            c.FillColor = Color.FromArgb("#FFE9A8").WithAlpha(0.55f);
            var p = new PathF();
            p.MoveTo(x, y - s);
            p.QuadTo(x, y, x + s, y);
            p.QuadTo(x, y, x, y + s);
            p.QuadTo(x, y, x - s, y);
            p.QuadTo(x, y, x, y - s);
            p.Close();
            c.FillPath(p);
        }
    }

    private static void DrawParchment(ICanvas c, RectF r)
    {
        var center = new Point(0.5, 0.4);
        c.SaveState();
        c.SetFillPaint(new RadialGradientPaint([
            new PaintGradientStop(0, Color.FromArgb("#5E4528")),
            new PaintGradientStop(0.7f, Color.FromArgb("#47321C")),
            new PaintGradientStop(1, Color.FromArgb("#2A1B0D"))], center, 0.8), r);
        c.FillRectangle(r);
        c.RestoreState();
        // Lekeler ve lifler
        var rnd = new Random(7);
        int n = (int)Math.Clamp(40 * r.Width * r.Height / (340f * 560f), 8, 80);
        for (int i = 0; i < n; i++)
        {
            float x = r.Left + (float)rnd.NextDouble() * r.Width;
            float y = r.Top + (float)rnd.NextDouble() * r.Height;
            float s = 4 + (float)rnd.NextDouble() * 22;
            c.FillColor = (rnd.Next(2) == 0 ? Color.FromArgb("#7A5A33") : Color.FromArgb("#2A1A0A")).WithAlpha(0.08f + (float)rnd.NextDouble() * 0.08f);
            c.FillEllipse(x - s, y - s * 0.6f, s * 2, s * 1.2f);
        }
        // Yanık kenar
        c.StrokeColor = Color.FromArgb("#1A0F05").WithAlpha(0.5f);
        c.StrokeSize = Math.Max(3, r.Width / 40);
        c.DrawRoundedRectangle(r, 16);
    }

    private static void DrawMoon(ICanvas c, RectF r)
    {
        float R = Math.Min(r.Width, r.Height) * 0.16f;
        float cx = r.Right - R * 1.6f, cy = r.Top + R * 1.7f;
        // Hale
        c.SaveState();
        c.SetFillPaint(new RadialGradientPaint([
            new PaintGradientStop(0, Color.FromArgb("#FFF6D8").WithAlpha(0.35f)),
            new PaintGradientStop(1, Color.FromArgb("#FFF6D8").WithAlpha(0f))], new Point(0.5, 0.5), 0.5),
            new RectF(cx - R * 3, cy - R * 3, R * 6, R * 6));
        c.FillCircle(cx, cy, R * 3);
        c.RestoreState();
        c.FillColor = Color.FromArgb("#FFF1C2");
        c.FillPath(Crescent(cx, cy, R, R * 0.45f, -R * 0.3f, R * 0.9f));
        // Alt sis
        c.SaveState();
        c.SetFillPaint(new LinearGradientPaint([
            new PaintGradientStop(0, Color.FromArgb("#8FB4FF").WithAlpha(0f)),
            new PaintGradientStop(1, Color.FromArgb("#8FB4FF").WithAlpha(0.12f))], new Point(0, 0), new Point(0, 1)),
            new RectF(r.Left, r.Bottom - r.Height * 0.3f, r.Width, r.Height * 0.3f));
        c.FillRectangle(r.Left, r.Bottom - r.Height * 0.3f, r.Width, r.Height * 0.3f);
        c.RestoreState();
    }

    // Büyük daireden kaydırılmış küçük daireyi çıkararak hilal yolu
    private static PathF Crescent(float cx, float cy, float R, float dx, float dy, float r2)
    {
        double d = Math.Sqrt(dx * dx + dy * dy), th = Math.Atan2(dy, dx);
        double a0 = Math.Acos(Math.Clamp((R * R + d * d - r2 * r2) / (2 * R * d), -1, 1));
        double b0 = Math.Acos(Math.Clamp((r2 * r2 + d * d - R * R) / (2 * r2 * d), -1, 1));
        var p = new PathF();
        const int N = 48;
        for (int i = 0; i <= N; i++)
        {
            double a = th + a0 + (2 * Math.PI - 2 * a0) * i / N;
            float x = cx + (float)(R * Math.Cos(a)), y = cy + (float)(R * Math.Sin(a));
            if (i == 0) p.MoveTo(x, y); else p.LineTo(x, y);
        }
        // İç kenar: küçük dairenin büyük daire içinde kalan yayı (uç noktadan geri)
        float ex = cx + dx, ey = cy + dy;
        double baseAng = th + Math.PI;
        var end = p.LastPoint;
        float sx = ex + (float)(r2 * Math.Cos(baseAng - b0)), sy = ey + (float)(r2 * Math.Sin(baseAng - b0));
        float tx = ex + (float)(r2 * Math.Cos(baseAng + b0)), ty = ey + (float)(r2 * Math.Sin(baseAng + b0));
        bool fromMinus = (sx - end.X) * (sx - end.X) + (sy - end.Y) * (sy - end.Y) <= (tx - end.X) * (tx - end.X) + (ty - end.Y) * (ty - end.Y);
        for (int i = 0; i <= N; i++)
        {
            double t = (double)i / N;
            double b = fromMinus ? baseAng - b0 + 2 * b0 * t : baseAng + b0 - 2 * b0 * t;
            p.LineTo(ex + (float)(r2 * Math.Cos(b)), ey + (float)(r2 * Math.Sin(b)));
        }
        p.Close();
        return p;
    }

    private static void DrawFlowers(ICanvas c, RectF r)
    {
        float u = Math.Min(r.Width, r.Height) / 340f * 0.85f;
        // Sol alt köşe sarmaşık
        Vine(c, r.Left, r.Bottom, r.Left + 150 * u, r.Bottom - 40 * u, r.Left + 30 * u, r.Bottom - 190 * u, u);
        Flower(c, r.Left + 34 * u, r.Bottom - 40 * u, 13 * u, "#FF9CC8");
        Flower(c, r.Left + 92 * u, r.Bottom - 22 * u, 10 * u, "#C9A7FF");
        Flower(c, r.Left + 22 * u, r.Bottom - 120 * u, 9 * u, "#FFD58A");
        // Sağ üst köşe
        Vine(c, r.Right, r.Top, r.Right - 140 * u, r.Top + 30 * u, r.Right - 20 * u, r.Top + 170 * u, u);
        Flower(c, r.Right - 38 * u, r.Top + 36 * u, 12 * u, "#C9A7FF");
        Flower(c, r.Right - 96 * u, r.Top + 18 * u, 9 * u, "#FF9CC8");
        Flower(c, r.Right - 20 * u, r.Top + 110 * u, 8 * u, "#9EE6C8");
    }

    private static void Vine(ICanvas c, float x0, float y0, float x1, float y1, float x2, float y2, float u)
    {
        c.StrokeColor = Color.FromArgb("#6FBF8A").WithAlpha(0.55f);
        c.StrokeSize = Math.Max(1.2f, 2.2f * u);
        c.StrokeLineCap = LineCap.Round;
        var a = new PathF(); a.MoveTo(x0, y0); a.QuadTo((x0 + x1) / 2, y1 + (y0 - y1) * 0.1f, x1, y1); c.DrawPath(a);
        var b = new PathF(); b.MoveTo(x0, y0); b.QuadTo(x2 + (x0 - x2) * 0.1f, (y0 + y2) / 2, x2, y2); c.DrawPath(b);
        c.FillColor = Color.FromArgb("#6FBF8A").WithAlpha(0.5f);
        for (int i = 1; i <= 3; i++)
        {
            float t = i / 4f;
            c.FillEllipse(x0 + (x1 - x0) * t - 5 * u, y0 + (y1 - y0) * t - 9 * u, 10 * u, 6 * u);
            c.FillEllipse(x0 + (x2 - x0) * t + 2 * u, y0 + (y2 - y0) * t - 3 * u, 6 * u, 10 * u);
        }
    }

    private static void Flower(ICanvas c, float x, float y, float s, string color)
    {
        var col = Color.FromArgb(color);
        c.FillColor = col.WithAlpha(0.14f);
        c.FillCircle(x, y, s * 1.7f);
        c.FillColor = col.WithAlpha(0.7f);
        for (int i = 0; i < 5; i++)
        {
            double a = i * Math.PI * 2 / 5 - Math.PI / 2;
            c.FillCircle(x + (float)Math.Cos(a) * s * 0.7f, y + (float)Math.Sin(a) * s * 0.7f, s * 0.55f);
        }
        c.FillColor = Color.FromArgb("#FFF3B0");
        c.FillCircle(x, y, s * 0.38f);
    }
}
