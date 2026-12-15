using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly DriverService _driverService;
    private bool _isBusy;
    private string _status = "Готов к работе";
    private string _deviceSummary = "Оборудование ещё не проверено";
    private string _driverSummary = "Список драйверов ещё не загружен";

    public ObservableCollection<DeviceInfo> Devices { get; } = [];
    public ObservableCollection<DriverUpdate> Updates { get; } = [];

    public bool IsBusy { get => _isBusy; private set { _isBusy = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy)); } }
    public bool IsNotBusy => !IsBusy;
    public string Status { get => _status; private set { _status = value; OnPropertyChanged(); } }
    public string DeviceSummary { get => _deviceSummary; private set { _deviceSummary = value; OnPropertyChanged(); } }
    public string DriverSummary { get => _driverSummary; private set { _driverSummary = value; OnPropertyChanged(); } }

    public ICommand ScanCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand InstallSelectedCommand { get; }
    public ICommand SelectAllCommand { get; }

    public MainViewModel()
    {
        _driverService = new DriverService(new PowerShellService());
        ScanCommand = new AsyncCommand(ScanAsync, () => IsNotBusy);
        SearchCommand = new AsyncCommand(SearchAsync, () => IsNotBusy);
        InstallSelectedCommand = new AsyncCommand(InstallSelectedAsync, () => IsNotBusy);
        SelectAllCommand = new RelayCommand(() =>
        {
            foreach (var update in Updates) update.IsSelected = true;
            OnPropertyChanged(nameof(Updates));
        });
    }

    private async Task ScanAsync()
    {
        await RunBusyAsync(async () =>
        {
            Status = "Сканирование оборудования…";
            var devices = await _driverService.ScanDevicesAsync();
            Devices.Clear();
            foreach (var device in devices.OrderBy(x => x.Name)) Devices.Add(device);
            var issues = devices.Count(x => x.StatusCode != 0);
            DeviceSummary = $"Найдено устройств: {devices.Count} · С проблемами: {issues}";
            Status = "Сканирование завершено";
        });
    }

    private async Task SearchAsync()
    {
        await RunBusyAsync(async () =>
        {
            Status = "Поиск драйверов через Центр обновления Windows…";
            var updates = await _driverService.SearchDriverUpdatesAsync();
            Updates.Clear();
            foreach (var update in updates) Updates.Add(update);
            DriverSummary = updates.Count == 0
                ? "Подходящие обновления драйверов не найдены"
                : $"Найдено обновлений драйверов: {updates.Count}";
            Status = "Поиск завершён";
        });
    }

    private async Task InstallSelectedAsync()
    {
        var selected = Updates.Where(x => x.IsSelected).ToList();
        if (selected.Count == 0) return;

        var answer = MessageBox.Show(
            $"Будет установлено обновлений драйверов: {selected.Count}.\n\n" +
            "Драйверы будут получены через Центр обновления Windows. " +
            "Во время установки устройства могут временно отключаться. Продолжить?",
            "Подтверждение установки", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            Status = $"Установка драйверов: {selected.Count}…";
            await _driverService.InstallAsync(selected);
            Status = "Команда установки завершена. Проверьте Центр обновления Windows и перезагрузите ПК, если потребуется.";
            MessageBox.Show(Status, "DriverMaster", MessageBoxButton.OK, MessageBoxImage.Information);
            await SearchAsync();
        });
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        IsBusy = true;
        try { await action(); }
        catch (Exception ex)
        {
            Status = "Произошла ошибка";
            MessageBox.Show(ex.Message, "DriverMaster — ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsBusy = false; }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    public async void Execute(object? parameter) { await execute(); CanExecuteChanged?.Invoke(this, EventArgs.Empty); }
}

public sealed class RelayCommand(Action execute) : ICommand
{
    public event EventHandler? CanExecuteChanged;
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => execute();
}
