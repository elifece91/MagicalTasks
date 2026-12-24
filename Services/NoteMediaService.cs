using Microsoft.Maui.Graphics.Platform;
using Plugin.Maui.Audio;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;

namespace ToDoListApp.Services;

// Notlardaki fotoğraf ve ses kayıtları: uygulamanın kendi klasöründe (note_media) saklanır
public static class NoteMediaService
{
    public static string Folder
    {
        get
        {
            var dir = Path.Combine(FileSystem.AppDataDirectory, "note_media");
            Directory.CreateDirectory(dir);
            return dir;
        }
    }

    public static string PathOf(string file) => Path.Combine(Folder, file);

    private static readonly MediaPickerOptions PhotoOptions = new()
    {
        MaximumWidth = 1600,
        MaximumHeight = 1600,
        CompressionQuality = 85,
        RotateImage = true,
        Title = AppStrings.NotePhoto,
    };

    // Galeriden fotoğraflar (birden fazla seçilebilir)
    public static async Task<List<NoteBlock>> PickPhotosAsync()
    {
        var result = new List<NoteBlock>();
        try
        {
            var files = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
            {
                MaximumWidth = PhotoOptions.MaximumWidth,
                MaximumHeight = PhotoOptions.MaximumHeight,
                CompressionQuality = PhotoOptions.CompressionQuality,
                RotateImage = true,
                SelectionLimit = 10,
                Title = PhotoOptions.Title,
            });
            foreach (var f in files ?? [])
                if (await SavePhotoAsync(f) is { } b) result.Add(b);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await ShowErrorAsync();
        }
        return result;
    }

    public static async Task<NoteBlock?> CapturePhotoAsync()
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported) return null;
            if (await Permissions.RequestAsync<Permissions.Camera>() != PermissionStatus.Granted)
            {
                await ShowPermissionAsync(AppStrings.CameraPermissionText);
                return null;
            }
            var f = await MediaPicker.Default.CapturePhotoAsync(PhotoOptions);
            return f is null ? null : await SavePhotoAsync(f);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await ShowErrorAsync();
            return null;
        }
    }

    private static async Task<NoteBlock?> SavePhotoAsync(FileResult file)
    {
        var name = $"img_{Guid.NewGuid():N}.jpg";
        var path = PathOf(name);
        await using (var src = await file.OpenReadAsync())
        await using (var dst = File.Create(path))
            await src.CopyToAsync(dst);

        double aspect = 1.33;
        try
        {
            await using var s = File.OpenRead(path);
            using var img = PlatformImage.FromStream(s);
            if (img.Height > 0) aspect = Math.Clamp(img.Width / img.Height, 0.4, 3.0);
        }
        catch { }
        return new NoteBlock { Type = NoteBlock.ImageType, File = name, Aspect = aspect };
    }

    // --- Ses kaydı ---
    private static IAudioRecorder? _recorder;
    private static string? _recordingFile;
    private static DateTime _recordStart;

    public static bool IsRecording => _recorder?.IsRecording == true;
    public static TimeSpan RecordingElapsed => IsRecording ? DateTime.Now - _recordStart : TimeSpan.Zero;

    public static async Task<bool> StartRecordingAsync()
    {
        if (await Permissions.RequestAsync<Permissions.Microphone>() != PermissionStatus.Granted)
        {
            await ShowPermissionAsync(AppStrings.MicPermissionText);
            return false;
        }
        try
        {
            AudioService.PauseAmbientForRecording();
            _recorder = AudioManager.Current.CreateRecorder();
            _recordingFile = $"rec_{Guid.NewGuid():N}.wav";
            await _recorder.StartAsync(PathOf(_recordingFile), new AudioRecorderOptions
            {
                Encoding = Plugin.Maui.Audio.Encoding.Wav,
                SampleRate = 22050,
                Channels = ChannelType.Mono,
                BitDepth = BitDepth.Pcm16bit,
            });
            _recordStart = DateTime.Now;
            return true;
        }
        catch
        {
            _recorder = null;
            AudioService.ResumeAmbientAfterRecording();
            await ShowErrorAsync();
            return false;
        }
    }

    public static async Task<NoteBlock?> StopRecordingAsync()
    {
        if (_recorder is null || _recordingFile is null) return null;
        var seconds = (DateTime.Now - _recordStart).TotalSeconds;
        try { await _recorder.StopAsync(); } catch { }
        _recorder = null;
        AudioService.ResumeAmbientAfterRecording();
        var file = _recordingFile;
        _recordingFile = null;
        if (!File.Exists(PathOf(file)) || seconds < 0.5)
        {
            Delete(file);
            return null;
        }
        return new NoteBlock { Type = NoteBlock.AudioType, File = file, Seconds = Math.Round(seconds, 1) };
    }

    // --- Ses çalma (aynı anda tek kayıt çalar) ---
    private static IAudioPlayer? _player;
    private static string? _playingFile;
    public static event Action? PlaybackChanged;

    public static string? PlayingFile => _player?.IsPlaying == true ? _playingFile : null;
    public static double PlayingPosition => _player?.CurrentPosition ?? 0;

    public static void TogglePlay(string file)
    {
        if (_playingFile == file && _player?.IsPlaying == true)
        {
            StopPlayback();
            return;
        }
        StopPlayback();
        try
        {
            var stream = File.OpenRead(PathOf(file));
            var player = AudioManager.Current.CreatePlayer(stream);
            _player = player;
            _playingFile = file;
            // Stop() de PlaybackEnded tetikler: yalnız hâlâ çalan oynatıcı için durdur (sonsuz döngü olmasın)
            player.PlaybackEnded += (_, _) => MainThread.BeginInvokeOnMainThread(() =>
            {
                if (ReferenceEquals(_player, player)) StopPlayback();
            });
            player.Play();
        }
        catch
        {
            _player = null;
            _playingFile = null;
        }
        PlaybackChanged?.Invoke();
    }

    public static void StopPlayback()
    {
        var player = _player;
        _player = null;
        if (player != null)
        {
            try { player.Stop(); player.Dispose(); } catch { }
        }
        _playingFile = null;
        PlaybackChanged?.Invoke();
    }

    public static void Delete(string? file)
    {
        if (string.IsNullOrEmpty(file)) return;
        try { File.Delete(PathOf(file)); } catch { }
    }

    // Not silinince dosyaları da silinir
    public static void DeleteFilesOf(NoteItem note)
    {
        foreach (var b in note.Blocks)
            if (!string.IsNullOrEmpty(b.File)) Delete(b.File);
    }

    public static string FormatSeconds(double s)
    {
        var t = TimeSpan.FromSeconds(Math.Max(0, s));
        return t.TotalHours >= 1 ? t.ToString(@"h\:mm\:ss") : t.ToString(@"m\:ss");
    }

    private static Task ShowErrorAsync() =>
        Shell.Current?.CurrentPage?.DisplayAlertAsync(AppStrings.NoteMediaErrorTitle, AppStrings.NoteMediaErrorText, AppStrings.Ok) ?? Task.CompletedTask;

    private static Task ShowPermissionAsync(string text) =>
        Shell.Current?.CurrentPage?.DisplayAlertAsync(AppStrings.PermissionTitle, text, AppStrings.Ok) ?? Task.CompletedTask;
}
