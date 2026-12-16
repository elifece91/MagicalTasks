using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Models;

// Görev listesinin üstündeki klasör "çipleri". Hangisinin seçili olduğunu ekranda göstermek için.
public class CategoryChip : ObservableModel
{
    public const string AllKey = "All";

    public CategoryChip(string name)
    {
        Name = name;
    }

    // Veritabanında kullanılan gerçek isim ("All" ise "Tümü" klasörü)
    public string Name { get; }

    public bool IsAll => Name == AllKey;

    // Ekranda görünen isim (Tümü klasörü dile göre çevrilir)
    public string DisplayName => IsAll ? AppStrings.AllFolder : Name;

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }
}
