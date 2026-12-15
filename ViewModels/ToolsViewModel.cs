using System.Windows;
using System.Windows.Input;
using DriverMaster.Helpers;
using Microsoft.Win32;

namespace DriverMaster.ViewModels;

public class ToolsViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private string _systemSummary = "";
    private string _statusMessage = "Выберите системный инструмент для выполнения операции.";
    private bool _isBusy;

    public string SystemSummary { get => _systemSummary; set => SetProperty(ref _systemSummary, value); }
    public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }
    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }

    public ICommand CreateRestorePointCommand { get; }
    public ICommand BackupDriversCommand { get; }
    public ICommand RestoreDriversCommand { get; }
    public ICommand RefreshSystemInfoCommand { get; }
    public ICommand OpenDevicesCommand { get; }
    public ICommand ExportDriversCommand { get; }

    public ToolsViewModel(MainViewModel main)
    {
        _main = main;
        SystemSummary = _main.ToolsService.GetSystemSummary();

        CreateRestorePointCommand = new RelayCommand(async _ =>
        {
            if (MessageBox.Show("Создать точку восстановления Windows сейчас?", "Подтверждение",
                MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            IsBusy = true;
            StatusMessage = "Создание точки восстановления Windows...";
            var res = await _main.ToolsService.CreateRestorePointAsync("DriverMaster — ручная точка восстановления");
            StatusMessage = res.message;
            IsBusy = false;
            MessageBox.Show(res.message, "Точка восстановления", MessageBoxButton.OK,
                res.success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }, _ => !IsBusy);

        BackupDriversCommand = new RelayCommand(async _ =>
        {
            if (MessageBox.Show($"Выполнить резервное копирование всех сторонних драйверов в папку:\n{_main.Settings.BackupFolder}?",
                "Резервное копирование", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            IsBusy = true;
            StatusMessage = "Экспорт драйверов системы (pnputil)...";
            var res = await _main.ToolsService.BackupDriversAsync(_main.Settings.BackupFolder);
            StatusMessage = res.message;
            IsBusy = false;
            MessageBox.Show(res.message, "Резервное копирование", MessageBoxButton.OK,
                res.success ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }, _ => !IsBusy);

        RestoreDriversCommand = new RelayCommand(async _ =>
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Выберите папку с резервной копией драйверов (Backup_...)",
                InitialDirectory = _main.Settings.BackupFolder
            };
            if (dlg.ShowDialog() != true) return;

            if (MessageBox.Show($"Восстановить драйверы из папки:\n{dlg.FolderName}?\n\nЭто установит все INF-пакеты из выбранного архива.",
                "Предупреждение безопасности", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            IsBusy = true;
            StatusMessage = "Восстановление драйверов...";
            var res = await _main.ToolsService.RestoreDriversAsync(dlg.FolderName);
            StatusMessage = res.message;
            IsBusy = false;
            MessageBox.Show(res.message, "Восстановление драйверов", MessageBoxButton.OK, MessageBoxImage.Information);
        }, _ => !IsBusy);

        RefreshSystemInfoCommand = new RelayCommand(_ =>
        {
            SystemSummary = _main.ToolsService.GetSystemSummary();
            StatusMessage = "Информация о системе и версии Windows обновлена.";
        });

        OpenDevicesCommand = new RelayCommand(_ => _main.Navigate("Devices"));

        ExportDriversCommand = new RelayCommand(async _ =>
        {
            await _main.DevicesVM.EnsureLoadedAsync();
            var dlg = new SaveFileDialog
            {
                Title = "Экспорт списка драйверов",
                Filter = "CSV файл (Excel)|*.csv",
                FileName = $"DriverMaster_Drivers_{DateTime.Now:yyyyMMdd}.csv"
            };
            if (dlg.ShowDialog() == true)
            {
                _main.ToolsService.ExportDevicesToCsv(_main.DevicesVM.GetAllDevices(), dlg.FileName);
                StatusMessage = $"Список драйверов экспортирован: {dlg.FileName}";
                MessageBox.Show(StatusMessage, "Экспорт завершён", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        });
    }
}
