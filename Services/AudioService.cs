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

    // --- Şelale ambiyans sesi ---

    public static async Task StartAmbientAsync()
    {
        if (!SettingsService.AmbientEnabled)
            return;

        try
        {
            if (_ambientPlayer == null)
            {
                _ambientPlayer = await CreatePlayerAsync("ambient_waterfall.wav");
                if (_ambientPlayer == null)
                    return;
                _ambientPlayer.Loop = true;
                _ambientPlayer.Volume = 0.6;
            }

            if (!_ambientPlayer.IsPlaying)
                _ambientPlayer.Play();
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
