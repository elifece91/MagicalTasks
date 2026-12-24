using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;
using ToDoListApp.Resources;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Raftaki kitap çipi: Tümü, kullanıcının kitapları, Arşiv
public sealed class FolderChip(int id, string name, string color, string icon, int count, bool selected)
{
    public const int AllId = -1;
    public const int ArchiveId = -2;

    public int Id => id;
    public string Name => name;
    public Color Color { get; } = Color.FromArgb(color);
    public string Icon => icon;
    public string CountText => count > 0 ? count.ToString() : string.Empty;
    public bool HasCount => count > 0;
    public bool IsSelected => selected;
    public double ChipOpacity => selected ? 1.0 : 0.78;
}

public partial class NotesViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private List<NoteItem> _allNotes = new();
    private List<NoteFolder> _folders = new();

    [ObservableProperty]
    private ObservableCollection<NoteItem> _notes = new();

    [ObservableProperty]
    private IReadOnlyList<FolderChip> _folderChips = [];

    // Seçili kitap (Tümü / Arşiv / klasör Id)
    [ObservableProperty]
    private int _selectedFolderId = FolderChip.AllId;

    [ObservableProperty]
    private string _emptyText = AppStrings.NotesEmpty;

    [ObservableProperty]
    private bool _isDeletePromptVisible;

    [ObservableProperty]
    private string _deletePromptText = string.Empty;

    // Arama kutusu
    [ObservableProperty]
    private string? _searchText;

    // Arama yapılırken sürükleyerek sıralama kapalı (yarım liste sıralanmasın)
    [ObservableProperty]
    private bool _canReorder = true;

    private NoteItem? _noteToDelete;

    public NotesViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    partial void OnSearchTextChanged(string? value) => ApplyFilter();

    [RelayCommand]
    public async Task LoadNotesAsync()
    {
        _allNotes = await _databaseService.GetNotesAsync();
        _folders = await _databaseService.GetNoteFoldersAsync();
        if (SelectedFolderId > 0 && _folders.All(f => f.Id != SelectedFolderId))
            SelectedFolderId = FolderChip.AllId;
        ApplyFilter();
    }

    private void BuildChips()
    {
        var chips = new List<FolderChip>
        {
            new(FolderChip.AllId, AppStrings.AllNotes, "#FFD86B", Icons.Book, _allNotes.Count(n => !n.IsArchived), SelectedFolderId == FolderChip.AllId),
        };
        chips.AddRange(_folders.Select(f => new FolderChip(f.Id, f.Name, f.Color, f.Icon,
            _allNotes.Count(n => n.FolderId == f.Id && !n.IsArchived), SelectedFolderId == f.Id)));
        if (_allNotes.Any(n => n.IsArchived) || SelectedFolderId == FolderChip.ArchiveId)
            chips.Add(new(FolderChip.ArchiveId, AppStrings.ArchiveFolder, "#9AA0B8", Icons.Archive,
                _allNotes.Count(n => n.IsArchived), SelectedFolderId == FolderChip.ArchiveId));
        FolderChips = chips;
    }

    // Sabitlenenler en üstte, sonra kullanıcının sıralaması, sonra en yeni
    private void ApplyFilter()
    {
        BuildChips();
        IEnumerable<NoteItem> query = _allNotes
            .OrderByDescending(n => n.IsPinned)
            .ThenBy(n => n.Sequence)
            .ThenByDescending(n => n.UpdatedAt);

        query = SelectedFolderId switch
        {
            FolderChip.ArchiveId => query.Where(n => n.IsArchived),
            FolderChip.AllId => query.Where(n => !n.IsArchived),
            var id => query.Where(n => n.FolderId == id && !n.IsArchived),
        };

        var search = SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(n =>
                n.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                n.Content.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }

        // Sürükleyerek sıralama yalnızca Tümü'nde ve arama yokken
        CanReorder = string.IsNullOrWhiteSpace(search) && SelectedFolderId == FolderChip.AllId;
        EmptyText = SelectedFolderId == FolderChip.ArchiveId ? AppStrings.ArchivedEmpty
            : SelectedFolderId > 0 ? AppStrings.FolderEmpty : AppStrings.NotesEmpty;

        Notes.Clear();
        foreach (var note in query)
            Notes.Add(note);
    }

    // Kitaba dokun: seç. Seçili kitaba tekrar dokun: düzenle / sil.
    [RelayCommand]
    private async Task SelectFolderAsync(FolderChip chip)
    {
        if (chip == null) return;
        if (chip.Id == SelectedFolderId && chip.Id > 0)
        {
            await EditFolderAsync(chip.Id);
            return;
        }
        AudioService.PlayWaterDrop();
        SelectedFolderId = chip.Id;
        ApplyFilter();
    }

    [RelayCommand]
    private async Task AddFolderAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page == null) return;
        var folder = await CreateFolderAsync(_databaseService, page, _folders.Count);
        if (folder == null) return;
        SelectedFolderId = folder.Id;
        await LoadNotesAsync();
    }

    // Kullanıcıdan isim alıp yeni kitap açar (editörden de kullanılır)
    public static async Task<NoteFolder?> CreateFolderAsync(DatabaseService db, Page page, int existing)
    {
        var name = await page.DisplayPromptAsync(AppStrings.FolderNameTitle, AppStrings.FolderNameText,
            AppStrings.Save, AppStrings.Cancel, AppStrings.FolderNamePlaceholder, maxLength: 24);
        if (string.IsNullOrWhiteSpace(name)) return null;
        var folder = new NoteFolder
        {
            Name = name.Trim(),
            Color = NoteFolder.Palette[existing % NoteFolder.Palette.Count],
            Sequence = existing + 1,
        };
        await db.SaveNoteFolderAsync(folder);
        AudioService.PlayComplete();
        return folder;
    }

    private async Task EditFolderAsync(int id)
    {
        var page = Shell.Current?.CurrentPage;
        var folder = _folders.FirstOrDefault(f => f.Id == id);
        if (page == null || folder == null) return;

        var choice = await page.DisplayActionSheetAsync(folder.Name, AppStrings.Cancel, AppStrings.FolderDelete,
            AppStrings.FolderRename, AppStrings.FolderColor);
        if (choice == AppStrings.FolderRename)
        {
            var name = await page.DisplayPromptAsync(AppStrings.FolderRename, null, AppStrings.Save, AppStrings.Cancel,
                AppStrings.FolderNamePlaceholder, maxLength: 24, initialValue: folder.Name);
            if (string.IsNullOrWhiteSpace(name)) return;
            folder.Name = name.Trim();
            await _databaseService.SaveNoteFolderAsync(folder);
        }
        else if (choice == AppStrings.FolderColor)
        {
            string[] names = AppStrings.IsTurkish
                ? ["Lavanta", "Gökyüzü", "Deniz", "Yaprak", "Altın", "Gün batımı", "Gül", "Orkide"]
                : ["Lavender", "Sky", "Sea", "Leaf", "Gold", "Sunset", "Rose", "Orchid"];
            var pick = await page.DisplayActionSheetAsync(AppStrings.FolderColorTitle, AppStrings.Cancel, null, names);
            int idx = Array.IndexOf(names, pick);
            if (idx < 0) return;
            folder.Color = NoteFolder.Palette[idx];
            await _databaseService.SaveNoteFolderAsync(folder);
        }
        else if (choice == AppStrings.FolderDelete)
        {
            bool ok = await page.DisplayAlertAsync(AppStrings.FolderDelete, string.Format(AppStrings.FolderDeleteConfirmFormat, folder.Name),
                AppStrings.YesBurn, AppStrings.No);
            if (!ok) return;
            await _databaseService.DeleteNoteFolderAsync(folder);
            SelectedFolderId = FolderChip.AllId;
        }
        else return;

        AudioService.PlayWaterDrop();
        await LoadNotesAsync();
    }

    [RelayCommand]
    private async Task AddNoteAsync()
    {
        int folder = SelectedFolderId > 0 ? SelectedFolderId : 0;
        if (Shell.Current != null)
            await Shell.Current.GoToAsync($"NoteEditorPage?NoteId=0&FolderId={folder}");
    }

    [RelayCommand]
    private async Task EditNoteAsync(NoteItem note)
    {
        if (Shell.Current != null && note != null)
            await Shell.Current.GoToAsync($"NoteEditorPage?NoteId={note.Id}");
    }

    [RelayCommand]
    private async Task TogglePinAsync(NoteItem note)
    {
        if (note == null) return;

        note.IsPinned = !note.IsPinned;
        await _databaseService.SaveNoteAsync(note);
        AudioService.PlayWaterDrop();
        ApplyFilter();
    }

    [RelayCommand]
    private void DeleteNote(NoteItem note)
    {
        if (note == null) return;

        _noteToDelete = note;
        DeletePromptText = string.Format(AppStrings.BurnConfirmFormat, note.Title);
        IsDeletePromptVisible = true;
    }

    [RelayCommand]
    private void CancelDelete()
    {
        IsDeletePromptVisible = false;
        _noteToDelete = null;
    }

    [RelayCommand]
    private async Task ConfirmDeleteAsync()
    {
        if (_noteToDelete != null)
        {
            await _databaseService.DeleteNoteAsync(_noteToDelete);
            NoteMediaService.DeleteFilesOf(_noteToDelete);
            ReminderService.CancelNoteReminder(_noteToDelete);
            _allNotes.Remove(_noteToDelete);
            Notes.Remove(_noteToDelete);
            BuildChips();
            AudioService.PlayWaterDrop();
        }
        IsDeletePromptVisible = false;
        _noteToDelete = null;
    }

    // Basılı tutup sürükledikten sonra yeni sırayı kaydeder
    [RelayCommand]
    private async Task ReorderCompletedAsync()
    {
        var changed = new List<NoteItem>();
        for (int i = 0; i < Notes.Count; i++)
        {
            if (Notes[i].Sequence != i + 1)
            {
                Notes[i].Sequence = i + 1;
                changed.Add(Notes[i]);
            }
        }

        if (changed.Count > 0)
        {
            await _databaseService.SaveNotesAsync(changed);
            AudioService.PlayWaterDrop();
        }
    }
}
