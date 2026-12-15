using DriverMaster.Models;
using DriverMaster.Services;
using System.Windows;

namespace DriverMaster.ViewModels;

public sealed class ScanViewModel : ObservableObject
{
    private readonly AppState _state;
    private string _statusText = "Нажмите «ПУСК», чтобы проверить устройства и обновления драйверов.";
    private bool _isScanning;
    private bool _animationsEnabled;
    private string _lastScanText = "Сканирование ещё не запускалось";
    private int _checkedDevicesCount;
    public AsyncCommand ScanCommand { get; }
    public string StatusText { get => _statusText; private set => SetProperty(ref _statusText, value); }
    public bool IsScanning { get => _isScanning; private set { if (SetProperty(ref _isScanning, value)) OnPropertyChanged(nameof(ScanButtonText)); } }
    public bool AnimationsEnabled { get => _animationsEnabled; set => SetProperty(ref _animationsEnabled, value); }
    public string ScanButtonText => IsScanning ? "СКАНИРОВАНИЕ" : "ПУСК";
    public string LastScanText { get => _lastScanText; private set => SetProperty(ref _lastScanText, value); }
    public int CheckedDevicesCount { get => _checkedDevicesCount; private set => SetProperty(ref _checkedDevicesCount, value); }
    public int DeviceCount => _state.Devices.Count;
    public int InstalledDriverCount => _state.Devices.Count(x => x.HasDriver);
    public int UpdateCount => _state.Updates.Count;
    public string DownloadSize => _state.AllUpdatesSizeText;
    public string WarningText => _state.LastScanWarning;
    public Visibility WarningVisibility => string.IsNullOrWhiteSpace(WarningText) ? Visibility.Collapsed : Visibility.Visible;

    public ScanViewModel(AppState state)
    {
        _state = state;
        _animationsEnabled = state.Settings.EnableAnimations;
        ScanCommand = new AsyncCommand(ScanAsync, () => !IsScanning);
    }

    public async Task ScanAsync()
    {
        if (IsScanning) return;
        IsScanning = true;
        StatusText = "Подготовка сканирования...";
        try
        {
            CheckedDevicesCount = 0;
            var progress = new Progress<int>(count => CheckedDevicesCount = count);
            await _state.ScanAsync(text => StatusText = text, progress);
            LastScanText = _state.LastScanAt?.ToString("Последняя проверка: dd.MM.yyyy в HH:mm") ?? "Проверка завершена";
            if (!string.IsNullOrWhiteSpace(_state.LastScanWarning))
                StatusText = "Устройства найдены, но поиск обновлений Windows Update завершился с ошибкой.";
            else
                StatusText = "Проверка завершена. Результаты доступны в разделах «Драйверы» и «Устройства».";
        }
        catch (Exception ex)
        {
            StatusText = "Не удалось завершить сканирование.";
            MessageBox.Show(ex.Message, "Ошибка сканирования", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsScanning = false;
            OnPropertyChanged(nameof(CheckedDevicesCount));
            OnPropertyChanged(nameof(DeviceCount));
            OnPropertyChanged(nameof(InstalledDriverCount));
            OnPropertyChanged(nameof(UpdateCount));
            OnPropertyChanged(nameof(DownloadSize));
            OnPropertyChanged(nameof(WarningText));
            OnPropertyChanged(nameof(WarningVisibility));
            ScanCommand.RaiseCanExecuteChanged();
        }
    }
}
