namespace ToDoListApp.Models;

// Düzenleyicideki seçilebilir çipler (tekrar türü, haftanın günleri, klasörler)
public class SelectableChip : ObservableModel
{
    public SelectableChip(string label, int value = 0, string? key = null)
    {
        Label = label;
        Value = value;
        Key = key ?? label;
    }

    public string Label { get; }
    public int Value { get; }
    public string Key { get; }

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }
}
