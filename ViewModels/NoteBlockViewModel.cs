using CommunityToolkit.Mvvm.ComponentModel;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

// Editördeki tek bir blok
public partial class NoteBlockViewModel : ObservableObject
{
    public NoteBlockViewModel(NoteBlock b)
    {
        _type = b.Type;
        _text = b.Text;
        _isChecked = b.Checked;
        File = b.File;
        Seconds = b.Seconds;
        Aspect = b.Aspect <= 0 ? 1.33 : b.Aspect;
        _audioLabel = string.Format(AppStrings.VoiceNoteFormat, NoteMediaService.FormatSeconds(Seconds));
    }

    public NoteBlockViewModel(string type) : this(new NoteBlock { Type = type }) { }

    public string File { get; }
    public double Seconds { get; }
    public double Aspect { get; }

    // Sayfa yüklenince bu bloğa odaklan (yeni eklenen madde)
    public bool FocusOnLoad { get; set; }

    public event Action<NoteBlockViewModel>? Changed;
    // Enter'a basıldı: (blok, satır sonu sonrası kalan metin, liste bitti mi)
    public event Action<NoteBlockViewModel, string, bool>? SplitRequested;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBullet), nameof(IsCheck), nameof(IsHeading), nameof(FontSize), nameof(FontAttr), nameof(Placeholder))]
    private string _type;

    [ObservableProperty]
    private string _text;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TextOpacity))]
    private bool _isChecked;

    [ObservableProperty] private bool _isPlaying;
    [ObservableProperty] private string _audioLabel;

    public bool IsBullet => Type == NoteBlock.BulletType;
    public bool IsCheck => Type == NoteBlock.CheckType;
    public bool IsHeading => Type == NoteBlock.HeadingType;
    public bool IsListItem => IsBullet || IsCheck;

    public double FontSize => Math.Round((IsHeading ? 23 : 16) * _fontScale, 1);

    // Notun yazı tipi
    [ObservableProperty] private string? _fontFamily;
    private double _fontScale = 1;
    public void ApplyFont(string? family, double scale)
    {
        FontFamily = family;
        if (Math.Abs(_fontScale - scale) > 0.001)
        {
            _fontScale = scale;
            OnPropertyChanged(nameof(FontSize));
        }
    }
    public FontAttributes FontAttr => IsHeading ? FontAttributes.Bold : FontAttributes.None;
    public double TextOpacity => IsCheck && IsChecked ? 0.5 : 1.0;
    public string Placeholder => Type switch
    {
        NoteBlock.HeadingType => AppStrings.BlockHeading,
        NoteBlock.BulletType or NoteBlock.CheckType => string.Empty,
        _ => AppStrings.NoteContentPlaceholder,
    };

    public string ImagePath => NoteMediaService.PathOf(File);
    // Görünen yükseklik: ekran genişliğine (≈330) göre en-boy oranından
    public double ImageHeight => Math.Clamp(330 / Aspect, 140, 440);

    private bool _splitting;

    partial void OnTextChanged(string value)
    {
        if (!_splitting && Type != NoteBlock.TextType && value.Contains('\n'))
        {
            _splitting = true;
            int i = value.IndexOf('\n');
            string before = value[..i], after = value[(i + 1)..];
            bool endList = IsListItem && string.IsNullOrWhiteSpace(before);
            Text = before;
            _splitting = false;
            SplitRequested?.Invoke(this, after, endList);
        }
        Changed?.Invoke(this);
    }

    partial void OnIsCheckedChanged(bool value)
    {
        if (value) AudioService.PlayWaterDrop();
        Changed?.Invoke(this);
    }

    partial void OnTypeChanged(string value) => Changed?.Invoke(this);

    public NoteBlock ToModel() => new()
    {
        Type = Type,
        Text = Type is NoteBlock.ImageType or NoteBlock.AudioType ? string.Empty : Text ?? string.Empty,
        Checked = IsCheck && IsChecked,
        File = File,
        Seconds = Seconds,
        Aspect = Type == NoteBlock.ImageType ? Aspect : 0,
    };
}

// Satırda fotoğraf/ses/metin şablonu seçimi
public sealed class NoteBlockTemplateSelector : DataTemplateSelector
{
    public DataTemplate? TextTemplate { get; set; }
    public DataTemplate? ImageTemplate { get; set; }
    public DataTemplate? AudioTemplate { get; set; }

    protected override DataTemplate OnSelectTemplate(object item, BindableObject container) =>
        (item as NoteBlockViewModel)?.Type switch
        {
            NoteBlock.ImageType => ImageTemplate!,
            NoteBlock.AudioType => AudioTemplate!,
            _ => TextTemplate!,
        };
}
