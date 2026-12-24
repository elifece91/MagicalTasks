using SQLite;
using ToDoListApp.Models;

namespace ToDoListApp.Services;

public class DatabaseService
{
    private SQLiteAsyncConnection? _connection;
    private readonly string _dbPath;

    public DatabaseService()
    {
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "TodoList.db3");
    }

    public async Task InitAsync()
    {
        if (_connection != null)
            return;

        _connection = new SQLiteAsyncConnection(_dbPath);
        // CreateTable, modele yeni eklenen sütunları (IsPinned, ReminderAt) mevcut tabloya da otomatik ekler
        await _connection.CreateTableAsync<TodoItem>();
        await _connection.CreateTableAsync<NoteItem>();
        await _connection.CreateTableAsync<NoteFolder>();
    }

    // --- GÖREVLER ---

    public async Task<List<TodoItem>> GetTasksAsync()
    {
        await InitAsync();
        return await _connection!.Table<TodoItem>().ToListAsync();
    }

    // Id 0 ise yeni görevdir (EKLE), değilse eski görevdir (GÜNCELLE)
    public async Task<int> SaveTaskAsync(TodoItem item)
    {
        await InitAsync();
        return item.Id != 0
            ? await _connection!.UpdateAsync(item)
            : await _connection!.InsertAsync(item);
    }

    // Birden fazla görevi tek seferde günceller (sıralama değişince hızlı olsun diye)
    public async Task SaveTasksAsync(IEnumerable<TodoItem> items)
    {
        await InitAsync();
        await _connection!.UpdateAllAsync(items, runInTransaction: true);
    }

    public async Task<int> DeleteTaskAsync(TodoItem item)
    {
        await InitAsync();
        return await _connection!.DeleteAsync(item);
    }

    // Silinen görevi aynı Id ile geri koyar ("Geri al" için)
    public async Task RestoreTaskAsync(TodoItem item)
    {
        await InitAsync();
        await _connection!.InsertOrReplaceAsync(item);
    }

    // --- NOTLAR ---

    public async Task<List<NoteItem>> GetNotesAsync()
    {
        await InitAsync();
        return await _connection!.Table<NoteItem>().ToListAsync();
    }

    public async Task<NoteItem?> GetNoteAsync(int id)
    {
        await InitAsync();
        return await _connection!.Table<NoteItem>().Where(n => n.Id == id).FirstOrDefaultAsync();
    }

    public async Task<int> SaveNoteAsync(NoteItem item)
    {
        await InitAsync();
        return item.Id != 0
            ? await _connection!.UpdateAsync(item)
            : await _connection!.InsertAsync(item);
    }

    public async Task SaveNotesAsync(IEnumerable<NoteItem> items)
    {
        await InitAsync();
        await _connection!.UpdateAllAsync(items, runInTransaction: true);
    }

    public async Task<int> DeleteNoteAsync(NoteItem item)
    {
        await InitAsync();
        return await _connection!.DeleteAsync(item);
    }

    // --- BÜYÜ KİTABI KLASÖRLERİ ---

    public async Task<List<NoteFolder>> GetNoteFoldersAsync()
    {
        await InitAsync();
        return (await _connection!.Table<NoteFolder>().ToListAsync()).OrderBy(f => f.Sequence).ThenBy(f => f.Id).ToList();
    }

    public async Task<int> SaveNoteFolderAsync(NoteFolder folder)
    {
        await InitAsync();
        return folder.Id != 0 ? await _connection!.UpdateAsync(folder) : await _connection!.InsertAsync(folder);
    }

    // Klasör silinince içindeki notlar silinmez, klasörsüz kalır
    public async Task DeleteNoteFolderAsync(NoteFolder folder)
    {
        await InitAsync();
        await _connection!.ExecuteAsync("UPDATE NoteItem SET FolderId = 0 WHERE FolderId = ?", folder.Id);
        await _connection!.DeleteAsync(folder);
    }

    // --- YEDEKTEN GERİ YÜKLEME ---
    // Tüm görev ve notları siler, yedektekileri yazar (hepsi ya olur ya hiç olmaz)
    public async Task ReplaceAllAsync(List<TodoItem> tasks, List<NoteItem> notes, List<NoteFolder>? noteFolders = null)
    {
        await InitAsync();
        await _connection!.RunInTransactionAsync(db =>
        {
            db.DeleteAll<TodoItem>();
            db.DeleteAll<NoteItem>();
            foreach (var task in tasks)
                db.Insert(task, "OR REPLACE");
            foreach (var note in notes)
                db.Insert(note, "OR REPLACE");
            if (noteFolders != null)
            {
                db.DeleteAll<NoteFolder>();
                foreach (var f in noteFolders)
                    db.Insert(f, "OR REPLACE");
            }
        });
    }
}
