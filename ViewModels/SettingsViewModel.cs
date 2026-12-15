using DriverMaster.Models;
using DriverMaster.Services;
using System.Windows;
using System.Windows.Media;

namespace DriverMaster.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly AppState _state;
    private readonly Action<bool> _animationsChanged;
    private bool _autoStart;
    private bool _checkUpdatesAtStartup;
    private bool _enableAnimations;
    private bool _createRestorePointBeforeInstall;
    private bool _notifications;
    private string _theme;
    private string _backupFolder;
    private string _downloadFolder;
    private string _statusText = "Настройки сохраняются автоматически.";

    public bool AutoStart { get => _autoStart; set { if (SetProperty(ref _autoStart, value)) { Save(); try { SystemToolsService.SetAutoStart(value); } catch (Exception ex) { StatusText = "Не удалось изменить автозапуск: " + ex.Message; } } } }
    public bool CheckUpdatesAtStartup { get => _checkUpdatesAtStartup; set { if (SetProperty(ref _checkUpdatesAtStartup, value)) Save(); } }
    public bool EnableAnimations { get => _enableAnimations; set { if (SetProperty(ref _enableAnimations, value)) { _animationsChanged(value); Save(); } } }
    public bool CreateRestorePointBeforeInstall { get => _createRestorePointBeforeInstall; set { if (SetProperty(ref _createRestorePointBeforeInstall, value)) Save(); } }
    public bool Notifications { get => _notifications; set { if (SetProperty(ref _notifications, value)) Save(); } }
    public string Theme { get => _theme; set { if (SetProperty(ref _theme, value)) { ApplyTheme(value); Save(); } } }
    public string BackupFolder { get => _backupFolder; set { if (SetProperty(ref _backupFolder, value)) Save(); } }
    public string DownloadFolder { get => _downloadFolder; set { if (SetProperty(ref _downloadFolder, value)) Save(); } }
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public string Language => "Русский";

    public SettingsViewModel(AppState state, Action<bool> animationsChanged)
    {
        _state = state;
        _animationsChanged = animationsChanged;
        var s = state.Settings;
        _autoStart = s.AutoStart;
        _checkUpdatesAtStartup = s.CheckUpdatesAtStartup;
        _enableAnimations = s.EnableAnimations;
        _createRestorePointBeforeInstall = s.CreateRestorePointBeforeInstall;
        _notifications = s.Notifications;
        _theme = s.Theme;
        _backupFolder = s.BackupFolder;
        _downloadFolder = s.DownloadFolder;
        ApplyTheme(_theme);
        _animationsChanged(_enableAnimations);
    }

    private static void ApplyTheme(string theme)
    {
        var accent = (Color)ColorConverter.ConvertFromString(theme == "Тёмная" ? "#71839E" : "#9B6DFF");
        var light = (Color)ColorConverter.ConvertFromString(theme == "Тёмная" ? "#AAB9D0" : "#B58AFF");
        Application.Current.Resources["AccentBrush"] = new SolidColorBrush(accent);
        Application.Current.Resources["AccentLightBrush"] = new SolidColorBrush(light);
    }

    private void Save()
    {
        _state.Settings.AutoStart = AutoStart;
        _state.Settings.CheckUpdatesAtStartup = CheckUpdatesAtStartup;
        _state.Settings.EnableAnimations = EnableAnimations;
        _state.Settings.CreateRestorePointBeforeInstall = CreateRestorePointBeforeInstall;
        _state.Settings.Notifications = Notifications;
        _state.Settings.Theme = Theme;
        _state.Settings.BackupFolder = BackupFolder;
        _state.Settings.DownloadFolder = DownloadFolder;
        try { _state.SettingsService.Save(_state.Settings); StatusText = "Настройки сохранены."; }
        catch (Exception ex) { StatusText = "Не удалось сохранить настройки: " + ex.Message; }
    }
}
