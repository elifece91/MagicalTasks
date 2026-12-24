using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Not düzenleyici: not bloklardan oluşur (metin, başlık, liste, yapılacaklar, fotoğraf, ses).
// Yazdıkça otomatik kaydeder, geri tuşuyla çıkınca da hiçbir şey kaybolmaz.
[QueryProperty(nameof(NoteId), "NoteId")]
[QueryProperty(nameof(FolderId), "FolderId")]
public partial class NoteEditorViewModel : ObservableObject
{
    private static readonly TimeSpan AutoSaveDelay = TimeSpan.FromSeconds(1.5);

    private readonly DatabaseService _databaseService;
    private readonly SemaphoreSlim _saveLock = new(1, 1);
    private NoteItem? _currentNote;
    private CancellationTokenSource? _autoSaveCts;
    private bool _isLoading = true;
    private NoteBlockViewModel? _focused;
    private IDispatcherTimer? _timer;

    // Son kaydedilen hali (gereksiz kayıt yapmamak için)
    private string _savedSignature = string.Empty;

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

    // Yeni not hangi kitapta açılsın
    public int FolderId { get; set; }

    [ObservableProperty] private string _title = string.Empty;
    [ObservableProperty] private string _headerText = AppStrings.NewScroll;
    [ObservableProperty] private string _colorKey = string.Empty;
    [ObservableProperty] private Color _tintColor = Colors.Transparent;
    [ObservableProperty] private ObservableCollection<NoteBlockViewModel> _blocks = new();

    // Kitap (klasör)
    [ObservableProperty] private string _folderText = AppStrings.NoFolder;
    [ObservableProperty] private Color _folderColor = Colors.White;
    private int _folderId;
    private bool _isArchived;
    private List<NoteFolder> _folders = new();

