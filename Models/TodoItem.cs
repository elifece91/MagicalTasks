using System.Globalization;
using System.Text.Json.Serialization;
using SQLite;

namespace ToDoListApp.Models;

public class TodoItem : ObservableModel
{
    // Veritabanında her görevin benzersiz bir sıra numarası olması için:
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    // Görevin başlığı
    private string? _title;
    public string? Title
    {
        get => _title;
        set => SetField(ref _title, value);
    }

    // Görevin detaylı açıklaması (Boş bırakılabilir)
    private string? _description;
    public string? Description
    {
        get => _description;
        set
        {
            if (SetField(ref _description, value))
                OnPropertyChanged(nameof(HasDescription));
        }
    }

    // Görev tamamlandı mı? (true = evet, false = hayır)
    private bool _isCompleted;
    public bool IsCompleted
    {
        get => _isCompleted;
        set => SetField(ref _isCompleted, value);
    }

    // Görev yıldızlanmış mı? (Önemli mi?)
    private bool _isStarred;
    public bool IsStarred
    {
        get => _isStarred;
        set => SetField(ref _isStarred, value);
    }

    // Görev için hatırlatıcı zamanı (boşsa hatırlatıcı yok)
    private DateTime? _reminderAt;
    public DateTime? ReminderAt
    {
        get => _reminderAt;
        set
        {
            if (SetField(ref _reminderAt, value))
            {
                OnPropertyChanged(nameof(HasReminder));
                OnPropertyChanged(nameof(ReminderText));
            }
        }
    }

    // SQLite veritabanı Liste (List<string>) yapısını anlamaz.
    // Bu yüzden "Ignore" diyerek veritabanının burayı görmezden gelmesini sağlıyoruz.
    [Ignore, JsonIgnore]
    public List<string> Categories { get; set; } = new();

    // Veritabanına listeyi "Market,Film,Ödev" şeklinde tek bir metin olarak kaydeden köprü değişkenimiz:
    public string CategoriesRaw
    {
        get => string.Join(",", Categories);
        set => Categories = string.IsNullOrEmpty(value)
            ? new List<string>()
            : value.Split(',', StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    // Görevin periyodu (Günlük mü, haftalık mı?)
    public TaskPeriod Period { get; set; }

    // Liste içindeki sıra numarası (1, 2, 3...)
    private int _sequence;
    public int Sequence
    {
        get => _sequence;
        set => SetField(ref _sequence, value);
    }

    // --- Sadece ekranda kullanılan yardımcı özellikler (veritabanına yazılmaz) ---

    [Ignore, JsonIgnore]
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    [Ignore, JsonIgnore]
    public bool HasReminder => ReminderAt.HasValue && ReminderAt.Value > DateTime.Now;

    [Ignore, JsonIgnore]
    public string ReminderText => ReminderAt.HasValue
        ? "⏰ " + ReminderAt.Value.ToString("d MMM, HH:mm", CultureInfo.CurrentCulture)
        : string.Empty;
}
