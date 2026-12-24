using Plugin.Maui.Audio;

namespace ToDoListApp.Services;

// Uygulamadaki tüm sesler. Oynatıcılar bir kez oluşturulup tekrar kullanılır (bellek sızıntısı olmaz).
public static class AudioService
{
    private static IAudioPlayer? _dropPlayer;
    private static IAudioPlayer? _completePlayer;
    private static IAudioPlayer? _ambientPlayer;
    private static readonly SemaphoreSlim _lock = new(1, 1);

    public static void PlayWaterDrop() => _ = PlayEffectAsync("drop.wav", isComplete: false);

    public static void PlayComplete() => _ = PlayEffectAsync("complete.wav", isComplete: true);

    private static async Task PlayEffectAsync(string file, bool isComplete)
    {
        if (!SettingsService.SoundEffectsEnabled)
            return;

        try
        {
            var player = isComplete ? _completePlayer : _dropPlayer;
            if (player == null)
            {
                player = await CreatePlayerAsync(file);
                if (isComplete) _completePlayer = player;
                else _dropPlayer = player;
            }

            if (player == null)
                return;

            if (player.IsPlaying)
                player.Stop();
            player.Seek(0);
            player.Play();
        }
        catch
        {
            // Ses çalınamazsa uygulama çalışmaya devam eder
        }
    }

    // --- Ortam sesi (dere, yağmur, gece ormanı, rüzgâr, peri çanları) ---
    private static string? _ambientFile;

    public static async Task StartAmbientAsync()
    {
        if (!SettingsService.AmbientEnabled)
            return;

        try
        {
            var file = Models.AmbientSound.Get(SettingsService.AmbientSound).File;
            if (_ambientPlayer != null && _ambientFile != file)
            {
                _ambientPlayer.Stop();
                _ambientPlayer.Dispose();
                _ambientPlayer = null;
            }
            if (_ambientPlayer == null)
            {
                _ambientPlayer = await CreatePlayerAsync(file);
                if (_ambientPlayer == null)
                    return;
                _ambientFile = file;
                _ambientPlayer.Loop = true;
            }
            _ambientPlayer.Volume = SettingsService.AmbientVolume;

            if (!_ambientPlayer.IsPlaying)
                _ambientPlayer.Play();
        }
        catch
        {
        }
    }

    public static async Task ChangeAmbientAsync(string key)
    {
        SettingsService.AmbientSound = key;
        await StartAmbientAsync();
    }

    public static void SetAmbientVolume(double volume)
    {
        SettingsService.AmbientVolume = Math.Clamp(volume, 0, 1);
        try
        {
            if (_ambientPlayer != null)
                _ambientPlayer.Volume = SettingsService.AmbientVolume;
        }
        catch
        {
        }
    }

    // Uygulama arka plana geçince sesi duraklat
    public static void PauseAmbient()
    {
        try
        {
            if (_ambientPlayer?.IsPlaying == true)
                _ambientPlayer.Pause();
        }
        catch
        {
        }
    }

    // Ses kaydı sırasında ortam sesi kayda karışmasın
    private static bool _pausedForRecording;

    public static void PauseAmbientForRecording()
    {
        _pausedForRecording = _ambientPlayer?.IsPlaying == true;
        PauseAmbient();
    }

    public static void ResumeAmbientAfterRecording()
    {
        if (!_pausedForRecording) return;
        _pausedForRecording = false;
        try { _ambientPlayer?.Play(); } catch { }
    }

    public static void StopAmbient()
    {
        try
        {
            _ambientPlayer?.Stop();
        }
        catch
        {
        }
    }

    private static async Task<IAudioPlayer?> CreatePlayerAsync(string file)
    {
        await _lock.WaitAsync();
        try
        {
            // Resources/Raw klasöründeki dosyayı okur
            var stream = await FileSystem.OpenAppPackageFileAsync(file);
            return AudioManager.Current.CreatePlayer(stream);
        }
        catch
        {
            return null;
        }
        finally
        {
            _lock.Release();
        }
    }
}
