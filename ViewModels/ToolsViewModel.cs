using System.Windows;
using Microsoft.Win32;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class ToolsViewModel : ObservableObject
{
    private readonly AppState _state;
    private string _statusText = "Системные операции выполняются штатными средствами Windows и могут запросить права администратора.";
    private bool _isBusy;
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }
    public AsyncCommand CreateRestorePointCommand { get; }
    public AsyncCommand BackupDriversCommand { get; }
    public AsyncCommand RestoreDriversCommand { get; }
    public RelayCommand SystemInfoCommand { get; }
    public RelayCommand ExportListCommand { get; }

    public ToolsViewModel(AppState state)
    {
        _state = state;
        CreateRestorePointCommand = new AsyncCommand(CreateRestorePointAsync, () => !IsBusy);
        BackupDriversCommand = new AsyncCommand(BackupDriversAsync, () => !IsBusy);
        RestoreDriversCommand = new AsyncCommand(RestoreDriversAsync, () => !IsBusy);
        SystemInfoCommand = new RelayCommand(_ => MessageBox.Show(SystemToolsService.GetSystemInfo(), "Информация о системе", MessageBoxButton.OK, MessageBoxImage.Information));
        ExportListCommand = new RelayCommand(_ => ExportList());
    }

    private async Task CreateRestorePointAsync()
    {
        if (MessageBox.Show("Windows создаст точку восстановления. Функция зависит от того, включена ли защита системы на диске Windows. Продолжить?", "Точка восстановления", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
        await RunOperation(async () => await _state.ToolsService.CreateRestorePointAsync(), "Точка восстановления создана или зарегистрирована Windows.");
    }

    private async Task BackupDriversAsync()
    {
        Directory.CreateDirectory(_state.Settings.BackupFolder);
        var dialog = new OpenFolderDialog { Title = "Выберите папку для резервной копии драйверов", InitialDirectory = _state.Settings.BackupFolder };
        if (dialog.ShowDialog() != true) return;
        _state.Settings.BackupFolder = dialog.FolderName;
        _state.SettingsService.Save(_state.Settings);
        await RunOperation(async () => await _state.ToolsService.BackupDriversAsync(dialog.FolderName), "Экспорт драйверов завершён.");
    }

    private async Task RestoreDriversAsync()
    {
        Directory.CreateDirectory(_state.Settings.BackupFolder);
        var dialog = new OpenFolderDialog { Title = "Выберите папку с резервной копией драйверов", InitialDirectory = _state.Settings.BackupFolder };
        if (dialog.ShowDialog() != true) return;
        var confirm = MessageBox.Show("Windows попытается установить INF-драйверы из выбранной папки. Неподходящий пакет может повлиять на работу устройств. Продолжить?", "Восстановление драйверов", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;
        await RunOperation(async () => await _state.ToolsService.RestoreDriversAsync(dialog.FolderName), "Команда восстановления завершена.");
    }

    private void ExportList()
    {
        var dialog = new SaveFileDialog { Title = "Экспорт списка устройств", Filter = "CSV-файл (*.csv)|*.csv", FileName = "DriverMaster-devices.csv" };
        if (dialog.ShowDialog() != true) return;
        try
        {
            File.WriteAllText(dialog.FileName, SystemToolsService.ExportDevicesCsv(_state.Devices), System.Text.Encoding.UTF8);
            StatusText = "Список устройств экспортирован: " + dialog.FileName;
        }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Ошибка экспорта", MessageBoxButton.OK, MessageBoxImage.Error); }
    }

    private async Task RunOperation(Func<Task> action, string successText)
    {
        IsBusy = true;
        StatusText = "Выполняется системная операция... При необходимости подтвердите запрос UAC.";
        try
        {
            await action();
            StatusText = successText;
            MessageBox.Show(successText, "DriverMaster", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            StatusText = "Операция не выполнена: " + ex.Message;
            MessageBox.Show(ex.Message, "Системная операция", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsBusy = false; }
    }
}
