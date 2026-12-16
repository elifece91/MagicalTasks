using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class NotesViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private List<NoteItem> _allNotes = new();

    [ObservableProperty]
    private ObservableCollection<NoteItem> _notes = new();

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

    partial void OnSearchTextChanged(string? value)
    {
        CanReorder = string.IsNullOrWhiteSpace(value);
        ApplyFilter();
    }

    [RelayCommand]
    public async Task LoadNotesAsync()
    {
        _allNotes = await _databaseService.GetNotesAsync();
        ApplyFilter();
    }

    // Sabitlenenler en üstte, sonra kullanıcının sıralaması, sonra en yeni
    private void ApplyFilter()
    {
        IEnumerable<NoteItem> query = _allNotes
            .OrderByDescending(n => n.IsPinned)
            .ThenBy(n => n.Sequence)
            .ThenByDescending(n => n.UpdatedAt);

        var search = SearchText?.Trim();
        if (!string.IsNullOrEmpty(search))
        {
            query = query.Where(n =>
                n.Title.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                n.Content.Contains(search, StringComparison.CurrentCultureIgnoreCase));
        }

        Notes.Clear();
        foreach (var note in query)
            Notes.Add(note);
    }

    [RelayCommand]
    private async Task AddNoteAsync()
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("NoteEditorPage?NoteId=0");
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
            _allNotes.Remove(_noteToDelete);
            Notes.Remove(_noteToDelete);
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
