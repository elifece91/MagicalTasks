using Plugin.Maui.Audio;

namespace ToDoListApp.Services;

public static class AudioService
{
    public static async void PlayWaterDrop()
    {
        try
        {
            // Resources/Raw klasöründeki drop.mp3 dosyasını okur
            var stream = await FileSystem.OpenAppPackageFileAsync("drop.mp3");
            var player = AudioManager.Current.CreatePlayer(stream);
            player.Play();
        }
        catch
        {
            // Ses dosyası henüz yüklenmediyse sessizce devam eder (hata vermez)
        }
    }
}
