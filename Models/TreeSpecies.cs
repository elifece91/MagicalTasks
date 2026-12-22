using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Peri Ormanı'ndaki ağaç türleri: her türün kendi yaprak, gövde ve çiçek renkleri var
public sealed record TreeSpecies(
    string Key, int Cost,
    string NameEn, string NameTr, string AncientEn, string AncientTr, string DescEn, string DescTr,
    string LeafDeep, string LeafMid, string LeafLight,
    string TrunkLight, string TrunkDark, string Branch,
    string? Flower, float ThemeBlend)
{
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
    ];

    public static TreeSpecies Get(string? key) => All.FirstOrDefault(s => s.Key == key) ?? All[0];
}

// Ormana taşınmış, tamamlanmış bir ağaç
public sealed class ForestTree
{
    public string Species { get; set; } = "light";
    public string Completed { get; set; } = string.Empty; // yyyy-MM-dd
}
