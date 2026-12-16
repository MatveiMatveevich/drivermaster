using System.Windows.Input;
using DriverMaster.Helpers;

namespace DriverMaster.ViewModels;

public class ScanViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private bool _isScanning;
    private bool _hasScanned;
    private string _statusText = "Нажмите «ПУСК» для проверки драйверов системы";
    private string _currentStage = "Система готова к сканированию";
    private int _checkedDevicesCount;
    private int _totalDevicesFound;
    private int _outdatedCount;
    private int _upToDateCount;
    private string _totalDownloadSize = "0 МБ";

    public bool IsScanning { get => _isScanning; set => SetProperty(ref _isScanning, value); }
    public bool HasScanned { get => _hasScanned; set => SetProperty(ref _hasScanned, value); }
    public string StatusText { get => _statusText; set => SetProperty(ref _statusText, value); }
    public string CurrentStage { get => _currentStage; set => SetProperty(ref _currentStage, value); }
    public int CheckedDevicesCount { get => _checkedDevicesCount; set => SetProperty(ref _checkedDevicesCount, value); }
    public int TotalDevicesFound { get => _totalDevicesFound; set => SetProperty(ref _totalDevicesFound, value); }
    public int OutdatedCount { get => _outdatedCount; set => SetProperty(ref _outdatedCount, value); }
    public int UpToDateCount { get => _upToDateCount; set => SetProperty(ref _upToDateCount, value); }
    public string TotalDownloadSize { get => _totalDownloadSize; set => SetProperty(ref _totalDownloadSize, value); }

    public ICommand StartScanCommand { get; }
    public ICommand OpenUpdatesCommand { get; }

    public ScanViewModel(MainViewModel main)
    {
        _main = main;
        StartScanCommand = new RelayCommand(async _ => await StartScanAsync(), _ => !IsScanning);
        OpenUpdatesCommand = new RelayCommand(_ => _main.Navigate("Drivers"));
    }

    public async Task StartScanAsync()
    {
        if (IsScanning) return;
        IsScanning = true;
        HasScanned = false;
        CheckedDevicesCount = 0;

        try
        {
            StatusText = "Сканирование оборудования...";
            var devProgress = new Progress<(string stage, int count)>(p =>
            {
                CurrentStage = p.stage;
                CheckedDevicesCount = p.count;
            });

            var devices = await _main.DeviceService.GetInstalledDevicesAsync(devProgress);
            _main.DevicesVM.SetDevices(devices);
            TotalDevicesFound = devices.Count;
            CheckedDevicesCount = devices.Count;

            StatusText = "Поиск официальных обновлений драйверов...";
            var updProgress = new Progress<string>(s => CurrentStage = s);
            var updates = await _main.UpdateService.SearchDriverUpdatesAsync(devices, updProgress);
            var missingGaming = await _main.GameRuntimeService.ScanMissingGamingRuntimesAsync(updProgress);
            updates.InsertRange(0, missingGaming);

            _main.DriversVM.SetUpdates(updates);
            OutdatedCount = updates.Count;
            UpToDateCount = Math.Max(0, devices.Count - updates.Count);
            long totalBytes = updates.Sum(u => u.SizeBytes);
            TotalDownloadSize = totalBytes > 0 ? SizeFormatter.FormatBytes(totalBytes) : "0 МБ";

            HasScanned = true;
            int gamingMissingCount = updates.Count(u => u.RuntimeSpec != null);
            if (gamingMissingCount > 0)
            {
                _ = _main.Dialog.ShowInfoAsync(
                    "Найдены недостающие игровые компоненты",
                    $"Обнаружено отсутствующих игровых пакетов (DirectX / Visual C++ 2012–2022 / OpenAL): {gamingMissingCount} шт.\n\nВы можете установить их все разом или каждый драйвер по отдельности в разделе «Драйверы»."
                );
            }
            StatusText = updates.Count > 0
                ? $"Найдено обновлений драйверов: {updates.Count}"
                : "Все драйверы актуальны! Обновления не требуются.";
            CurrentStage = "Проверка успешно завершена";
        }
        catch (Exception ex)
        {
            StatusText = "Ошибка при сканировании";
            CurrentStage = ex.Message;
        }
        finally
        {
            IsScanning = false;
        }
    }
}
