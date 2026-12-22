using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ToDoListApp.Models;
using ToDoListApp.Resources.Strings;
using ToDoListApp.Services;

namespace ToDoListApp.ViewModels;

public partial class SettingsViewModel : ObservableObject
{
    private readonly DatabaseService _databaseService;
    private readonly BackupService _backupService;
    private bool _isLoading;

    [ObservableProperty]
    private bool _soundEffectsEnabled;

    [ObservableProperty]
    private bool _ambientEnabled;

    [ObservableProperty]
    private IReadOnlyList<AmbientOption> _ambientOptions = [];

    [ObservableProperty]
    private double _ambientVolume;

    [ObservableProperty]
    private bool _effectsEnabled;

    [ObservableProperty]
    private bool _dailyReminderEnabled;

    [ObservableProperty]
    private TimeSpan _dailyReminderTime;

    [ObservableProperty]
    private bool _isBusy;

    // Tema seçici: her tema için yuvarlak renk örneği
    public IReadOnlyList<ThemeOption> Themes { get; } = ThemeService.Themes
        .Select(t => new ThemeOption(t))
        .ToList();

    [RelayCommand]
    private Task SelectThemeAsync(ThemeOption option) => GardenService.PickThemeAsync(option.Theme);

    public string VersionText => string.Format(AppStrings.VersionFormat, AppInfo.Current.VersionString);

    public SettingsViewModel(DatabaseService databaseService, BackupService backupService)
    {
        _databaseService = databaseService;
        _backupService = backupService;
    }

    public void Load()
    {
        PlayerNameText = $"{AppStrings.PlayerNameSetting}: {SettingsService.DisplayName}";
        _isLoading = true;
        SoundEffectsEnabled = SettingsService.SoundEffectsEnabled;
        AmbientEnabled = SettingsService.AmbientEnabled;
        AmbientVolume = SettingsService.AmbientVolume;
        EffectsEnabled = EffectService.Enabled;
        LoadAmbientOptions();
        DailyReminderEnabled = SettingsService.DailyReminderEnabled;
        DailyReminderTime = SettingsService.DailyReminderTime;
        _isLoading = false;
    }

    partial void OnSoundEffectsEnabledChanged(bool value)
    {
        if (_isLoading) return;
        SettingsService.SoundEffectsEnabled = value;
        AudioService.PlayWaterDrop();
    }

    partial void OnAmbientEnabledChanged(bool value)
    {
        if (_isLoading) return;
        SettingsService.AmbientEnabled = value;
        if (value)
            _ = AudioService.StartAmbientAsync();
        else
            AudioService.StopAmbient();
    }

    private void LoadAmbientOptions()
    {
        var current = AmbientSound.Get(SettingsService.AmbientSound).Key;
        AmbientOptions = AmbientSound.All.Select(s => new AmbientOption(s, s.Key == current)).ToList();
    }

    [RelayCommand]
    private async Task PickAmbientAsync(AmbientOption option)
    {
        if (option == null) return;
        if (!SettingsService.AmbientEnabled)
            AmbientEnabled = true; // ses seçilince çalmaya başlasın
        await AudioService.ChangeAmbientAsync(option.Sound.Key);
        LoadAmbientOptions();
    }

    partial void OnEffectsEnabledChanged(bool value)
    {
        if (_isLoading) return;
        EffectService.Enabled = value;
    }

    partial void OnAmbientVolumeChanged(double value)
    {
        if (_isLoading) return;
        AudioService.SetAmbientVolume(value);
    }

    partial void OnDailyReminderEnabledChanged(bool value)
    {
        if (_isLoading) return;
        _ = ApplyDailyReminderAsync(value);
    }

    partial void OnDailyReminderTimeChanged(TimeSpan value)
    {
        if (_isLoading) return;
        SettingsService.DailyReminderTime = value;
        _ = RefreshDailyReminderAsync();
    }

    private async Task ApplyDailyReminderAsync(bool enable)
    {
        if (enable && !await ReminderService.EnsurePermissionAsync())
        {
            // İzin verilmediyse anahtarı geri kapat
            _isLoading = true;
            DailyReminderEnabled = false;
            _isLoading = false;
            if (Shell.Current != null)
                await Shell.Current.DisplayAlertAsync(AppStrings.DailyReminder, AppStrings.NotificationsDenied, AppStrings.Ok);
            return;
        }

        SettingsService.DailyReminderEnabled = enable;
        await RefreshDailyReminderAsync();
    }

    private async Task RefreshDailyReminderAsync()
    {
        var tasks = await _databaseService.GetTasksAsync();
        await ReminderService.RefreshDailyReminderAsync(tasks);
    }

    [RelayCommand]
    private async Task ExportAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            await _backupService.ExportAsync();
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlertAsync(AppStrings.Backup, ex.Message, AppStrings.Ok);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ImportAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        try
        {
            var data = await _backupService.PickBackupAsync();
            if (data == null)
                return; // Vazgeçildi

            bool confirm = await Shell.Current.DisplayAlertAsync(
                AppStrings.ImportConfirmTitle,
                string.Format(AppStrings.ImportConfirmFormat, data.Tasks.Count, data.Notes.Count),
                AppStrings.Continue, AppStrings.Cancel);

            if (!confirm)
                return;

            await _backupService.RestoreAsync(data);
            AudioService.PlayComplete();
            await Shell.Current.DisplayAlertAsync(AppStrings.Backup, AppStrings.ImportSuccess, AppStrings.Ok);
        }
        catch (Exception ex)
        {
            var message = ex is InvalidDataException ? AppStrings.ImportFailed : ex.Message;
            await Shell.Current.DisplayAlertAsync(AppStrings.Backup, message, AppStrings.Ok);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [ObservableProperty] private string _playerNameText = string.Empty;

    [RelayCommand]
    private async Task ChangeNameAsync()
    {
        var page = Shell.Current?.CurrentPage;
        if (page == null) return;
        var name = await page.DisplayPromptAsync(AppStrings.PlayerNameSetting, AppStrings.NamePromptText,
            AppStrings.Save, AppStrings.Cancel, AppStrings.StoryNamePlaceholder, maxLength: 20, initialValue: SettingsService.PlayerName);
        if (name is null) return;
        SettingsService.PlayerName = name;
        PlayerNameText = $"{AppStrings.PlayerNameSetting}: {SettingsService.DisplayName}";
    }

    [RelayCommand]
    private Task RateAsync() => ReviewService.OpenStorePageAsync();

    [RelayCommand]
    private async Task ShowIntroAsync()
    {
        await Shell.Current.Navigation.PushModalAsync(new Views.OnboardingPage());
    }
}
