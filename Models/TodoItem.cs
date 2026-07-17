using System;
using SQLite;

namespace ToDoListApp.Models;

public class TodoItem
{
    // 1. Veritabanında her görevin benzersiz bir sıra numarası olması için:
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    
    // Görevin başlığı
    public string? Title { get; set; }
    
    // Görevin detaylı açıklaması (Boş bırakılabilir)
    public string? Description { get; set; }
    
    // Görev tamamlandı mı? (true = evet, false = hayır)
    public bool IsCompleted { get; set; }
    
    // Görev yıldızlanmış mı? (Önemli mi?)
    public bool IsStarred { get; set; }
    
    // Görevin son teslim tarihi
    public DateTime DueDate { get; set; }
    
    // 2. SQLite veritabanı Liste (List<string>) yapısını anlamaz. 
    // Bu yüzden "Ignore" diyerek veritabanının burayı görmezden gelmesini sağlıyoruz.
    [Ignore]
    public List<string> Categories { get; set; } = new();

    // 3. Veritabanına Listeyi "Market,Film,Ödev" şeklinde tek bir metin (string) olarak kaydeden köprü değişkenimiz:
    public string CategoriesRaw
    {
        get => string.Join(",", Categories);
        set => Categories = string.IsNullOrEmpty(value) ? new List<string>() : value.Split(',').ToList();
    }
    
    // Görevin periyodu (Günlük mü, haftalık mı?)
    public TaskPeriod Period { get; set; }

    // Hangi türe ait? (Film, Ödev, Spor vb. - Kullanıcının yazdığı isim)
    public string? CategoryName { get; set; } 

    // Günlük görevler için sıra numarası (1, 2, 3...)
    public int Sequence { get; set; }

    // Aylık/Yıllık görevler için yıldız sayısı (1'den 5'e kadar)
    public int StarRating { get; set; }
}