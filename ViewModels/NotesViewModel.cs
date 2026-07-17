using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using ToDoListApp.Models;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class NotesViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    [ObservableProperty]
    private ObservableCollection<NoteItem> _notes = new();
    
    [ObservableProperty]
    private bool _isDeletePromptVisible;
    
    [ObservableProperty]
    private string _deletePromptTitle = string.Empty;

    private NoteItem? _noteToDelete;
    private NoteItem? _draggedNote;

    public NotesViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    [RelayCommand]
    public async Task LoadNotesAsync()
    {
        var allNotes = await _databaseService.GetNotesAsync();
        var sorted = allNotes.OrderBy(n => n.Sequence).ThenByDescending(n => n.UpdatedAt).ToList();
        
        Notes.Clear();
        foreach (var note in sorted)
        {
            Notes.Add(note);
        }
    }

    [RelayCommand]
    private async Task AddNoteAsync()
    {
        if (Shell.Current != null)
        {
            // Navigate to NoteEditorPage passing a new NoteItem ID of 0
            await Shell.Current.GoToAsync($"NoteEditorPage?NoteId=0");
        }
    }

    [RelayCommand]
    private async Task EditNoteAsync(NoteItem note)
    {
        if (Shell.Current != null && note != null)
        {
            await Shell.Current.GoToAsync($"NoteEditorPage?NoteId={note.Id}");
        }
    }

    [RelayCommand]
    private void DeleteNote(NoteItem note)
    {
        if (note == null) return;
        
        _noteToDelete = note;
        DeletePromptTitle = note.Title;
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
            await LoadNotesAsync();
        }
        IsDeletePromptVisible = false;
        _noteToDelete = null;
    }

    [RelayCommand]
    private void DragStarting(NoteItem note)
    {
        _draggedNote = note;
    }

    [RelayCommand]
    private async Task DropAsync(NoteItem targetNote)
    {
        if (_draggedNote == null || targetNote == null || _draggedNote == targetNote)
            return;

        int oldIndex = Notes.IndexOf(_draggedNote);
        int newIndex = Notes.IndexOf(targetNote);

        if (oldIndex < 0 || newIndex < 0) return;

        Notes.Move(oldIndex, newIndex);

        for (int i = 0; i < Notes.Count; i++)
        {
            Notes[i].Sequence = i + 1;
            await _databaseService.SaveNoteAsync(Notes[i]);
        }

        await LoadNotesAsync();
        _draggedNote = null;
    }
}
