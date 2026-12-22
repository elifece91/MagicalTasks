using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Peri Ormanı'ndaki ağaç türleri: her türün kendi yaprak, gövde ve çiçek renkleri var
public sealed record TreeSpecies(
    string Key, int Cost,
    string NameEn, string NameTr, string AncientEn, string AncientTr, string DescEn, string DescTr,
    string LeafDeep, string LeafMid, string LeafLight,
    string TrunkLight, string TrunkDark, string Branch,
    string? Flower, float ThemeBlend, int Month = 0)
{
    // Mevsimlik türler yalnızca kendi ayında dikilebilir
    public bool IsSeasonal => Month > 0;
    // Taç biçimi: yuvarlak (varsayılan) ya da sivri çam
    public bool IsPine => Key == "pine";
    public bool IsAvailable => Month == 0 || Month == DateTime.Today.Month;
    public string Name => AppStrings.IsTurkish ? NameTr : NameEn;
    // Son aşamadaki efsanevi adı
    public string AncientName => AppStrings.IsTurkish ? AncientTr : AncientEn;
    public string Description => AppStrings.IsTurkish ? DescTr : DescEn;

    public static IReadOnlyList<TreeSpecies> All { get; } =
    [
        new("light", 0, "Tree of Light", "Işık Ağacı", "Ancient Tree of Light", "Kadim Işık Ağacı",
            "The first tree of every fairy garden.", "Her peri bahçesinin ilk ağacı.",
            "#0B2530", "#1E6A5A", "#58C79F", "#5B3A6E", "#2E1B3D", "#45295A", null, 1f),
        new("moon", 800, "Moon Willow", "Ay Söğüdü", "Ancient Moon Willow", "Kadim Ay Söğüdü",
            "Silver leaves that drink the moonlight.", "Ay ışığını içen gümüş yapraklar.",
            "#142338", "#4A6C9B", "#B8D4FF", "#7A8099", "#2F3348", "#4A5068", "#E8F0FF", 0.25f),
        new("sakura", 1400, "Fairy Cherry", "Peri Kirazı", "Ancient Fairy Cherry", "Kadim Peri Kirazı",
            "Pink blossoms where the fairies dance.", "Perilerin dans ettiği pembe çiçekler.",
            "#4A1838", "#C2507F", "#FFB3D1", "#6A4646", "#2E1C1E", "#4A2C2C", "#FFE3EE", 0.15f),
        new("amber", 2000, "Golden Oak", "Altın Meşe", "Ancient Golden Oak", "Kadim Altın Meşe",
            "An oak of eternal autumn, glowing like honey.", "Bal gibi parlayan, sonsuz sonbaharın meşesi.",
            "#3A2108", "#B4741E", "#FFD27A", "#6C4C38", "#2E2018", "#4A3226", "#FFF1C2", 0.1f),
        new("crystal", 3000, "Crystal Tree", "Kristal Ağaç", "Ancient Crystal Tree", "Kadim Kristal Ağaç",
            "Leaves of living crystal that ring in the wind.", "Rüzgârda çınlayan canlı kristal yapraklar.",
            "#10203A", "#3FB8C9", "#C6F6FF", "#7A5FB0", "#2C1F55", "#4C3A80", "#E0FBFF", 0.1f),

        // --- Mevsimlik ağaçlar: her ay yalnızca bir tanesi dikilebilir ---
        new("frost", 1500, "Frost Bloom", "Buz Çiçeği", "Ancient Frost Bloom", "Kadim Buz Çiçeği",
            "Blooms only in the coldest month. January only.", "Yalnızca en soğuk ayda açar. Sadece Ocak'ta.",
            "#16283F", "#7FA8D6", "#E6F3FF", "#8A93A8", "#353C52", "#565E78", "#FFFFFF", 0.05f, 1),
        new("rose", 1500, "Rose Heart", "Gül Kalbi", "Ancient Rose Heart", "Kadim Gül Kalbi",
            "A tree that beats like a heart. February only.", "Kalp gibi atan bir ağaç. Sadece Şubat'ta.",
            "#3E0F22", "#B8325A", "#FF8FAE", "#6E3A44", "#2E161C", "#4D2530", "#FFD6E2", 0.05f, 2),
        new("spring", 1500, "Spring Sprout", "Bahar Filizi", "Ancient Spring Sprout", "Kadim Bahar Filizi",
            "The first green of the year. March only.", "Yılın ilk yeşili. Sadece Mart'ta.",
            "#10301A", "#3FA35A", "#A6F0A0", "#6B5236", "#2E2216", "#4A3A26", "#FFFFFF", 0.05f, 3),
        new("rain", 1500, "Rain Willow", "Yağmur Söğüdü", "Ancient Rain Willow", "Kadim Yağmur Söğüdü",
            "Every leaf holds a raindrop. April only.", "Her yaprağında bir yağmur damlası. Sadece Nisan'da.",
            "#0D2A30", "#2E8C8F", "#8FE3DA", "#5D6A70", "#262E33", "#3D484E", "#D8FFFA", 0.05f, 4),
        new("lilac", 1500, "Lilac Dream", "Leylak Rüyası", "Ancient Lilac Dream", "Kadim Leylak Rüyası",
            "Smells like a May evening. May only.", "Bir mayıs akşamı gibi kokar. Sadece Mayıs'ta.",
            "#2A1840", "#8A62C9", "#D9C2FF", "#6A5468", "#2E2230", "#4A3A4C", "#F3E8FF", 0.05f, 5),
        new("sun", 1500, "Sun Tree", "Güneş Ağacı", "Ancient Sun Tree", "Kadim Güneş Ağacı",
            "Holds the longest day in its leaves. June only.", "En uzun günü yapraklarında saklar. Sadece Haziran'da.",
            "#3D2A05", "#D9A21C", "#FFE580", "#7A5434", "#33231A", "#523826", "#FFF6C8", 0.05f, 6),
        new("coral", 1500, "Coral Tree", "Mercan Ağacı", "Ancient Coral Tree", "Kadim Mercan Ağacı",
            "Dreams of the summer sea. July only.", "Yaz denizinin rüyasını görür. Sadece Temmuz'da.",
            "#3A1414", "#E0644E", "#FFB49A", "#7A5A50", "#33231F", "#523A33", "#FFE7DC", 0.05f, 7),
        new("starfall", 1500, "Starfall Tree", "Yıldız Yağmuru", "Ancient Starfall Tree", "Kadim Yıldız Yağmuru",
            "Grew from a falling star. August only.", "Kayan bir yıldızdan filizlendi. Sadece Ağustos'ta.",
            "#0B1330", "#2D3F8C", "#8FA6FF", "#5A5A80", "#22223A", "#3A3A5C", "#FFE27A", 0.05f, 8),
        new("harvest", 1500, "Harvest Tree", "Hasat Ağacı", "Ancient Harvest Tree", "Kadim Hasat Ağacı",
            "Gives back what you planted. September only.", "Ektiğini geri verir. Sadece Eylül'de.",
            "#2A2A0C", "#8C8A2E", "#E0D77A", "#6E5434", "#2E2216", "#4A3824", "#FFC46B", 0.05f, 9),
        new("twilight", 1500, "Twilight Tree", "Alacakaranlık", "Ancient Twilight Tree", "Kadim Alacakaranlık",
            "Wakes when the nights grow long. October only.", "Geceler uzayınca uyanır. Sadece Ekim'de.",
            "#22102E", "#6E2E7A", "#FF9A4D", "#4A3446", "#211521", "#3A2638", "#FFB35C", 0.05f, 10),
        new("maple", 1500, "Ember Maple", "Kızıl Akçaağaç", "Ancient Ember Maple", "Kadim Kızıl Akçaağaç",
            "Leaves like little flames. November only.", "Minik alevler gibi yapraklar. Sadece Kasım'da.",
            "#3A0C08", "#C23A1E", "#FF8A4C", "#6A4030", "#2E1A14", "#4A2C22", "#FFD27A", 0.05f, 11),
        new("pine", 1500, "Winter Pine", "Kış Çamı", "Ancient Winter Pine", "Kadim Kış Çamı",
            "Snow on every needle, lights on every branch. December only.", "Her iğnesinde kar, her dalında ışık. Sadece Aralık'ta.",
            "#0A2418", "#1F6B45", "#7FD6A6", "#5E4636", "#271C16", "#3E2E24", "#FFFFFF", 0.05f, 12),
    ];

    public static TreeSpecies Get(string? key) => All.FirstOrDefault(s => s.Key == key) ?? All[0];
}

// Ormana taşınmış, tamamlanmış bir ağaç
public sealed class ForestTree
{
    public string Species { get; set; } = "light";
    public string Completed { get; set; } = string.Empty; // yyyy-MM-dd
    public bool Shiny { get; set; }
}
