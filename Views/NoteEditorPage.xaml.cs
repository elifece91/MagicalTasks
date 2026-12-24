using System.Runtime.CompilerServices;
using ToDoListApp.Services;
using ToDoListApp.ViewModels;

namespace ToDoListApp.Views;

public partial class NoteEditorPage : ContentPage
{
    private readonly NoteEditorViewModel _viewModel;
    // Hangi bloğun hangi editörde gösterildiği (yeniden odaklanmak için)
    private readonly ConditionalWeakTable<NoteBlockViewModel, Editor> _editors = new();

    public NoteEditorPage(NoteEditorViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        viewModel.BlockFocusRequested += block =>
        {
            if (_editors.TryGetValue(block, out var editor))
                Dispatcher.Dispatch(() => editor.Focus());
        };
        viewModel.BlockInserted += block => Dispatcher.DispatchDelayed(TimeSpan.FromMilliseconds(150), async () =>
        {
            (BlockStack as IView).InvalidateMeasure();
            (BlockColumn as IView).InvalidateMeasure();
            int i = viewModel.Blocks.IndexOf(block);
            if (i >= 0 && i < BlockStack.Children.Count && BlockStack.Children[i] is Element el && block.Type is Models.NoteBlock.ImageType or Models.NoteBlock.AudioType)
            {
                await Task.Delay(80);
                await BlockScroll.ScrollToAsync(el, ScrollToPosition.MakeVisible, true);
            }
        });
        viewModel.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(NoteEditorViewModel.IsRecording) && viewModel.IsRecording)
                _ = PulseRecDotAsync();
        };
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.Attach();
        KeyboardService.HeightChanged += OnKeyboardChanged;
        OnKeyboardChanged(KeyboardService.Height);
    }

    // Klavye açılınca araç çubuğu klavyenin üstüne çıkar
    private void OnKeyboardChanged(double height) =>
        Dispatcher.Dispatch(() => EditorRoot.Padding = new Thickness(16, 14, 16, 10 + height));

    // Yeni eklenen maddeye odaklan
    private void OnBlockEditorLoaded(object? sender, EventArgs e)
    {
        if (sender is not Editor editor || editor.BindingContext is not NoteBlockViewModel block) return;
        _editors.AddOrUpdate(block, editor);
        if (block.FocusOnLoad)
        {
            block.FocusOnLoad = false;
            Dispatcher.Dispatch(async () =>
            {
                editor.Focus();
                editor.CursorPosition = editor.Text?.Length ?? 0;
                await BlockScroll.ScrollToAsync(editor, ScrollToPosition.MakeVisible, true);
            });
        }
    }

    private void OnBlockEditorFocused(object? sender, FocusEventArgs e)
    {
        if (sender is Editor { BindingContext: NoteBlockViewModel block } editor)
        {
            _editors.AddOrUpdate(block, editor);
            _viewModel.SetFocused(block);
        }
    }

    // Kayıt sırasında kırmızı nokta yanıp söner
    private async Task PulseRecDotAsync()
    {
        while (_viewModel.IsRecording)
        {
            await RecDot.FadeToAsync(0.2, 500);
            await RecDot.FadeToAsync(1, 500);
        }
    }

    // Android geri tuşu / geri hareketi: önce kaydet, sonra dön
    protected override bool OnBackButtonPressed()
    {
        _viewModel.DoneCommand.Execute(null);
        return true;
    }

    // Sayfa başka bir yolla kapanırsa (ör. sekme değişimi) yazılanlar yine kaydedilsin
    protected override async void OnDisappearing()
    {
        base.OnDisappearing();
        _viewModel.Detach();
        KeyboardService.HeightChanged -= OnKeyboardChanged;
        await _viewModel.PersistAsync();
    }
}
