using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

[QueryProperty(nameof(NoteId), "NoteId")]
public partial class NoteEditorViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;

    // Querystring parameter NoteId
    private int _noteId;
    public int NoteId
    {
        get => _noteId;
        set
        {
            _noteId = value;
            _ = LoadNoteAsync();
        }
    }

    private NoteItem? _currentNote;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _content = string.Empty;

    public NoteEditorViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    private async Task LoadNoteAsync()
    {
        if (NoteId == 0)
        {
            // Yeni not
            _currentNote = new NoteItem();
            Title = string.Empty;
            Content = string.Empty;
        }
        else
        {
            // Var olan notu bul (Tüm listeyi alıp içinden filtreleyebiliriz, 
            // id bazlı get metodu olmadığı için)
            var allNotes = await _databaseService.GetNotesAsync();
            _currentNote = allNotes.FirstOrDefault(n => n.Id == NoteId);
            
            if (_currentNote != null)
            {
                Title = _currentNote.Title;
                Content = _currentNote.Content;
            }
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Content))
        {
            await Shell.Current.GoToAsync(".."); // İkisi de boşsa kaydetme, geri dön
            return;
        }

        if (_currentNote == null)
            _currentNote = new NoteItem();

        _currentNote.Title = Title;
        _currentNote.Content = Content;
        _currentNote.UpdatedAt = DateTime.Now;

        await _databaseService.SaveNoteAsync(_currentNote);
        
        Services.AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync(".."); // Geri dön
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
