using Microsoft.Maui.Graphics;
using ToDoListApp.Services;

namespace ToDoListApp.Controls;

// Son 7 günün parlayan sütun grafiği
public sealed class WeekChartDrawable : IDrawable
{
    public IReadOnlyList<(string Label, int Count, bool IsToday)> Days { get; set; } = [];

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (Days.Count == 0) return;

        var accent = ThemeService.GetColor("Accent", Color.FromArgb("#2BD9A0"));
        var highlight = ThemeService.GetColor("Highlight", Color.FromArgb("#F7D774"));
        var soft = ThemeService.GetColor("SoftText", Color.FromArgb("#CFF5E7"));

        const float labelH = 22f, valueH = 20f;
        float chartTop = rect.Top + valueH;
        float chartBottom = rect.Bottom - labelH;
        float chartH = chartBottom - chartTop;
        int max = Math.Max(1, Days.Max(d => d.Count));
        float slot = rect.Width / Days.Count;
        float barW = Math.Min(28f, slot * 0.55f);

        // Zemin çizgisi
        canvas.StrokeColor = soft.WithAlpha(0.25f);
        canvas.StrokeSize = 1;
        canvas.DrawLine(rect.Left + 4, chartBottom, rect.Right - 4, chartBottom);

        for (int i = 0; i < Days.Count; i++)
        {
            var (label, count, isToday) = Days[i];
            float cx = rect.Left + slot * i + slot / 2;
            float h = count == 0 ? 4f : Math.Max(8f, chartH * count / max);
            var bar = new RectF(cx - barW / 2, chartBottom - h, barW, h);
            var color = isToday ? highlight : accent;

            if (count > 0)
            {
                // Hafif ışıltı
                canvas.SaveState();
                canvas.SetShadow(new SizeF(0, 0), 12, color.WithAlpha(0.8f));
                canvas.FillColor = color.WithAlpha(0.9f);
                canvas.FillRoundedRectangle(bar, barW / 2.6f);
                canvas.RestoreState();

                canvas.FontColor = Colors.White;
                canvas.FontSize = 12;
                canvas.DrawString(count.ToString(), cx - 20, bar.Top - valueH, 40, valueH - 2,
                    HorizontalAlignment.Center, VerticalAlignment.Bottom);
            }
            else
            {
                canvas.FillColor = soft.WithAlpha(0.2f);
                canvas.FillRoundedRectangle(bar, 2);
            }

            canvas.FontColor = isToday ? highlight : soft;
            canvas.FontSize = 12;
            canvas.DrawString(label, cx - 24, chartBottom + 4, 48, labelH - 4,
                HorizontalAlignment.Center, VerticalAlignment.Top);
        }
    }
}

// Son 28 günün "yıldız haritası": her gün bir yıldız, ne kadar çok görev o kadar parlak
public sealed class StarMapDrawable : IDrawable
{
    public IReadOnlyList<(DateTime Day, int Count)> Days { get; set; } = [];

    public void Draw(ICanvas canvas, RectF rect)
    {
        if (Days.Count == 0) return;

        var highlight = ThemeService.GetColor("Highlight", Color.FromArgb("#F7D774"));
        var soft = ThemeService.GetColor("SoftText", Color.FromArgb("#CFF5E7"));
        int max = Math.Max(1, Days.Max(d => d.Count));
        const int cols = 7;
        int rows = (int)Math.Ceiling(Days.Count / (double)cols);
        float cellW = rect.Width / cols;
        float cellH = rect.Height / rows;
        float r = Math.Min(cellW, cellH) * 0.32f;

        for (int i = 0; i < Days.Count; i++)
        {
            var (day, count) = Days[i];
            float cx = rect.Left + cellW * (i % cols) + cellW / 2;
            float cy = rect.Top + cellH * (i / cols) + cellH / 2;
            bool isToday = day.Date == DateTime.Today;

            if (count == 0)
            {
                canvas.FillColor = soft.WithAlpha(0.18f);
                canvas.FillCircle(cx, cy, r * 0.35f);
            }
            else
            {
                float t = (float)count / max;
                float size = r * (0.55f + 0.45f * t);
                canvas.SaveState();
                canvas.SetShadow(new SizeF(0, 0), 6 + 10 * t, highlight.WithAlpha(0.9f));
                canvas.FillColor = highlight.WithAlpha(0.45f + 0.55f * t);
                canvas.FillPath(Star(cx, cy, size, size * 0.45f));
                canvas.RestoreState();
            }

            if (isToday)
            {
                canvas.StrokeColor = highlight.WithAlpha(0.8f);
                canvas.StrokeSize = 1.5f;
                canvas.DrawCircle(cx, cy, r * 1.15f);
            }
        }
    }

    private static PathF Star(float cx, float cy, float outer, float inner)
    {
        var path = new PathF();
        for (int i = 0; i < 10; i++)
        {
            double a = -Math.PI / 2 + i * Math.PI / 5;
            float rad = i % 2 == 0 ? outer : inner;
            float x = cx + (float)(Math.Cos(a) * rad);
            float y = cy + (float)(Math.Sin(a) * rad);
            if (i == 0) path.MoveTo(x, y); else path.LineTo(x, y);
        }
        path.Close();
        return path;
    }
}
