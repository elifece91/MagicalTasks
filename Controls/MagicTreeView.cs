using ToDoListApp.Models;
using ToDoListApp.Services;

namespace ToDoListApp.Controls;

// Peri Bahçesi'ndeki büyülü ağaç: Growth (0..6) arttıkça tohumdan kadim ışık ağacına büyür.
// Hafifçe sallanır, ateşböcekleri uçuşur; görünür olduğu sürece ~30 fps ile yeniden çizilir.
public class MagicTreeView : GraphicsView
{
    public static readonly BindableProperty GrowthProperty = BindableProperty.Create(
        nameof(Growth), typeof(double), typeof(MagicTreeView), 0.0,
        propertyChanged: (b, _, n) => { var v = (MagicTreeView)b; v._drawable.TargetGrowth = (double)n; v.Invalidate(); });

    public double Growth
    {
        get => (double)GetValue(GrowthProperty);
        set => SetValue(GrowthProperty, value);
    }

    // Canlılık 0..1: düştükçe yapraklar solar, dökülür, ağaç uykuya dalar
    public static readonly BindableProperty VitalityProperty = BindableProperty.Create(
        nameof(Vitality), typeof(double), typeof(MagicTreeView), 1.0,
        propertyChanged: (b, _, n) => { var v = (MagicTreeView)b; v._drawable.TargetVitality = (double)n; v.Invalidate(); });

    public double Vitality
    {
        get => (double)GetValue(VitalityProperty);
        set => SetValue(VitalityProperty, value);
    }

    // Kış uykusu (tatil modu): hafif kar yağar, hale buz mavisine döner
    public static readonly BindableProperty RestingProperty = BindableProperty.Create(
        nameof(Resting), typeof(bool), typeof(MagicTreeView), false,
        propertyChanged: (b, _, n) => ((MagicTreeView)b)._drawable.Resting = (bool)n);

    public bool Resting
    {
        get => (bool)GetValue(RestingProperty);
        set => SetValue(RestingProperty, value);
    }

    // Ağaç türü (TreeSpecies.Key): yaprak, gövde ve çiçek renkleri
    public static readonly BindableProperty SpeciesProperty = BindableProperty.Create(
        nameof(Species), typeof(string), typeof(MagicTreeView), "light",
        propertyChanged: (b, _, n) => { var v = (MagicTreeView)b; v._drawable.Species = TreeSpecies.Get((string?)n); v.Invalidate(); });

    public string Species
    {
        get => (string)GetValue(SpeciesProperty);
        set => SetValue(SpeciesProperty, value);
    }

    // Durağan çizim (listelerdeki küçük önizlemeler): animasyon zamanlayıcısı çalışmaz, tek kare çizilir
    public static readonly BindableProperty IsStaticProperty = BindableProperty.Create(
        nameof(IsStatic), typeof(bool), typeof(MagicTreeView), false,
        propertyChanged: (b, _, n) => { var v = (MagicTreeView)b; v._drawable.Static = (bool)n; if ((bool)n) v.Stop(); });

    public bool IsStatic
    {
        get => (bool)GetValue(IsStaticProperty);
        set => SetValue(IsStaticProperty, value);
    }

    // Sulama animasyonu: tacın üstünden sihirli su damlaları yağar
    public void PlayWater() => _drawable.WaterStart = _drawable.Time;

    private readonly MagicTreeDrawable _drawable = new();
    private IDispatcherTimer? _timer;
    private readonly DateTime _start = DateTime.Now;

    public MagicTreeView()
    {
        Drawable = _drawable;
        BackgroundColor = Colors.Transparent;
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
    }

    public void Start()
    {
        if (IsStatic)
        {
            _drawable.Time = 2.5f;
            Invalidate();
            return;
        }
        if (_timer != null || Dispatcher is null)
            return;
        _timer = Dispatcher.CreateTimer();
        _timer.Interval = TimeSpan.FromMilliseconds(33);
        _timer.Tick += (_, _) =>
        {
            _drawable.Time = (float)(DateTime.Now - _start).TotalSeconds;
            Invalidate();
        };
        _timer.Start();
    }

    public void Stop()
    {
        _timer?.Stop();
        _timer = null;
    }
}