    // Parşömen (kâğıt) ve yazı tipi
    [ObservableProperty] private string _paperKey = string.Empty;
    [ObservableProperty] private string _fontKey = string.Empty;
    [ObservableProperty] private string? _noteFontFamily;
    [ObservableProperty] private double _titleFontSize = 22;
    [ObservableProperty] private Color _glassColor = Color.FromArgb("#55000015");
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPaperPanelOpen), nameof(IsFontPanelOpen), nameof(IsStylePanelOpen), nameof(IsReminderPanelOpen))]
    private string _panelMode = string.Empty;
    public bool IsPaperPanelOpen => PanelMode == "paper";
    public bool IsFontPanelOpen => PanelMode == "font";
    public bool IsStylePanelOpen => PanelMode is "paper" or "font";
    public bool IsReminderPanelOpen => PanelMode == "reminder";

    // Hatırlatıcı
    private DateTime? _reminderAt;
    [ObservableProperty] private DateTime _reminderDate = DateTime.Today;
    [ObservableProperty] private TimeSpan _reminderTime = new(9, 0, 0);
    public DateTime Today => DateTime.Today;
    public bool HasReminder => _reminderAt is DateTime r && r > DateTime.Now;
    public string ReminderText => HasReminder ? _reminderAt!.Value.ToString("d MMM HH:mm") : AppStrings.NoteReminderChip;
    public string PaperText => NoteStyleService.GetPaper(PaperKey).Name;
    public string FontText => NoteStyleService.GetFont(FontKey).Name;
    public ObservableCollection<NoteStyleOption> PaperOptions { get; } = new();
    public ObservableCollection<NoteStyleOption> FontOptions { get; } = new();

    // Ses kaydı
    [ObservableProperty] private bool _isRecording;
    [ObservableProperty] private string _recordingText = string.Empty;

    public IReadOnlyList<NoteColorOption> ColorOptions { get; } =
        NoteColors.All.Select(c => new NoteColorOption(c)).ToList();

    public NoteEditorViewModel(DatabaseService databaseService)
    {
        _databaseService = databaseService;
    }

    // Sayfa açıkken ses çalma durumunu dinle
    public void Attach() => NoteMediaService.PlaybackChanged += UpdatePlayback;
    public void Detach()
    {
        NoteMediaService.PlaybackChanged -= UpdatePlayback;
        _timer?.Stop();
    }

    partial void OnColorKeyChanged(string value)
    {
        foreach (var option in ColorOptions)
            option.IsSelected = option.Key == value;
        TintColor = NoteColors.Get(value).Tint;
        ScheduleAutoSave();
    }

    partial void OnTitleChanged(string value) => ScheduleAutoSave();

    partial void OnPaperKeyChanged(string value)
    {
        GlassColor = string.IsNullOrEmpty(value) ? Color.FromArgb("#55000015") : Colors.Transparent;
        foreach (var o in PaperOptions) o.IsSelected = o.Key == value;
        OnPropertyChanged(nameof(PaperText));
        ScheduleAutoSave();
    }

    partial void OnFontKeyChanged(string value)
    {
        var f = NoteStyleService.GetFont(value);
        NoteFontFamily = f.Family;
        TitleFontSize = Math.Round(22 * Math.Min(f.Scale, 1.35));
        foreach (var b in Blocks) b.ApplyFont(f.Family, f.Scale);
        foreach (var o in FontOptions) o.IsSelected = o.Key == value;
        OnPropertyChanged(nameof(FontText));
        ScheduleAutoSave();
    }

    private void BuildStyleOptions()
    {
        PaperOptions.Clear();
        foreach (var p in NoteStyleService.Papers)
            PaperOptions.Add(new NoteStyleOption(p.Key, p.Name, p.Cost, NoteStyleService.IsOwned(p))
            { Preview = new Controls.PaperDrawable(p.Key, Controls.PaperDrawable.Layer.Both, preview: true), IsSelected = p.Key == PaperKey });
        FontOptions.Clear();
        foreach (var f in NoteStyleService.Fonts)
            FontOptions.Add(new NoteStyleOption(f.Key, f.Name, f.Cost, NoteStyleService.IsOwned(f))
            { FontFamily = f.Family, PreviewSize = Math.Round(24 * f.Scale), IsSelected = f.Key == FontKey });
    }

    [RelayCommand]
    private void TogglePanel(string mode)
    {
        AudioService.PlayWaterDrop();
        if (PanelMode == mode) { PanelMode = string.Empty; return; }
        BuildStyleOptions();
        PanelMode = mode;
    }

    [RelayCommand]
    private void ClosePanel() => PanelMode = string.Empty;

    [RelayCommand]
    private void OpenReminder()
    {
        AudioService.PlayWaterDrop();
        if (PanelMode == "reminder") { PanelMode = string.Empty; return; }
        // Var olanı göster; yoksa bir saat sonrası (tam saate yuvarlanmış)
        var suggest = HasReminder ? _reminderAt!.Value : DateTime.Now.AddHours(1);
        if (!HasReminder) suggest = new DateTime(suggest.Year, suggest.Month, suggest.Day, suggest.Hour, 0, 0);
        ReminderDate = suggest.Date;
        ReminderTime = suggest.TimeOfDay;
        PanelMode = "reminder";
    }

    [RelayCommand]
    private async Task SetReminderAsync()
    {
        var page = Shell.Current?.CurrentPage;
        var when = ReminderDate.Date.Add(ReminderTime);
        if (when <= DateTime.Now.AddSeconds(30))
        {
            if (page != null) await page.DisplayAlertAsync(AppStrings.ReminderLabel, AppStrings.NoteReminderPast, AppStrings.Ok);
            return;
        }
        if (!await ReminderService.EnsurePermissionAsync())
        {
            if (page != null) await page.DisplayAlertAsync(AppStrings.ReminderLabel, AppStrings.NoteReminderNoPermission, AppStrings.Ok);
            return;
        }
        _reminderAt = when;
        UpdateReminderText();
        PanelMode = string.Empty;
        await PersistAsync();
        AudioService.PlayComplete();
        if (page != null) await page.DisplayAlertAsync(AppStrings.ReminderLabel, string.Format(AppStrings.NoteReminderSetFormat, when), AppStrings.Ok);
    }

    [RelayCommand]
    private async Task RemoveReminderAsync()
    {
        AudioService.PlayWaterDrop();
        _reminderAt = null;
        UpdateReminderText();
        PanelMode = string.Empty;
        if (_currentNote != null) ReminderService.CancelNoteReminder(_currentNote);
        await PersistAsync();
    }

    private void UpdateReminderText()
    {
        OnPropertyChanged(nameof(HasReminder));
        OnPropertyChanged(nameof(ReminderText));
    }

    [RelayCommand]
    private async Task PickPaperAsync(NoteStyleOption option)
    {
        if (option == null) return;
        var paper = NoteStyleService.GetPaper(option.Key);
        if (!await NoteStyleService.UnlockAsync(paper)) return;
        if (option.IsLocked) BuildStyleOptions();
        AudioService.PlayWaterDrop();
        PaperKey = paper.Key;
    }

    [RelayCommand]
    private async Task PickFontAsync(NoteStyleOption option)
    {
        if (option == null) return;
        var font = NoteStyleService.GetFont(option.Key);
        if (!await NoteStyleService.UnlockAsync(font)) return;
        if (option.IsLocked) BuildStyleOptions();
        AudioService.PlayWaterDrop();
        FontKey = font.Key;
    }

    [RelayCommand]
    private void PickColor(NoteColorOption option)
    {
        if (option == null || option.Key == ColorKey) return;
        AudioService.PlayWaterDrop();
        ColorKey = option.Key;
    }

    private async Task LoadNoteAsync()
    {
        _isLoading = true;
        _currentNote = NoteId == 0 ? null : await _databaseService.GetNoteAsync(NoteId);
        _folders = await _databaseService.GetNoteFoldersAsync();

        HeaderText = _currentNote == null ? AppStrings.NewScroll : AppStrings.EditScroll;
        Title = _currentNote?.Title ?? string.Empty;
        ColorKey = _currentNote?.ColorKey ?? string.Empty;
        OnColorKeyChanged(ColorKey);
        PaperKey = _currentNote?.PaperKey ?? string.Empty;
        OnPaperKeyChanged(PaperKey);
        _folderId = _currentNote?.FolderId ?? (FolderId > 0 ? FolderId : 0);
        _isArchived = _currentNote?.IsArchived ?? false;
        _reminderAt = _currentNote?.ReminderAt;
        UpdateReminderText();
        UpdateFolderText();

        var models = _currentNote?.Blocks ?? [new NoteBlock()];
        var list = new ObservableCollection<NoteBlockViewModel>();
        foreach (var b in models) list.Add(Wire(new NoteBlockViewModel(b)));
        if (list.Count == 0 || !list[^1].Type.Equals(NoteBlock.TextType))
            list.Add(Wire(new NoteBlockViewModel(NoteBlock.TextType)));
        Blocks = list;
        FontKey = _currentNote?.FontKey ?? string.Empty;
        OnFontKeyChanged(FontKey);

        _savedSignature = Signature();
        _isLoading = false;
    }

    private NoteBlockViewModel Wire(NoteBlockViewModel vm)
    {
        var font = NoteStyleService.GetFont(FontKey);
        vm.ApplyFont(font.Family, font.Scale);
        vm.Changed += _ => ScheduleAutoSave();
        vm.SplitRequested += OnSplitRequested;
        return vm;
    }

    public void SetFocused(NoteBlockViewModel? block) => _focused = block;

    // Madde/başlıkta Enter: yeni madde açılır; boş maddede Enter listeyi bitirir
    private void OnSplitRequested(NoteBlockViewModel block, string rest, bool endList)
    {
        int i = Blocks.IndexOf(block);
        if (i < 0) return;
        if (endList)
        {
            block.Type = NoteBlock.TextType;
            block.Text = rest;
            return;
        }
        string type = block.IsListItem ? block.Type : NoteBlock.TextType;
        var next = Wire(new NoteBlockViewModel(new NoteBlock { Type = type, Text = rest }));
        next.FocusOnLoad = true;
        Blocks.Insert(i + 1, next);
    }

    // Yeni blok: odaktaki bloğun altına (odaktaki blok boş metinse onu dönüştür)
    private void InsertBlock(NoteBlockViewModel block)
    {
        int at = _focused != null && Blocks.Contains(_focused) ? Blocks.IndexOf(_focused) + 1 : Blocks.Count;
        if (at == Blocks.Count && Blocks.Count > 0 && Blocks[^1].Type == NoteBlock.TextType && string.IsNullOrWhiteSpace(Blocks[^1].Text))
            at = Blocks.Count - 1; // sondaki boş satırın üstüne koy
        Blocks.Insert(at, Wire(block));
        if (at == Blocks.Count - 1 && block.Type is NoteBlock.ImageType or NoteBlock.AudioType)
            Blocks.Add(Wire(new NoteBlockViewModel(NoteBlock.TextType)));
        if (Blocks[^1].Type != NoteBlock.TextType)
            Blocks.Add(Wire(new NoteBlockViewModel(NoteBlock.TextType)));
        ScheduleAutoSave();
        BlockInserted?.Invoke(block);
    }

    // Başka bir ekrandan (kamera/galeri) dönüşte yerleşim yenilensin, yeni bloğa kaydırılsın
    public event Action<NoteBlockViewModel>? BlockInserted;

    [RelayCommand]
    private void AddBlock(string type)
    {
        AudioService.PlayWaterDrop();
        if (_focused != null && Blocks.Contains(_focused) && _focused.Type != NoteBlock.ImageType && _focused.Type != NoteBlock.AudioType
            && string.IsNullOrWhiteSpace(_focused.Text))
        {
            _focused.Type = type;
            _focused.FocusOnLoad = true;
            BlockFocusRequested?.Invoke(_focused);
            return;
        }
        InsertBlock(new NoteBlockViewModel(type) { FocusOnLoad = true });
    }

    // Sayfa, var olan bir editöre yeniden odaklanabilsin diye
    public event Action<NoteBlockViewModel>? BlockFocusRequested;

    [RelayCommand]
    private async Task AddPhotoAsync()
    {
        foreach (var b in await NoteMediaService.PickPhotosAsync())
            InsertBlock(new NoteBlockViewModel(b));
    }

    [RelayCommand]
    private async Task AddCameraAsync()
    {
        if (await NoteMediaService.CapturePhotoAsync() is { } b)
            InsertBlock(new NoteBlockViewModel(b));
    }

    [RelayCommand]
    private async Task ToggleRecordAsync()
    {
        if (IsRecording)
        {
            IsRecording = false;
            _timer?.Stop();
            if (await NoteMediaService.StopRecordingAsync() is { } b)
            {
                AudioService.PlayComplete();
                InsertBlock(new NoteBlockViewModel(b));
            }
            return;
        }
        NoteMediaService.StopPlayback();
        if (!await NoteMediaService.StartRecordingAsync()) return;
        IsRecording = true;
        RecordingText = string.Format(AppStrings.RecordingFormat, "0:00");
        StartTimer();
    }

    [RelayCommand]
    private void PlayAudio(NoteBlockViewModel block)
    {
        if (block == null || IsRecording) return;
        NoteMediaService.TogglePlay(block.File);
        StartTimer();
    }

    private void StartTimer()
    {
        if (_timer == null)
        {
            _timer = Application.Current!.Dispatcher.CreateTimer();
            _timer.Interval = TimeSpan.FromMilliseconds(250);
            _timer.Tick += (_, _) => Tick();
        }
        _timer.Start();
    }

    private void Tick()
    {
        if (IsRecording)
        {
            RecordingText = string.Format(AppStrings.RecordingFormat, NoteMediaService.FormatSeconds(NoteMediaService.RecordingElapsed.TotalSeconds));
            return;
        }
        if (NoteMediaService.PlayingFile is null) { _timer?.Stop(); UpdatePlayback(); return; }
        UpdatePlayback();
    }

    private void UpdatePlayback()
    {
        var playing = NoteMediaService.PlayingFile;
        foreach (var b in Blocks.Where(b => b.Type == NoteBlock.AudioType))
        {
            b.IsPlaying = b.File == playing;
            b.AudioLabel = b.IsPlaying
                ? $"{NoteMediaService.FormatSeconds(NoteMediaService.PlayingPosition)} / {NoteMediaService.FormatSeconds(b.Seconds)}"
                : string.Format(AppStrings.VoiceNoteFormat, NoteMediaService.FormatSeconds(b.Seconds));
        }
    }

    [RelayCommand]
    private async Task OpenImageAsync(NoteBlockViewModel block)
    {
        if (block == null) return;
        if (!File.Exists(block.ImagePath) || Shell.Current is null) return;
        await Shell.Current.Navigation.PushModalAsync(new Views.ImageViewerPage(block.ImagePath));
    }

    // Blok menüsü: taşı, türünü değiştir, sil
    [RelayCommand]
    private async Task BlockMenuAsync(NoteBlockViewModel block)
    {
        var page = Shell.Current?.CurrentPage;
        if (block == null || page == null) return;
        int i = Blocks.IndexOf(block);
        var options = new List<string>();
        if (i > 0) options.Add(AppStrings.BlockMoveUp);
        if (i < Blocks.Count - 1) options.Add(AppStrings.BlockMoveDown);
        if (block.Type is not (NoteBlock.ImageType or NoteBlock.AudioType))
        {
            if (block.Type != NoteBlock.TextType) options.Add(AppStrings.BlockMakeText);
            if (block.Type != NoteBlock.HeadingType) options.Add(AppStrings.BlockMakeHeading);
            if (block.Type != NoteBlock.BulletType) options.Add(AppStrings.BlockMakeBullet);
            if (block.Type != NoteBlock.CheckType) options.Add(AppStrings.BlockMakeCheck);
        }
        var choice = await page.DisplayActionSheetAsync(AppStrings.BlockMenuTitle, AppStrings.Cancel, AppStrings.BlockDelete, options.ToArray());
        if (choice == null || choice == AppStrings.Cancel) return;

        if (choice == AppStrings.BlockDelete)
        {
            if (block.Type is NoteBlock.ImageType or NoteBlock.AudioType)
            {
                if (NoteMediaService.PlayingFile == block.File) NoteMediaService.StopPlayback();
                NoteMediaService.Delete(block.File);
            }
            Blocks.Remove(block);
            if (Blocks.Count == 0 || Blocks[^1].Type != NoteBlock.TextType)
                Blocks.Add(Wire(new NoteBlockViewModel(NoteBlock.TextType)));
        }
        else if (choice == AppStrings.BlockMoveUp) Blocks.Move(i, i - 1);
        else if (choice == AppStrings.BlockMoveDown) Blocks.Move(i, i + 1);
        else if (choice == AppStrings.BlockMakeText) block.Type = NoteBlock.TextType;
        else if (choice == AppStrings.BlockMakeHeading) block.Type = NoteBlock.HeadingType;
        else if (choice == AppStrings.BlockMakeBullet) block.Type = NoteBlock.BulletType;
        else if (choice == AppStrings.BlockMakeCheck) block.Type = NoteBlock.CheckType;
        AudioService.PlayWaterDrop();
        ScheduleAutoSave();
    }

    // --- Kitap (klasör) seçimi ---
    private void UpdateFolderText()
    {
        var f = _folders.FirstOrDefault(x => x.Id == _folderId);
        FolderText = f?.Name ?? AppStrings.NoFolder;
        FolderColor = f is null ? ThemeService.GetColor("SoftTextDim", Colors.Gray) : Color.FromArgb(f.Color);
    }

    [RelayCommand]
    private async Task PickFolderAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page == null) return;
        var names = new List<string> { AppStrings.NoFolder };
        names.AddRange(_folders.Select(f => f.Name));
        names.Add("+ " + AppStrings.NewFolder);
        var choice = await page.DisplayActionSheetAsync(AppStrings.MoveToFolder, AppStrings.Cancel, null, names.ToArray());
        if (choice == null || choice == AppStrings.Cancel) return;

        if (choice == AppStrings.NoFolder) _folderId = 0;
        else if (choice.StartsWith("+ "))
        {
            var folder = await NotesViewModel.CreateFolderAsync(_databaseService, page, _folders.Count);
            if (folder == null) return;
            _folders.Add(folder);
            _folderId = folder.Id;
        }
        else _folderId = _folders.First(f => f.Name == choice).Id;
        AudioService.PlayWaterDrop();
        UpdateFolderText();
        ScheduleAutoSave();
    }

    // --- Not menüsü: paylaş, arşivle ---
    [RelayCommand]
    private async Task NoteMenuAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page == null) return;
        var archive = _isArchived ? AppStrings.NoteUnarchive : AppStrings.NoteArchive;
        var choice = await page.DisplayActionSheetAsync(AppStrings.NoteMenuTitle, AppStrings.Cancel, null, AppStrings.NoteShare, archive);
        if (choice == AppStrings.NoteShare) await ShareAsync();
        else if (choice == archive)
        {
            _isArchived = !_isArchived;
            ScheduleAutoSave();
            await DoneAsync();
        }
    }

    private async Task ShareAsync()
    {
        var models = Blocks.Select(b => b.ToModel()).ToList();
        var text = (string.IsNullOrWhiteSpace(Title) ? string.Empty : Title.Trim() + "\n\n") + NoteBlock.ToPlainText(models);
        var images = models.Where(b => b.Type == NoteBlock.ImageType).Select(b => new ShareFile(NoteMediaService.PathOf(b.File))).ToList();
        bool hasText = !string.IsNullOrWhiteSpace(text);
        bool sharePhotos = images.Count > 0 && !hasText;
        if (images.Count > 0 && hasText && Shell.Current?.CurrentPage is { } page)
        {
            var pick = await page.DisplayActionSheetAsync(AppStrings.NoteShare, AppStrings.Cancel, null, AppStrings.ShareAsText, AppStrings.ShareAsPhotos);
            if (pick == AppStrings.ShareAsPhotos) sharePhotos = true;
            else if (pick != AppStrings.ShareAsText) return;
        }
        try
        {
            if (sharePhotos)
                await Share.Default.RequestAsync(new ShareMultipleFilesRequest { Title = Title, Files = images });
            else if (hasText)
                await Share.Default.RequestAsync(new ShareTextRequest { Title = Title, Text = text });
        }
        catch { }
    }

    // --- Kaydetme ---
    private string Signature() =>
        string.Join("\u0001", Title ?? string.Empty, ColorKey ?? string.Empty, _folderId, _isArchived, PaperKey, FontKey, _reminderAt?.Ticks ?? 0,
            NoteBlock.Serialize(Blocks.Select(b => b.ToModel())));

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
                await MainThread.InvokeOnMainThreadAsync(PersistAsync);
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
            var signature = Signature();
            if (signature == _savedSignature)
                return;

            var title = Title ?? string.Empty;
            // Sondaki boş metin satırı kaydedilmez
            var models = Blocks.Select(b => b.ToModel()).ToList();
            while (models.Count > 0 && models[^1].Type == NoteBlock.TextType && string.IsNullOrWhiteSpace(models[^1].Text))
                models.RemoveAt(models.Count - 1);

            bool isEmpty = string.IsNullOrWhiteSpace(title) && models.All(b => b.IsTextual && string.IsNullOrWhiteSpace(b.Text));

            if (isEmpty)
            {
                if (_currentNote != null)
                {
                    ReminderService.CancelNoteReminder(_currentNote);
                    await _databaseService.DeleteNoteAsync(_currentNote);
                    _currentNote = null;
                }
            }
            else
            {
                bool isNew = _currentNote is null;
                _currentNote ??= new NoteItem { CreatedAt = DateTime.Now };
                _currentNote.Title = title.Trim();
                _currentNote.BlocksJson = NoteBlock.Serialize(models);
                _currentNote.Content = NoteBlock.ToPlainText(models);
                _currentNote.ColorKey = ColorKey ?? string.Empty;
                _currentNote.FolderId = _folderId;
                _currentNote.IsArchived = _isArchived;
                _currentNote.PaperKey = PaperKey ?? string.Empty;
                _currentNote.FontKey = FontKey ?? string.Empty;
                _currentNote.ReminderAt = _reminderAt;
                _currentNote.UpdatedAt = DateTime.Now;
                await _databaseService.SaveNoteAsync(_currentNote);
                await ReminderService.ScheduleNoteReminderAsync(_currentNote);
                if (isNew)
                    GardenService.RegisterNoteCreated();
            }

            _savedSignature = signature;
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
        if (IsRecording) await ToggleRecordAsync();
        NoteMediaService.StopPlayback();
        bool changed = Signature() != _savedSignature;
        await PersistAsync();
        if (changed)
            AudioService.PlayWaterDrop();
        await Shell.Current.GoToAsync("..");
    }
}

// Parşömen/yazı tipi seçicideki kutucuk
public partial class NoteStyleOption(string key, string name, int cost, bool owned) : ObservableObject
{
    public string Key { get; } = key;
    public string Name { get; } = name;
    public bool IsLocked { get; } = !owned;
    public string CostText { get; } = cost.ToString();
    public IDrawable? Preview { get; init; }
    public string? FontFamily { get; init; }
    public double PreviewSize { get; init; } = 24;

    [ObservableProperty] private bool _isSelected;
}
