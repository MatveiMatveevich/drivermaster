using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly DeviceService _deviceService = new();
    private readonly WindowsUpdateService _wuService = new();

    [ObservableProperty] private string _activeSection = "Scan";
    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private bool _hasScanned;
    [ObservableProperty] private bool _isInstalling;
    [ObservableProperty] private string _scanStatusText = "Нажмите ПУСК для сканирования драйверов компьютера";
    [ObservableProperty] private int _scanProgress;

    [ObservableProperty] private int _totalDevicesCount;
    [ObservableProperty] private int _upToDateDriversCount;
    [ObservableProperty] private int _outdatedDriversCount;
    [ObservableProperty] private string _totalDownloadSizeText = "0 МБ";
    [ObservableProperty] private string _selectedSummaryText = "Выбрано: 0 (0 МБ)";

    [ObservableProperty] private string _deviceSearchQuery = "";
    [ObservableProperty] private string _selectedDeviceCategory = "Все категории";
    [ObservableProperty] private string _journalFilter = "Все";

    [ObservableProperty] private DriverUpdate? _inspectedDriver;
    [ObservableProperty] private DeviceInfo? _inspectedDevice;

    [ObservableProperty] private string _installStatusMessage = "";
    [ObservableProperty] private double _installOverallProgress;

    [ObservableProperty] private AppSettings _settings;

    public ObservableCollection<DriverUpdate> DriverUpdates { get; } = new();
    public ObservableCollection<DeviceInfo> AllDevices { get; } = new();
    public ObservableCollection<DeviceInfo> FilteredDevices { get; } = new();
    public ObservableCollection<JournalEntry> AllJournalEntries { get; } = new();
    public ObservableCollection<JournalEntry> FilteredJournalEntries { get; } = new();

    public string[] DeviceCategories { get; } = new[]
    {
        "Все категории", "Видеокарты", "Процессоры", "Сетевые адаптеры", "Wi-Fi-адаптеры",
        "Bluetooth", "Звуковые устройства", "Контроллеры USB", "Материнская плата",
        "Мониторы", "Накопители", "Клавиатуры и мыши", "Другие устройства"
    };

    public MainViewModel()
    {
        _settings = LoggingService.LoadSettings();
        foreach (var entry in LoggingService.LoadJournal())
            AllJournalEntries.Add(entry);
        ApplyJournalFilter();

        if (Settings.CheckUpdatesOnStart)
            _ = StartScanAsync();
    }

    partial void OnDeviceSearchQueryChanged(string value) => ApplyDeviceFilters();
    partial void OnSelectedDeviceCategoryChanged(string value) => ApplyDeviceFilters();
    partial void OnJournalFilterChanged(string value) => ApplyJournalFilter();

    [RelayCommand]
    private void Navigate(string section) => ActiveSection = section;

    [RelayCommand]
    private void FilterDevicesByCategory(string category)
    {
        SelectedDeviceCategory = category;
        ActiveSection = "Devices";
    }

    [RelayCommand]
    private async Task StartScanAsync()
    {
        if (IsScanning || IsInstalling) return;
        IsScanning = true;
        ScanProgress = 5;
        ScanStatusText = "Сбор сведений об оборудовании и установленных драйверах...";

        var devices = await _deviceService.GetInstalledDevicesAsync();
        AllDevices.Clear();
        foreach (var d in devices) AllDevices.Add(d);
        ApplyDeviceFilters();

        TotalDevicesCount = devices.Count;
        ScanProgress = 25;

        var progress = new Progress<(string status, int percent)>(p =>
        {
            ScanStatusText = p.status;
            ScanProgress = p.percent;
        });

        var updates = await _wuService.SearchDriverUpdatesAsync(devices, progress);

        DriverUpdates.Clear();
        foreach (var u in updates)
        {
            u.PropertyChanged += (_, e) =>
            {
                if (e.PropertyName == nameof(DriverUpdate.IsSelected))
                    RecalculateSelectionSummary();
            };
            DriverUpdates.Add(u);
        }

        OutdatedDriversCount = DriverUpdates.Count;
        UpToDateDriversCount = Math.Max(0, TotalDevicesCount - OutdatedDriversCount);
        RecalculateSelectionSummary();

        IsScanning = false;
        HasScanned = true;
        ScanStatusText = OutdatedDriversCount > 0
            ? $"Проверка завершена. Найдено доступных обновлений: {OutdatedDriversCount}"
            : "Проверка завершена. Все драйверы находятся в актуальном состоянии.";
    }

    private void RecalculateSelectionSummary()
    {
        var selected = DriverUpdates.Where(d => d.IsSelected).ToList();
        long totalBytes = selected.Sum(d => d.SizeBytes);
        string formatted = totalBytes > 0 ? DriverUpdate.FormatSize(totalBytes) : "Неизвестно";
        TotalDownloadSizeText = DriverUpdate.FormatSize(DriverUpdates.Sum(d => d.SizeBytes));
        SelectedSummaryText = $"Выбрано обновлений: {selected.Count} из {DriverUpdates.Count} (Общий размер: {formatted})";
    }

    [RelayCommand]
    private void SelectAllDrivers()
    {
        bool target = DriverUpdates.Any(d => !d.IsSelected);
        foreach (var d in DriverUpdates) d.IsSelected = target;
        RecalculateSelectionSummary();
    }

    [RelayCommand]
    private async Task InstallSelectedDriversAsync()
    {
        var queue = DriverUpdates.Where(d => d.IsSelected).ToList();
        if (queue.Count == 0 || IsInstalling || IsScanning) return;
        await RunInstallationQueueAsync(queue);
    }

    [RelayCommand]
    private async Task InstallSingleDriverAsync(DriverUpdate? driver)
    {
        if (driver == null || IsInstalling || IsScanning) return;
        await RunInstallationQueueAsync(new[] { driver });
    }

    private async Task RunInstallationQueueAsync(IList<DriverUpdate> queue)
    {
        IsInstalling = true;
        int successCount = 0;
        int errorCount = 0;
        bool anyRebootNeeded = false;

        if (Settings.CreateRestorePointBeforeInstall)
        {
            InstallStatusMessage = "Создание точки восстановления Windows перед установкой...";
            await RestorePointService.CreateRestorePointAsync();
        }

        for (int i = 0; i < queue.Count; i++)
        {
            var item = queue[i];
            int remaining = queue.Count - i;
            InstallOverallProgress = (double)i / queue.Count * 100.0;
            InstallStatusMessage = $"Установка ({i + 1}/{queue.Count}): {item.DeviceName} | Успешно: {successCount} | Ошибок: {errorCount} | Осталось: {remaining}";
            item.Status = "Загрузка и установка...";

            var prog = new Progress<(string stage, double percent)>(p =>
            {
                item.Status = p.stage;
                item.Progress = p.percent;
            });

            var (ok, reboot, err) = await _wuService.DownloadAndInstallSingleAsync(item, prog);

            if (ok)
            {
                successCount++;
                if (reboot) anyRebootNeeded = true;
                item.Status = reboot ? "Установлено (требуется перезагрузка)" : "Установлено";
                item.IsSelected = false;
            }
            else
            {
                errorCount++;
                item.Status = "Ошибка установки";
            }

            var entry = new JournalEntry
            {
                Timestamp = DateTime.Now,
                DriverName = item.DeviceName,
                OldVersion = item.CurrentVersion,
                NewVersion = item.NewVersion,
                Result = !ok ? "Ошибка" : (reboot ? "Требуется перезагрузка" : "Успешно"),
                ErrorReason = string.IsNullOrWhiteSpace(err) ? "-" : err
            };
            AllJournalEntries.Insert(0, entry);
        }

        LoggingService.SaveJournal(AllJournalEntries);
        ApplyJournalFilter();
        RecalculateSelectionSummary();

        InstallOverallProgress = 100;
        IsInstalling = false;

        string summary = $"Установка завершена.
Успешно установлено: {successCount}
Ошибок: {errorCount}";
        if (anyRebootNeeded)
            summary += "

Внимание: для завершения установки требуется перезагрузка компьютера. Вы можете перезагрузить систему позже.";

        MessageBox.Show(summary, "DriverMaster — Результат установки", MessageBoxButton.OK,
            errorCount > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
    }

    private void ApplyDeviceFilters()
    {
        FilteredDevices.Clear();
        var q = DeviceSearchQuery?.Trim() ?? "";
        foreach (var d in AllDevices)
        {
            bool catOk = SelectedDeviceCategory == "Все категории" || d.Category == SelectedDeviceCategory;
            bool textOk = string.IsNullOrEmpty(q) ||
                          d.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                          d.Manufacturer.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                          d.HardwareId.Contains(q, StringComparison.OrdinalIgnoreCase);
            if (catOk && textOk) FilteredDevices.Add(d);
        }
    }

    private void ApplyJournalFilter()
    {
        FilteredJournalEntries.Clear();
        foreach (var j in AllJournalEntries)
        {
            if (JournalFilter == "Все" || j.Result == JournalFilter)
                FilteredJournalEntries.Add(j);
        }
    }

    [RelayCommand]
    private async Task CreateRestorePointToolAsync()
    {
        var res = await RestorePointService.CreateRestorePointAsync();
        MessageBox.Show(res.message, "Точка восстановления Windows", MessageBoxButton.OK,
            res.ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    [RelayCommand]
    private async Task BackupDriversToolAsync()
    {
        var res = await BackupService.BackupDriversAsync(Settings.BackupFolder);
        MessageBox.Show(res.message, "Резервная копия драйверов", MessageBoxButton.OK,
            res.ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    [RelayCommand]
    private async Task RestoreDriversToolAsync()
    {
        var confirm = MessageBox.Show(
            $"Восстановить драйверы из папки:
{Settings.BackupFolder}?
Будут установлены сохранённые INF-пакеты.",
            "Подтверждение восстановления", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var res = await BackupService.RestoreDriversAsync(Settings.BackupFolder);
        MessageBox.Show(res.message, "Восстановление драйверов", MessageBoxButton.OK,
            res.ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
    }

    [RelayCommand]
    private async Task ShowSystemInfoToolAsync()
    {
        string info = await SystemInfoService.GetSystemSummaryAsync();
        MessageBox.Show(info, "Информация о системе — DriverMaster", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private void CheckWindowsVersionTool()
    {
        string info = $"Версия ОС: {RuntimeInformation.OSDescription}
Сборка ядра: {Environment.OSVersion.Version}
Архитектура: {RuntimeInformation.OSArchitecture}";
        MessageBox.Show(info, "Проверка версии Windows", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private async Task ExportDriverListToolAsync()
    {
        if (AllDevices.Count == 0)
        {
            var devices = await _deviceService.GetInstalledDevicesAsync();
            foreach (var d in devices) AllDevices.Add(d);
            ApplyDeviceFilters();
        }

        Directory.CreateDirectory(Settings.BackupFolder);
        string path = Path.Combine(Settings.BackupFolder, $"DriverMaster_Export_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        var sb = new StringBuilder();
        sb.AppendLine("Устройство;Производитель;Категория;Версия драйвера;Дата драйвера;Состояние;HardwareID");
        foreach (var d in AllDevices)
            sb.AppendLine($""{d.Name}";"{d.Manufacturer}";"{d.Category}";"{d.DriverVersion}";"{d.DriverDate}";"{d.Status}";"{d.HardwareId}"");

        File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        MessageBox.Show($"Список драйверов успешно экспортирован:
{path}", "Экспорт завершён", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    [RelayCommand]
    private void SaveSettings()
    {
        SystemInfoService.SetAutoStart(Settings.AutoStart);
        LoggingService.SaveSettings(Settings);
        MessageBox.Show("Настройки DriverMaster успешно сохранены.", "Настройки", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}
