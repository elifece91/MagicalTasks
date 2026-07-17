namespace ToDoListApp.Models;

   // Dikkat: Burada 'class' değil 'enum' kelimesini kullanıyoruz
public enum TaskPeriod
{
    None,       // Belirsiz / Tek seferlik görev (Varsayılan)
    Daily,      // Günlük
    Weekly,     // Haftalık
    Monthly,    // Aylık
    Yearly      // Yıllık
}