using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

[QueryProperty(nameof(NoteId), "NoteId")]
public partial class NoteEditorViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private NoteItem? _currentNote;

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

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _content = string.Empty;

    [ObservableProperty]
    private string _headerText = AppStrings.NewScroll;

    public NoteEditorViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    private async Task LoadNoteAsync()
    {
        _currentNote = NoteId == 0 ? null : await _databaseService.GetNoteAsync(NoteId);

        if (_currentNote == null)
        {
            _currentNote = new NoteItem();
            HeaderText = AppStrings.NewScroll;
        }
        else
        {
            HeaderText = AppStrings.EditScroll;
        }

        Title = _currentNote.Title;
        Content = _currentNote.Content;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (string.IsNullOrWhiteSpace(Title) && string.IsNullOrWhiteSpace(Content))
        {
            await Shell.Current.GoToAsync(".."); // İkisi de boşsa kaydetme, geri dön
            return;
        }

        _currentNote ??= new NoteItem();
        _currentNote.Title = Title.Trim();
        _currentNote.Content = Content;
        _currentNote.UpdatedAt = DateTime.Now;

        await _databaseService.SaveNoteAsync(_currentNote);

        AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }

    [RelayCommand]
    private async Task CancelAsync()
    {
        await Shell.Current.GoToAsync("..");
    }
}
