using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Not düzenleyici: yazdıkça otomatik kaydeder, geri tuşuyla çıkınca da hiçbir şey kaybolmaz
[QueryProperty(nameof(NoteId), "NoteId")]
public partial class NoteEditorViewModel : ObservableObject
{
    private static readonly TimeSpan AutoSaveDelay = TimeSpan.FromSeconds(1.5);

    private readonly DatabaseService _databaseService;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private NoteItem? _currentNote;
    private CancellationTokenSource? _autoSaveCts;
    private bool _isLoading = true;

    // Son kaydedilen hali (gereksiz kayıt yapmamak için)
    private string _savedTitle = string.Empty;
    private string _savedContent = string.Empty;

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
        _isLoading = true;
        _currentNote = NoteId == 0 ? null : await _databaseService.GetNoteAsync(NoteId);

        HeaderText = _currentNote == null ? AppStrings.NewScroll : AppStrings.EditScroll;
        Title = _currentNote?.Title ?? string.Empty;
        Content = _currentNote?.Content ?? string.Empty;
        _savedTitle = Title;
        _savedContent = Content;
        _isLoading = false;
    }

    partial void OnTitleChanged(string value) => ScheduleAutoSave();

    partial void OnContentChanged(string value) => ScheduleAutoSave();

    // Yazmayı bırakınca kısa süre sonra kaydet
    private void ScheduleAutoSave()
    {
        if (_isLoading)
            return;

        _autoSaveCts?.Cancel();
        _autoSaveCts = new CancellationTokenSource();
        var token = _autoSaveCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(AutoSaveDelay, token);
                await PersistAsync();
            }
            catch (TaskCanceledException)
            {
            }
        });
    }

    // Notu kaydeder. Yeni ve boş not kaydedilmez; var olan not tamamen boşaltılırsa silinir.
    public async Task PersistAsync()
    {
        if (_isLoading)
            return;

        await _saveLock.WaitAsync();
        try
        {
            var title = Title ?? string.Empty;
            var content = Content ?? string.Empty;
            if (title == _savedTitle && content == _savedContent)
                return;

            bool isEmpty = string.IsNullOrWhiteSpace(title) && string.IsNullOrWhiteSpace(content);

            if (isEmpty)
            {
                if (_currentNote != null)
                {
                    await _databaseService.DeleteNoteAsync(_currentNote);
                    _currentNote = null;
                }
            }
            else
            {
                bool isNew = _currentNote is null;
                _currentNote ??= new NoteItem { CreatedAt = DateTime.Now };
                _currentNote.Title = title.Trim();
                _currentNote.Content = content;
                _currentNote.UpdatedAt = DateTime.Now;
                await _databaseService.SaveNoteAsync(_currentNote);
                if (isNew)
                    MainThread.BeginInvokeOnMainThread(GardenService.RegisterNoteCreated);
            }

            _savedTitle = title;
            _savedContent = content;
        }
        finally
        {
            _saveLock.Release();
        }
    }

    // "Bitti" ya da geri: kaydet ve dön
    [RelayCommand]
    private async Task DoneAsync()
    {
        _autoSaveCts?.Cancel();
        bool changed = (Title ?? string.Empty) != _savedTitle || (Content ?? string.Empty) != _savedContent;
        await PersistAsync();
        if (changed)
            AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}
