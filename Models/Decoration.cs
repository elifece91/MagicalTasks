using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Bahçe süsü: ağacın çevresinde kendi yerinde çizilir, satın alınınca açılıp kapatılabilir
public sealed record Decoration(string Key, int Cost, string Icon, string NameEn, string NameTr, string DescEn, string DescTr)
{
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    public string Description => AppStrings.IsTurkish ? DescTr : DescEn;

    public static IReadOnlyList<Decoration> All { get; } =
    [
        new("mushrooms", 200, Resources.Icons.Spa, "Glow Mushrooms", "Işıltılı Mantarlar",
            "Tiny mushrooms that glow at night.", "Geceleri parlayan minik mantarlar."),
        new("lantern", 300, Resources.Icons.Sun, "Fairy Lantern", "Peri Feneri",
            "A warm lantern lights the garden path.", "Sıcak bir fener bahçe yolunu aydınlatır."),
        new("pond", 450, Resources.Icons.WaterDrop, "Moon Pond", "Ay Göleti",
            "A little pond that holds the moon.", "İçinde ayı saklayan küçük bir gölet."),
        new("crystals", 600, Resources.Icons.Diamond, "Crystal Cluster", "Kristal Kümesi",
            "Crystals that hum softly with magic.", "Büyüyle usulca vızıldayan kristaller."),
        new("runes", 750, Resources.Icons.Stars, "Rune Stones", "Rün Taşları",
            "Ancient stones with glowing runes.", "Üzerinde rünler parlayan kadim taşlar."),
        new("door", 900, Resources.Icons.Castle, "Fairy Door", "Peri Kapısı",
            "A tiny door in the trunk. Who lives inside?", "Gövdede minik bir kapı. İçeride kim yaşıyor?"),
        new("owl", 1200, Resources.Icons.Book, "Wise Owl", "Bilge Baykuş",
            "An owl keeps watch from a branch.", "Bir baykuş daldan bahçeni gözetler."),
    ];
}

// Dükkân satırı
public sealed class DecorationOption(Decoration d, bool owned, bool shown)
{
    public Decoration Decoration => d;
    public string Icon => d.Icon;
    public string Name => d.Name;
    public string Description => d.Description;
    public bool IsOwned => owned;
    public bool IsLocked => !owned;
    public bool IsShown => owned && shown;
    public string CostText => d.Cost.ToString();
    public string StatusText => !owned ? string.Empty : shown ? AppStrings.DecorShown : AppStrings.DecorHidden;
    public double IconOpacity => owned ? 1.0 : 0.5;
}