internal sealed class MagicTreeDrawable : IDrawable
{
    public float Time { get; set; }
    public double TargetGrowth { get; set; }
    public double TargetVitality { get; set; } = 1;
    public bool Resting { get; set; }
    public float WaterStart { get; set; } = -100;
    public TreeSpecies Species { get; set; } = TreeSpecies.All[0];
    public bool Static { get; set; }
    private double _shownVitality = 1;

    // Ekranda gösterilen büyüme hedefe doğru yumuşakça ilerler (açılışta ağaç "büyür")
    private double _shownGrowth;

    // Sabit tohumla üretilen dağılımlar: her açılışta ağaç aynı görünür
    private static readonly (float Angle, float Dist, float Size)[] Blobs;
    private static readonly (float Phase, float Speed, float SpreadX, float SpreadY, float Size)[] Flies;
    private static readonly (float At, float Side, float Angle, float Length)[] Branches;

    static MagicTreeDrawable()
    {
        var r = new Random(7);
        Blobs = Enumerable.Range(0, 16).Select(i => (
            (float)(i * 2.399 + r.NextDouble() * 0.4), // altın açı ile dağılım
            (float)(0.25 + 0.75 * Math.Sqrt((i + 1) / 16.0)),
            (float)(0.38 + r.NextDouble() * 0.3))).ToArray();
        Flies = Enumerable.Range(0, 30).Select(_ => (
            (float)(r.NextDouble() * Math.PI * 2),
            (float)(0.25 + r.NextDouble() * 0.6),
            (float)(0.25 + r.NextDouble() * 0.75),
            (float)(0.2 + r.NextDouble() * 0.7),
            (float)(1.6 + r.NextDouble() * 2.2))).ToArray();
        Branches = Enumerable.Range(0, 10).Select(i => (
            (float)(0.42 + 0.5 * (i / 10.0) + r.NextDouble() * 0.04),
            i % 2 == 0 ? -1f : 1f,
            (float)(0.55 + r.NextDouble() * 0.45),
            (float)(0.55 + r.NextDouble() * 0.45))).ToArray();
    }

