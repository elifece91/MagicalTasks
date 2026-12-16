using System.Text.Json.Serialization;
using SQLite;
using ToDoListApp.Resources.Strings;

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

    // Görev tamamlandı mı? Tekrarlayan görevlerde yeni dönem başlayınca kendiliğinden false olur.
    private bool _isCompleted;
    public bool IsCompleted
    {
        get => _isCompleted;
        set
        {
            if (SetField(ref _isCompleted, value))
                OnPropertyChanged(nameof(IsOverdue));
        }
    }

    // Ne zaman tamamlandı? (Tekrarlayan görevlerin sıfırlanması buna bakar)
    public DateTime? CompletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Görev yıldızlanmış mı? (Önemli mi?)
    private bool _isStarred;
    public bool IsStarred
    {
        get => _isStarred;
        set => SetField(ref _isStarred, value);
    }

    // Görev için hatırlatıcı zamanı (boşsa hatırlatıcı yok).
    // Günlük görevlerde sadece saati, haftalık görevlerde gün + saati kullanılır.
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
                OnPropertyChanged(nameof(FolderText));
                OnPropertyChanged(nameof(HasSubtitle));
            }
        }
    }

    // Tek seferlik görevlerin son tarihi (sadece gün)
    private DateTime? _dueDate;
    public DateTime? DueDate
    {
        get => _dueDate;
        set
        {
            if (SetField(ref _dueDate, value?.Date))
            {
                OnPropertyChanged(nameof(HasDueDate));
                OnPropertyChanged(nameof(HasMeta));
                OnPropertyChanged(nameof(DueText));
                OnPropertyChanged(nameof(IsOverdue));
            }
        }
    }

    // Günlük görevlerin hangi günlerde yapılacağı. Bit = (1 << (int)DayOfWeek). 0 = her gün.
    public int RepeatDays { get; set; }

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

    // Alt görevler (veritabanında SubtasksRaw metni olarak saklanır)
    [Ignore, JsonIgnore]
    public List<SubtaskItem> Subtasks { get; set; } = new();

    public string SubtasksRaw
    {
        get => SubtaskItem.Encode(Subtasks);
        set => Subtasks = SubtaskItem.Decode(value);
    }

    // Görevin dönemi: None = tek seferlik, diğerleri o dönemde bir kez yapılıp yeni dönemde yenilenir
    public TaskPeriod Period { get; set; }

    // Liste içindeki sıra numarası (1, 2, 3...)
    private int _sequence;
    public int Sequence
    {
        get => _sequence;
        set => SetField(ref _sequence, value);
    }

    // --- Yardımcı metotlar ---

    public bool RepeatsOn(DayOfWeek day) => RepeatDays == 0 || (RepeatDays & (1 << (int)day)) != 0;

    // Bu görev verilen günün rutininde yer alır mı?
    public bool IsScheduledOn(DateTime day) => Period == TaskPeriod.Daily && RepeatsOn(day.DayOfWeek);

    // --- Sadece ekranda kullanılan yardımcı özellikler (veritabanına yazılmaz) ---

    [Ignore, JsonIgnore]
    public bool HasDescription => !string.IsNullOrWhiteSpace(Description);

    // Günlük ve haftalık hatırlatıcılar kendini tekrarlar, diğerleri zamanı geçince biter
    [Ignore, JsonIgnore]
    public bool HasReminder => ReminderAt.HasValue &&
        (Period is TaskPeriod.Daily or TaskPeriod.Weekly || ReminderAt.Value > DateTime.Now);

    [Ignore, JsonIgnore]
    public string ReminderText
    {
        get
        {
            if (!HasReminder)
                return string.Empty;
            var r = ReminderAt!.Value;
            return Period switch
            {
                TaskPeriod.Daily => r.ToString("HH:mm"),
                TaskPeriod.Weekly => r.ToString("ddd HH:mm", AppStrings.Culture),
                _ => r.ToString("d MMM, HH:mm", AppStrings.Culture)
            };
        }
    }

    [Ignore, JsonIgnore]
    public bool HasDueDate => DueDate.HasValue && Period == TaskPeriod.None;

    [Ignore, JsonIgnore]
    public bool IsOverdue => HasDueDate && !IsCompleted && DueDate!.Value < DateTime.Today;

    [Ignore, JsonIgnore]
    public string DueText => HasDueDate ? AppStrings.RelativeDay(DueDate!.Value) : string.Empty;

    // Günlük görevin günleri: "Pzt · Çar · Cum"
    [Ignore, JsonIgnore]
    public string RepeatText
    {
        get
        {
            if (Period != TaskPeriod.Daily || RepeatDays == 0)
                return string.Empty;
            var names = AppStrings.WeekOrder()
                .Where(RepeatsOn)
                .Select(d => AppStrings.Culture.DateTimeFormat.GetAbbreviatedDayName(d));
            return string.Join(" · ", names);
        }
    }

    [Ignore, JsonIgnore]
    public bool HasRepeatText => Period == TaskPeriod.Daily && RepeatDays != 0;

    [Ignore, JsonIgnore]
    public string FolderText => string.Join(", ", Categories);

    [Ignore, JsonIgnore]
    public bool HasFolders => Categories.Count > 0;

    // Başlığın altındaki küçük bilgi satırı (tekrar günleri · hatırlatıcı · klasörler) gösterilecek mi
    [Ignore, JsonIgnore]
    public bool HasSubtasks => Subtasks.Count > 0;

    // "2/5" gibi alt görev ilerlemesi
    [Ignore, JsonIgnore]
    public string SubtaskText => $"{Subtasks.Count(s => s.IsDone)}/{Subtasks.Count}";

    [Ignore, JsonIgnore]
    public bool HasSubtitle => HasRepeatText || HasReminder || HasFolders || HasSubtasks;

    [Ignore, JsonIgnore]
    public bool HasMeta => HasSubtitle || HasDueDate;

    // Arama sonuçlarında görevin hangi listede olduğunu gösterir
    [Ignore, JsonIgnore]
    public string PeriodLabel => AppStrings.PeriodTitle(Period);
}
