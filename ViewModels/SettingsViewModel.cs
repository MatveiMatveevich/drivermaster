using System.Windows;
using System.Windows.Input;
using DriverMaster.Helpers;
using DriverMaster.Models;
using Microsoft.Win32;

namespace DriverMaster.ViewModels;

public class SettingsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    public AppSettings Settings => _main.Settings;

    public List<string> Themes { get; } = new() { "Фиолетовая (DriverMaster)", "Тёмная графитовая" };
    public List<string> Languages { get; } = new() { "Русский", "English (Системный)" };

    public ICommand SaveCommand { get; }
    public ICommand BrowseBackupFolderCommand { get; }
    public ICommand BrowseDownloadFolderCommand { get; }

    public SettingsViewModel(MainViewModel main)
    {
        _main = main;
        SaveCommand = new RelayCommand(_ =>
        {
            _main.SettingsService.Save(Settings);
            _main.ToolsService.SetAutoStart(Settings.AutoStart);
            MessageBox.Show("Настройки DriverMaster успешно сохранены.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
        });

        BrowseBackupFolderCommand = new RelayCommand(_ =>
        {
            var dlg = new OpenFolderDialog { InitialDirectory = Settings.BackupFolder };
            if (dlg.ShowDialog() == true)
            {
                Settings.BackupFolder = dlg.FolderName;
                OnPropertyChanged(nameof(Settings));
            }
        });

        BrowseDownloadFolderCommand = new RelayCommand(_ =>
        {
            var dlg = new OpenFolderDialog { InitialDirectory = Settings.DownloadFolder };
            if (dlg.ShowDialog() == true)
            {
                Settings.DownloadFolder = dlg.FolderName;
                OnPropertyChanged(nameof(Settings));
            }
        });
    }
}