    // Küçük önizlemelerde ağaç büyük boyutta hesaplanıp ölçeklenir: çiçek ve fener oranları korunur
    private const float ReferenceHeight = 330f;

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (rect.Height >= 280 || rect.Height <= 0)
        {
            DrawCore(canvas, rect);
            return;
        }
        float k = rect.Height / ReferenceHeight;
        canvas.SaveState();
        canvas.Scale(k, k);
        DrawCore(canvas, new RectF(0, 0, rect.Width / k, ReferenceHeight));
        canvas.RestoreState();
    }

    private void DrawCore(ICanvas canvas, RectF rect)
    {
        _shownGrowth += (TargetGrowth - _shownGrowth) * 0.06;
        if (Static || Math.Abs(TargetGrowth - _shownGrowth) < 0.001) _shownGrowth = TargetGrowth;
        float g = (float)_shownGrowth;
        float t = Time;

        _shownVitality += (TargetVitality - _shownVitality) * 0.05;
        if (Static) _shownVitality = TargetVitality;
        var sp = Species;
        float tb = sp.ThemeBlend;
        float v = (float)Math.Clamp(_shownVitality, 0, 1);
        // lush: 1 = ışıl ışıl (>= 0.85), 0 = kurumuş (<= 0.15); sleep: uykuya dalma (0.15 -> 0)
        float lush = Math.Clamp((v - 0.15f) / 0.7f, 0f, 1f);
        float sleep = Math.Clamp((0.15f - v) / 0.15f, 0f, 1f);

        var accent = ThemeService.GetColor("Accent", Colors.DeepPink);
        var highlight = ThemeService.GetColor("Highlight", Colors.Gold);
        var haloColor = Resting ? Color.FromArgb("#8FC8FF") : accent;

        float w = rect.Width, h = rect.Height;
        float cx = w / 2f;
        float groundY = h * 0.86f;

        // Boyut çarpanı: 0 (tohum) .. 1 (kadim ağaç)
        float f = Math.Clamp((g - 0.6f) / 5.4f, 0f, 1f);

        // Arkadaki büyülü hale
        float haloR = h * (0.25f + 0.25f * f);
        float haloPulse = 1f + 0.04f * MathF.Sin(t * 1.3f);
        canvas.SaveState();
        canvas.SetFillPaint(new RadialGradientPaint
            {
                GradientStops = [new PaintGradientStop(0f, haloColor.WithAlpha(0.32f * (0.25f + 0.75f * lush))), new PaintGradientStop(1f, haloColor.WithAlpha(0f))],
                Center = new Point(0.5, 0.5),
                Radius = 0.5
            },
            new RectF(cx - haloR * haloPulse, groundY - h * 0.35f - haloR * haloPulse, haloR * 2 * haloPulse, haloR * 2 * haloPulse));
        canvas.FillCircle(cx, groundY - h * 0.35f, haloR * haloPulse);
        canvas.RestoreState();

        // Toprak tümseği
        float moundW = w * 0.62f, moundH = h * 0.11f;
        canvas.FillColor = Color.FromArgb("#D93A2560");
        canvas.FillEllipse(cx - moundW / 2, groundY - moundH / 2, moundW, moundH);
        canvas.StrokeColor = accent.WithAlpha(0.55f);
        canvas.StrokeSize = 2;
        canvas.DrawArc(cx - moundW / 2, groundY - moundH / 2, moundW, moundH, 20, 160, false, false);

        // Toprakta parlayan minik taşlar
        for (int i = 0; i < 7; i++)
        {
            float px = cx - moundW * 0.38f + i * moundW * 0.127f;
            float py = groundY + MathF.Sin(i * 1.7f) * moundH * 0.18f;
            float a = 0.35f + 0.35f * MathF.Sin(t * 2f + i);
            canvas.FillColor = (i % 2 == 0 ? highlight : accent).WithAlpha(a);
            canvas.FillCircle(px, py, 2.2f);
        }

        if (g < 1f)
        {
            DrawSeed(canvas, cx, groundY - moundH * 0.3f, g, t, accent, Blend(highlight, Color.FromArgb("#8A8A99"), 1 - lush), h);
            DrawFireflies(canvas, cx, groundY - h * 0.2f, w * 0.3f, h * 0.15f, (int)(3 * lush), t, highlight);
            DrawMoodEffects(canvas, cx, groundY - h * 0.25f, w, h, groundY, t, lush, sleep);
            return;
        }

        // Gövde
        float sway = MathF.Sin(t * 1.1f) * (0.012f + 0.01f * (1 - f)) * (0.3f + 0.7f * (1 - sleep));
        float trunkH = h * (0.10f + 0.34f * f);
        float baseW = 6f + 30f * f;
        float topX = cx + sway * trunkH;
        float topY = groundY - moundH * 0.25f - trunkH;
        float baseY = groundY - moundH * 0.2f;

        var trunk = new PathF();
        trunk.MoveTo(cx - baseW / 2, baseY);
        trunk.QuadTo(cx - baseW * 0.15f, baseY - trunkH * 0.5f, topX - baseW * 0.12f, topY);
        trunk.LineTo(topX + baseW * 0.12f, topY);
        trunk.QuadTo(cx + baseW * 0.15f, baseY - trunkH * 0.5f, cx + baseW / 2, baseY);
        trunk.Close();
        canvas.SaveState();
        canvas.SetFillPaint(new LinearGradientPaint(
            [new PaintGradientStop(0f, Color.FromArgb(sp.TrunkLight)), new PaintGradientStop(1f, Color.FromArgb(sp.TrunkDark))],
            new Point(0, 0), new Point(1, 0)), new RectF(cx - baseW / 2, topY, baseW, trunkH));
        canvas.FillPath(trunk);
        canvas.RestoreState();

        // Gövdedeki ışık damarı
        canvas.StrokeColor = highlight.WithAlpha(0.25f + 0.15f * MathF.Sin(t * 1.7f));
        canvas.StrokeSize = Math.Max(1f, baseW * 0.08f);
        canvas.DrawLine(cx, baseY - 2, topX, topY + trunkH * 0.1f);

        // Filiz aşaması: iki yaprak
        var sproutColor = LeafColor(Blend(Color.FromArgb(sp.LeafLight).WithLuminosity(0.45f), accent, 0.3f * tb), Color.FromArgb("#9C7A3C"), Color.FromArgb("#5A5A66"), lush, sleep);
        if (g < 2.2f)
        {
            float leaf = h * (0.05f + 0.04f * Math.Clamp(g - 1f, 0f, 1.2f));
            float droopDeg = 35f * (1 - lush);
            DrawLeaf(canvas, topX, topY, leaf, -35 + droopDeg + sway * 400, sproutColor, highlight.WithAlpha(0.3f + 0.7f * lush));
            DrawLeaf(canvas, topX, topY, leaf, 215 - droopDeg + sway * 400, sproutColor, highlight.WithAlpha(0.3f + 0.7f * lush));
            if (g >= 1.8f && lush > 0.3f)
                DrawLeaf(canvas, topX, topY, leaf * 0.8f, -90 + sway * 400, sproutColor, highlight);
            DrawFireflies(canvas, cx, topY, w * 0.3f, h * 0.2f, (int)(4 * lush), t, highlight);
            DrawMoodEffects(canvas, topX, topY, w, h, groundY, t, lush, sleep);
            return;
        }

        float canopyR = h * (0.08f + 0.14f * f);
        float canopyY = topY - canopyR * 0.2f;

        // Dallar
        int branchCount = Math.Clamp((int)(2 + (g - 2) * 2.2f), 2, Branches.Length);
        var tips = new List<PointF>();
        canvas.StrokeLineCap = LineCap.Round;
        for (int i = 0; i < branchCount; i++)
        {
            var b = Branches[i];
            float bx = cx + (topX - cx) * b.At;
            float by = baseY - (baseY - topY) * b.At;
            float ang = (-90f + b.Side * (35f + 30f * b.Angle + 28f * (1 - lush))) * MathF.PI / 180f + sway * 2f;
            float len = canopyR * (0.6f + 0.5f * b.Length);
            float ex = bx + MathF.Cos(ang) * len;
            float ey = by + MathF.Sin(ang) * len;
            canvas.StrokeColor = Color.FromArgb(sp.Branch);
            canvas.StrokeSize = Math.Max(2f, baseW * 0.38f * (1.1f - b.At));
            canvas.DrawLine(bx, by, ex, ey);
            tips.Add(new PointF(ex, ey));
        }

        // Taç: arkada yumuşak bir hale, sonra gölge / ana renk / ışık katmanlarıyla hacimli yaprak kümeleri
        int fullBlobs = Math.Clamp((int)(4 + (g - 2) * 3f), 4, Blobs.Length);
        // Soldukça yaprak kümeleri seyrekleşir; uykuda yalnızca birkaç kuru yaprak kalır
        int blobCount = Math.Max(2, (int)Math.Round(fullBlobs * (0.15f + 0.85f * lush) * (1 - 0.6f * sleep)));
        var leafDeep = LeafColor(Blend(Color.FromArgb(sp.LeafDeep), accent, 0.30f * tb), Color.FromArgb("#2E2214"), Color.FromArgb("#24242C"), lush, sleep);
        var leafMid = LeafColor(Blend(Color.FromArgb(sp.LeafMid), accent, 0.12f * tb), Color.FromArgb("#7A5A2E"), Color.FromArgb("#4B4B58"), lush, sleep);
        var leafLight = LeafColor(Blend(Color.FromArgb(sp.LeafLight), highlight, 0.15f * tb), Color.FromArgb("#C9A25A"), Color.FromArgb("#7A7A88"), lush, sleep);

        canvas.FillColor = accent.WithAlpha(0.16f * lush);
        canvas.FillEllipse(topX - canopyR * 1.3f, canopyY - canopyR * 1.0f, canopyR * 2.6f, canopyR * 2.0f);

        var blobs = new List<(float X, float Y, float R)>();
        for (int i = 0; i < blobCount; i++)
        {
            var bl = Blobs[i];
            float bxp = topX + MathF.Cos(bl.Angle) * bl.Dist * canopyR + sway * canopyR * 1.5f * bl.Dist;
            float byp = canopyY + MathF.Sin(bl.Angle) * bl.Dist * canopyR * 0.72f;
            blobs.Add((bxp, byp, canopyR * bl.Size));
        }
        canvas.FillColor = leafDeep;
        foreach (var b in blobs) canvas.FillCircle(b.X + 2, b.Y + 4, b.R);
        canvas.FillColor = leafMid;
        foreach (var b in blobs) canvas.FillCircle(b.X, b.Y, b.R * 0.94f);
        canvas.FillColor = leafLight.WithAlpha(0.40f);
        foreach (var b in blobs) canvas.FillCircle(b.X - b.R * 0.25f, b.Y - b.R * 0.3f, b.R * 0.55f);

        // Tomurcuklar (3. aşamadan) ve çiçekler (4. aşamadan): kümelerin kenarlarına serpiştirilir
        if (g >= 3f && lush > 0.5f)
        {
            int buds = (int)(Math.Clamp((int)(3 + (g - 3) * 3), 3, 10) * lush);
            for (int i = 0; i < buds; i++)
            {
                var b = blobs[(i * 3 + 1) % blobs.Count];
                float a = i * 2.9f + 1f;
                float px = b.X + MathF.Cos(a) * b.R * 0.65f, py = b.Y + MathF.Sin(a) * b.R * 0.55f;
                float pulse = 0.6f + 0.4f * MathF.Sin(t * 2.2f + i);
                canvas.FillColor = highlight.WithAlpha(0.25f * pulse * lush);
                canvas.FillCircle(px, py, 6f);
                canvas.FillColor = highlight.WithAlpha(0.95f * lush);
                canvas.FillCircle(px, py, 2.6f);
            }
        }
        if (g >= 4f && lush > 0.6f)
        {
            int flowers = (int)(Math.Clamp((int)(4 + (g - 4) * 5), 4, 14) * lush);
            float fr = Math.Max(4f, canopyR * 0.085f);
            for (int i = 0; i < flowers; i++)
            {
                var b = blobs[(i * 5) % blobs.Count];
                float a = i * 2.1f;
                DrawFlower(canvas, b.X + MathF.Cos(a) * b.R * 0.6f, b.Y + MathF.Sin(a) * b.R * 0.5f, fr, t + i,
                    sp.Flower is null ? accent : Color.FromArgb(sp.Flower), highlight);
            }
        }

        // Fenerler (en son aşama)
        if (g >= 6f && sleep < 1f)
        {
            float glow = 0.25f + 0.75f * lush;
            foreach (var tip in tips.Take(6))
            {
                float swing = MathF.Sin(t * 1.5f + tip.X) * 3f;
                float ly = tip.Y + 14;
                canvas.StrokeColor = highlight.WithAlpha(0.6f);
                canvas.StrokeSize = 1;
                canvas.DrawLine(tip.X, tip.Y, tip.X + swing, ly);
                canvas.FillColor = highlight.WithAlpha(0.25f * glow);
                canvas.FillCircle(tip.X + swing, ly + 5, 11);
                canvas.FillColor = Color.FromArgb("#FFF3C4").WithAlpha(0.35f + 0.65f * glow);
                canvas.FillRoundedRectangle(tip.X + swing - 4, ly, 8, 10, 3);
            }
        }

        // Ateşböcekleri
        int flies = (int)(Math.Clamp((int)(4 + g * 4), 4, Flies.Length) * (0.1f + 0.9f * lush) * (1 - sleep));
        DrawFireflies(canvas, topX, canopyY, canopyR * 1.6f, canopyR * 1.3f, flies, t, highlight);

        // Dökülen yapraklar (susamış / kuruyan ağaç)
        if (lush < 0.95f && sleep < 1f)
        {
            int falling = (int)(2 + 7 * (1 - lush));
            float fallH = groundY - canopyY;
            for (int i = 0; i < falling; i++)
            {
                float speed = 22f + (i % 3) * 9f;
                float y0 = (t * speed + i * 61f) % fallH;
                float x0 = topX + (((i * 37) % 100) / 100f - 0.5f) * canopyR * 2f + MathF.Sin(t * 1.3f + i) * 14f;
                float a = 1f - y0 / fallH;
                DrawLeaf(canvas, x0, canopyY + y0, 9f, t * 90f + i * 40f, leafLight.WithAlpha(0.35f + 0.6f * a), Colors.Transparent);
            }
        }

        DrawMoodEffects(canvas, topX, canopyY - canopyR, w, h, groundY, t, lush, sleep);

        // Peri (5. aşamadan itibaren ağacın etrafında süzülür; ağaç kuruyunca gider)
        if (g >= 5f && v >= 0.55f)
        {
            float fx = topX + MathF.Cos(t * 0.6f) * canopyR * 1.15f;
            float fy = canopyY + MathF.Sin(t * 1.2f) * canopyR * 0.45f;
            DrawFairy(canvas, fx, fy, t, accent, highlight);
        }
    }

    // Sağlıklı renkten kuru (kahverengi) renge, uykuda griye geçiş
    private static Color LeafColor(Color healthy, Color dry, Color sleeping, float lush, float sleep) =>
        Blend(Blend(dry, healthy, lush), sleeping, sleep);

    // Uyku "z"leri, kış uykusu karı ve sulama damlaları
    private void DrawMoodEffects(ICanvas canvas, float x, float topY, float w, float h, float groundY, float t, float lush, float sleep)
    {
        if (sleep > 0.3f && !Resting)
        {
            for (int i = 0; i < 3; i++)
            {
                float phase = (t * 0.45f + i / 3f) % 1f;
                canvas.FontColor = Colors.White.WithAlpha(0.8f * (1 - phase) * sleep);
                canvas.FontSize = 14 + i * 5;
                canvas.DrawString("z", x + 20 + phase * 30 + i * 8, topY - phase * 50 - i * 6, 30, 30,
                    HorizontalAlignment.Left, VerticalAlignment.Top);
            }
        }

        if (Resting)
        {
            for (int i = 0; i < 22; i++)
            {
                float speed = 14f + (i % 4) * 5f;
                float fy = (t * speed + i * 47f) % groundY;
                float fx = ((i * 53) % 100) / 100f * w + MathF.Sin(t * 0.8f + i) * 10f;
                canvas.FillColor = Colors.White.WithAlpha(0.55f);
                canvas.FillCircle(fx, fy, 1.6f + (i % 3) * 0.7f);
            }
        }

        float wt = Time - WaterStart;
        if (wt >= 0 && wt < 1.8f)
        {
            var water = Color.FromArgb("#8FE3FF");
            for (int i = 0; i < 14; i++)
            {
                float delay = (i % 5) * 0.12f;
                float p = Math.Clamp((wt - delay) / 1.1f, 0f, 1f);
                if (p <= 0 || p >= 1) continue;
                float dx = x + ((i * 41) % 100 / 100f - 0.5f) * w * 0.45f;
                float dy = topY - 30 + p * (groundY - topY + 10);
                canvas.FillColor = water.WithAlpha(0.85f * (1 - p * 0.5f));
                canvas.FillEllipse(dx - 2.5f, dy - 5, 5, 10);
            }
            // Parıltı halkası
            float ring = Math.Clamp(wt / 1.8f, 0, 1);
            canvas.StrokeColor = water.WithAlpha(0.6f * (1 - ring));
            canvas.StrokeSize = 3;
            canvas.DrawEllipse(x - w * 0.3f * ring, groundY - h * 0.05f * ring, w * 0.6f * ring, h * 0.1f * ring);
        }
    }

    private static void DrawSeed(ICanvas canvas, float x, float y, float g, float t, Color accent, Color highlight, float h)
    {
        float pulse = 1f + 0.12f * MathF.Sin(t * 2.4f);
        canvas.FillColor = highlight.WithAlpha(0.18f);
        canvas.FillCircle(x, y, 26 * pulse);
        canvas.FillColor = accent.WithAlpha(0.35f);
        canvas.FillCircle(x, y, 15 * pulse);
        canvas.FillColor = highlight;
        canvas.FillEllipse(x - 7, y - 10, 14, 20);
        canvas.FillColor = Colors.White.WithAlpha(0.7f);
        canvas.FillEllipse(x - 3, y - 7, 4, 7);

        // Görev tamamladıkça minik bir sürgün çıkmaya başlar
        if (g > 0.15f)
        {
            float sh = h * 0.08f * g;
            canvas.StrokeColor = Color.FromArgb("#5FD3A8");
            canvas.StrokeSize = 3;
            canvas.StrokeLineCap = LineCap.Round;
            canvas.DrawLine(x, y - 9, x + MathF.Sin(t) * 2, y - 9 - sh);
        }
    }

    private static void DrawLeaf(ICanvas canvas, float x, float y, float len, float angleDeg, Color fill, Color vein)
    {
        canvas.SaveState();
        canvas.Translate(x, y);
        canvas.Rotate(angleDeg);
        var leaf = new PathF();
        leaf.MoveTo(0, 0);
        leaf.QuadTo(len * 0.5f, -len * 0.45f, len, 0);
        leaf.QuadTo(len * 0.5f, len * 0.45f, 0, 0);
        leaf.Close();
        canvas.FillColor = fill;
        canvas.FillPath(leaf);
        canvas.StrokeColor = vein.WithAlpha(vein.Alpha * 0.6f);
        canvas.StrokeSize = 1.2f;
        canvas.DrawLine(0, 0, len * 0.85f, 0);
        canvas.RestoreState();
    }

    private static void DrawFlower(ICanvas canvas, float x, float y, float r, float t, Color accent, Color highlight)
    {
        float bloom = 0.85f + 0.15f * MathF.Sin(t * 1.8f);
        canvas.FillColor = accent.WithAlpha(0.25f);
        canvas.FillCircle(x, y, r * 2.4f);
        canvas.FillColor = accent;
        for (int p = 0; p < 5; p++)
        {
            float a = p * MathF.PI * 2 / 5 + t * 0.15f;
            canvas.FillCircle(x + MathF.Cos(a) * r * bloom, y + MathF.Sin(a) * r * bloom, r * 0.75f);
        }
        canvas.FillColor = highlight;
        canvas.FillCircle(x, y, r * 0.55f);
    }

    private static void DrawFireflies(ICanvas canvas, float cx, float cy, float rx, float ry, int count, float t, Color highlight)
    {
        for (int i = 0; i < count && i < Flies.Length; i++)
        {
            var fl = Flies[i];
            float x = cx + MathF.Sin(t * fl.Speed + fl.Phase) * rx * fl.SpreadX;
            float y = cy + MathF.Cos(t * fl.Speed * 0.8f + fl.Phase * 1.3f) * ry * fl.SpreadY;
            float a = 0.35f + 0.65f * MathF.Max(0, MathF.Sin(t * 2.5f * fl.Speed + fl.Phase * 2));
            canvas.FillColor = highlight.WithAlpha(0.10f * a);
            canvas.FillCircle(x, y, fl.Size * 4f);
            canvas.FillColor = highlight.WithAlpha(0.30f * a);
            canvas.FillCircle(x, y, fl.Size * 2f);
            canvas.FillColor = Colors.White.WithAlpha(a);
            canvas.FillCircle(x, y, fl.Size);
        }
    }

    private static void DrawFairy(ICanvas canvas, float x, float y, float t, Color accent, Color highlight)
    {
        float flap = 0.6f + 0.4f * MathF.Abs(MathF.Sin(t * 14f));
        canvas.FillColor = highlight.WithAlpha(0.25f);
        canvas.FillCircle(x, y, 20);
        // Kanatlar
        canvas.FillColor = Colors.White.WithAlpha(0.55f);
        canvas.FillEllipse(x - 15 * flap, y - 11, 13 * flap, 15);
        canvas.FillEllipse(x + 2, y - 11, 13 * flap, 15);
        canvas.FillColor = accent.WithAlpha(0.45f);
        canvas.FillEllipse(x - 11 * flap, y - 1, 9 * flap, 9);
        canvas.FillEllipse(x + 2, y - 1, 9 * flap, 9);
        // Gövde
        canvas.FillColor = highlight;
        canvas.FillCircle(x, y - 6, 3.5f);
        canvas.FillEllipse(x - 2.5f, y - 3, 5, 9);
        // Peri tozu izi
        for (int i = 1; i <= 5; i++)
        {
            float tx = x - MathF.Cos(t * 0.6f) * i * 6;
            float ty = y + i * 3 + MathF.Sin(t * 3 + i) * 2;
            canvas.FillColor = highlight.WithAlpha(0.6f - i * 0.1f);
            canvas.FillCircle(tx, ty, 1.8f);
        }
    }

    private static Color Blend(Color a, Color b, float amount) => new(
        a.Red + (b.Red - a.Red) * amount,
        a.Green + (b.Green - a.Green) * amount,
        a.Blue + (b.Blue - a.Blue) * amount,
        a.Alpha + (b.Alpha - a.Alpha) * amount);
}
