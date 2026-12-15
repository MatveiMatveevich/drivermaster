using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class MainViewModel : INotifyPropertyChanged
{
    private readonly DriverService _driverService = new(new PowerShellService());
    private bool _isBusy;
    private string _status = "Готов к работе · Windows 10/11";
    private string _deviceSummary = "Нажмите «Проверить систему», чтобы увидеть оборудование";
    private string _driverSummary = "Драйверы ещё не проверялись";
    private int _installedDriverCount;
    private int _installedThisSession;
    private int _failedThisSession;

    public ObservableCollection<DeviceInfo> Devices { get; } = [];
    public ObservableCollection<DriverUpdate> Updates { get; } = [];

    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (_isBusy == value) return;
            _isBusy = value; OnPropertyChanged(); OnPropertyChanged(nameof(IsNotBusy));
            CommandManager.InvalidateRequerySuggested();
        }
    }
    public bool IsNotBusy => !IsBusy;
    public string Status { get => _status; private set { _status = value; OnPropertyChanged(); } }
    public string DeviceSummary { get => _deviceSummary; private set { _deviceSummary = value; OnPropertyChanged(); } }
    public string DriverSummary { get => _driverSummary; private set { _driverSummary = value; OnPropertyChanged(); } }
    public int InstalledDriverCount { get => _installedDriverCount; private set { _installedDriverCount = value; OnPropertyChanged(); } }
    public int InstalledThisSession { get => _installedThisSession; private set { _installedThisSession = value; OnPropertyChanged(); OnPropertyChanged(nameof(InstalledThisSessionText)); } }
    public int FailedThisSession { get => _failedThisSession; private set { _failedThisSession = value; OnPropertyChanged(); OnPropertyChanged(nameof(FailedThisSessionText)); } }
    public int DeviceCount => Devices.Count;
    public int UpdateCount => Updates.Count;
    public int SelectedCount => Updates.Count(x => x.IsSelected);
    public string TotalSizeText => DriverUpdate.FormatSize(Updates.Sum(x => x.SizeBytes));
    public string SelectedSizeText => DriverUpdate.FormatSize(Updates.Where(x => x.IsSelected).Sum(x => x.SizeBytes));
    public string SelectedSummary => $"Выбрано: {SelectedCount} из {Updates.Count}";
    public string InstalledThisSessionText => $"Успешно установлено: {InstalledThisSession}";
    public string FailedThisSessionText => $"Ошибок установки: {FailedThisSession}";

    public ICommand ScanCommand { get; }
    public ICommand SearchCommand { get; }
    public ICommand InstallSelectedCommand { get; }
    public ICommand SelectAllCommand { get; }
    public ICommand ClearSelectionCommand { get; }

    public MainViewModel()
    {
        Updates.CollectionChanged += Updates_CollectionChanged;
        ScanCommand = new AsyncCommand(ScanAsync, () => IsNotBusy);
        SearchCommand = new AsyncCommand(SearchAsync, () => IsNotBusy);
        InstallSelectedCommand = new AsyncCommand(InstallSelectedAsync, () => IsNotBusy && SelectedCount > 0);
        SelectAllCommand = new RelayCommand(() => SetSelection(true));
        ClearSelectionCommand = new RelayCommand(() => SetSelection(false));
    }

    private void Updates_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null) foreach (DriverUpdate item in e.OldItems) item.PropertyChanged -= Update_PropertyChanged;
        if (e.NewItems != null) foreach (DriverUpdate item in e.NewItems) item.PropertyChanged += Update_PropertyChanged;
        NotifyUpdateStats();
    }

    private void Update_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DriverUpdate.IsSelected)) NotifyUpdateStats();
    }

    private void NotifyUpdateStats()
    {
        OnPropertyChanged(nameof(UpdateCount)); OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(TotalSizeText)); OnPropertyChanged(nameof(SelectedSizeText));
        OnPropertyChanged(nameof(SelectedSummary));
        CommandManager.InvalidateRequerySuggested();
    }

    private void SetSelection(bool value)
    {
        foreach (var update in Updates) update.IsSelected = value;
        NotifyUpdateStats();
    }

    private async Task ScanAsync() => await RunBusyAsync(async () =>
    {
        Status = "Сканируем оборудование и установленные драйверы…";
        var devicesTask = _driverService.ScanDevicesAsync();
        var countTask = _driverService.GetInstalledDriverCountAsync();
        await Task.WhenAll(devicesTask, countTask);
        var devices = await devicesTask;
        Devices.Clear();
        foreach (var device in devices.OrderBy(x => x.Name)) Devices.Add(device);
        InstalledDriverCount = await countTask;
        OnPropertyChanged(nameof(DeviceCount));
        var issues = devices.Count(x => x.StatusCode != 0);
        DeviceSummary = $"Устройств: {devices.Count:N0} · С проблемами: {issues:N0}";
        Status = "Проверка системы завершена";
    });

    private async Task SearchAsync() => await RunBusyAsync(async () => await LoadUpdatesAsync());

    private async Task LoadUpdatesAsync()
    {
        Status = "Ищем обновления в официальном Центре обновления Windows…";
        var updates = await _driverService.SearchDriverUpdatesAsync();
        Updates.Clear();
        foreach (var update in updates) Updates.Add(update);
        DriverSummary = updates.Count == 0
            ? "Новых драйверов через Windows Update пока нет"
            : $"Доступно обновлений: {updates.Count:N0} · Общий объём: {TotalSizeText}";
        Status = updates.Count == 0 ? "Новых обновлений не найдено" : $"Найдено обновлений: {updates.Count:N0}";
        NotifyUpdateStats();
    }

    private async Task InstallSelectedAsync()
    {
        var selected = Updates.Where(x => x.IsSelected).ToList();
        if (selected.Count == 0) return;
        var totalSize = DriverUpdate.FormatSize(selected.Sum(x => x.SizeBytes));
        var answer = MessageBox.Show(
            $"Будет загружено примерно: {totalSize}\nОбновлений к установке: {selected.Count}\n\n" +
            "Драйверы будут получены через Центр обновления Windows. Во время установки устройства могут временно отключаться. Продолжить?",
            "Подтверждение установки", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (answer != MessageBoxResult.Yes) return;

        await RunBusyAsync(async () =>
        {
            Status = $"Загрузка и установка {selected.Count:N0} драйверов · {totalSize}…";
            var report = await _driverService.InstallAsync(selected);
            InstalledThisSession += report.Succeeded;
            FailedThisSession += report.Failed;
            Status = $"Успешно установлено: {report.Succeeded:N0} · Ошибок: {report.Failed:N0}";
            var rebootText = report.RebootRequired ? "\n\nДля завершения установки требуется перезагрузка." : "";
            MessageBox.Show(
                $"Успешно установлено: {report.Succeeded}\nНе удалось установить: {report.Failed}{rebootText}",
                "Результат установки", MessageBoxButton.OK,
                report.Failed > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
            await LoadUpdatesAsync();
        });
    }

    private async Task RunBusyAsync(Func<Task> action)
    {
        IsBusy = true;
        try { await action(); }
        catch (Exception ex)
        {
            Status = "Операция завершилась с ошибкой";
            MessageBox.Show(ex.Message, "DriverMaster · Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally { IsBusy = false; }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class AsyncCommand(Func<Task> execute, Func<bool>? canExecute = null) : ICommand
{
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
    public bool CanExecute(object? parameter) => canExecute?.Invoke() ?? true;
    public async void Execute(object? parameter) => await execute();
}

public sealed class RelayCommand(Action execute) : ICommand
{
    public event EventHandler? CanExecuteChanged { add => CommandManager.RequerySuggested += value; remove => CommandManager.RequerySuggested -= value; }
    public bool CanExecute(object? parameter) => true;
    public void Execute(object? parameter) => execute();
}
