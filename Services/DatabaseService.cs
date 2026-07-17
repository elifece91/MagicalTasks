using SQLite;
using ToDoListApp.Models;

namespace ToDoListApp.Services;

public class DatabaseService
{
    // 1. Sarı uyarıyı çözmek için '_connection' yanına '?' ekledik. 
    // Bu C#'a "Bu kablo başta takılı (dolu) olmayabilir, sorun etme" demektir.
    private SQLiteAsyncConnection? _connection;

    private readonly string _dbPath;

    public DatabaseService()
    {
        string dbName = "TodoList.db3";
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, dbName);
    }

    public async Task InitAsync()
    {
        if (_connection != null)
            return;

        _connection = new SQLiteAsyncConnection(_dbPath);
        await _connection.CreateTableAsync<TodoItem>();
        await _connection.CreateTableAsync<NoteItem>();
    }

    // 2. GETİR (READ): Tüm görevleri veritabanından okuyup liste olarak verir
    public async Task<List<TodoItem>> GetTasksAsync()
    {
        await InitAsync(); // Önce motorun çalıştığından emin ol
        return await _connection!.Table<TodoItem>().ToListAsync(); // Tablodaki her şeyi listeye çevir ve gönder
    }

    // 3. KAYDET / GÜNCELLE (CREATE & UPDATE): Görevi veritabanına yazar
    public async Task<int> SaveTaskAsync(TodoItem item)
    {
        await InitAsync();
        
        // Eğer görevin Id'si 0'dan büyükse (Yani veritabanı buna daha önce bir numara vermişse) bu eski bir görevdir, sadece GÜNCELLE.
        if (item.Id != 0)
        {
            return await _connection!.UpdateAsync(item);
        }
        // Eğer Id 0 ise (Yepyeni bir görevse) onu yepyeni bir satır olarak EKLE.
        else
        {
            return await _connection!.InsertAsync(item);
        }
    }

    // 4. SİL (DELETE): Görevi veritabanından kalıcı olarak siler
    public async Task<int> DeleteTaskAsync(TodoItem item)
    {
        await InitAsync();
        return await _connection!.DeleteAsync(item);
    }
    // --- NOTLAR (NOTES) İÇİN İŞLEMLER ---

    public async Task<List<NoteItem>> GetNotesAsync()
    {
        await InitAsync();
        return await _connection!.Table<NoteItem>().OrderByDescending(n => n.UpdatedAt).ToListAsync();
    }

    public async Task<int> SaveNoteAsync(NoteItem item)
    {
        await InitAsync();
        if (item.Id != 0)
        {
            return await _connection!.UpdateAsync(item);
        }
        else
        {
            return await _connection!.InsertAsync(item);
        }
    }

    public async Task<int> DeleteNoteAsync(NoteItem item)
    {
        await InitAsync();
        return await _connection!.DeleteAsync(item);
    }
}
