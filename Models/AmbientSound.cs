using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Seçilebilir ortam sesleri (hepsi uygulama içinde sentezlendi, telifsiz)
public sealed record AmbientSound(string Key, string File, string Icon, string NameEn, string NameTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;

    public static IReadOnlyList<AmbientSound> All { get; } =
    [
        new("stream", "ambient_stream.wav", Icons.Waves, "Forest stream", "Orman deresi"),
        new("rain", "ambient_rain.wav", Icons.WaterDrop, "Soft rain", "Yumuşak yağmur"),
        new("night", "ambient_night.wav", Icons.Moon, "Night forest", "Gece ormanı"),
        new("wind", "ambient_wind.wav", Icons.Air, "Gentle wind", "Hafif rüzgâr"),
        new("chimes", "ambient_chimes.wav", Icons.Stars, "Fairy chimes", "Peri çanları"),
    ];

    public static AmbientSound Get(string? key) => All.FirstOrDefault(s => s.Key == key) ?? All[0];
}

// Ayarlar ekranındaki ses seçeneği
public sealed class AmbientOption(AmbientSound s, bool selected)
{
    public AmbientSound Sound => s;
    public string Icon => s.Icon;
    public string Name => s.Name;
    public bool IsSelected => selected;
}
