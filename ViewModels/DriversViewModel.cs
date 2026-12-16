using System.Collections.ObjectModel;
using System.Windows.Input;
using DriverMaster.Helpers;
using DriverMaster.Models;

namespace DriverMaster.ViewModels;

public class DriversViewModel : ObservableObject
{
    private readonly MainViewModel _main;
    private DriverUpdate? _selectedDriver;
    private bool _isBusy;
    private string _operationTitle = "";
    private string _operationStage = "";
    private int _operationPercent;
    private string _transferStats = "";
    private int _installedCount;
    private int _failedCount;
    private int _remainingCount;
    private CancellationTokenSource? _cts;

    public ObservableCollection<DriverUpdate> Updates { get; } = new();

    public DriverUpdate? SelectedDriver
    {
        get => _selectedDriver;
        set => SetProperty(ref _selectedDriver, value);
    }

    public bool IsBusy { get => _isBusy; set => SetProperty(ref _isBusy, value); }
    public string OperationTitle { get => _operationTitle; set => SetProperty(ref _operationTitle, value); }
    public string OperationStage { get => _operationStage; set => SetProperty(ref _operationStage, value); }
    public int OperationPercent { get => _operationPercent; set => SetProperty(ref _operationPercent, value); }
    public string TransferStats { get => _transferStats; set => SetProperty(ref _transferStats, value); }
    public int InstalledCount { get => _installedCount; set => SetProperty(ref _installedCount, value); }
    public int FailedCount { get => _failedCount; set => SetProperty(ref _failedCount, value); }
    public int RemainingCount { get => _remainingCount; set => SetProperty(ref _remainingCount, value); }

    public bool IsEmpty => Updates.Count == 0;
    public int SelectedCount => Updates.Count(u => u.IsSelected);
    public string SelectedTotalSize => SizeFormatter.FormatBytes(Updates.Where(u => u.IsSelected).Sum(u => u.SizeBytes));
    public string SummaryText => Updates.Count == 0
        ? "Доступных обновлений драйверов не найдено. Нажмите «Повторить поиск» для проверки."
        : $"Найдено обновлений: {Updates.Count}  •  Выбрано: {SelectedCount} ({SelectedTotalSize})";

    public ICommand RescanCommand { get; }
    public ICommand SelectAllCommand { get; }
    public ICommand InstallSelectedCommand { get; }
    public ICommand InstallSingleCommand { get; }
    public ICommand SelectDriverCommand { get; }
    public ICommand CancelOperationCommand { get; }
    public ICommand CloseDetailsCommand { get; }

    public DriversViewModel(MainViewModel main)
    {
        _main = main;
        RescanCommand = new RelayCommand(async _ => await _main.ScanVM.StartScanAsync(), _ => !IsBusy && !_main.ScanVM.IsScanning);
        SelectAllCommand = new RelayCommand(_ =>
        {
            bool target = Updates.Any(u => !u.IsSelected);
            foreach (var u in Updates) u.IsSelected = target;
            RefreshTotals();
        }, _ => Updates.Count > 0 && !IsBusy);
        InstallSelectedCommand = new RelayCommand(async _ => await InstallBatchAsync(Updates.Where(u => u.IsSelected).ToList()),
            _ => !IsBusy && Updates.Any(u => u.IsSelected));
        InstallSingleCommand = new RelayCommand(async param =>
        {
            if (param is DriverUpdate drv)
                await InstallBatchAsync(new List<DriverUpdate> { drv });
        }, _ => !IsBusy);
        SelectDriverCommand = new RelayCommand(param =>
        {
            if (param is DriverUpdate drv)
                SelectedDriver = drv;
        });
        CancelOperationCommand = new RelayCommand(_ => _cts?.Cancel(), _ => IsBusy);
        CloseDetailsCommand = new RelayCommand(_ => SelectedDriver = null);
    }

    public void SetUpdates(List<DriverUpdate> list)
    {
        Updates.Clear();
        foreach (var item in list)
        {
            item.SelectionChanged += RefreshTotals;
            Updates.Add(item);
        }
        RefreshTotals();
    }

    private void RefreshTotals()
    {
        OnPropertyChanged(nameof(IsEmpty));
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedTotalSize));
        OnPropertyChanged(nameof(SummaryText));
    }

    private async Task InstallBatchAsync(List<DriverUpdate> queue)
    {
        if (queue.Count == 0 || IsBusy) return;

        IsBusy = true;
        _cts = new CancellationTokenSource();
        InstalledCount = 0;
        FailedCount = 0;
        RemainingCount = queue.Count;
        bool anyRebootRequired = false;

        try
        {
            if (_main.Settings.CreateRestorePointBeforeInstall)
            {
                OperationTitle = "Подготовка системы";
                OperationStage = "Создание точки восстановления Windows...";
                OperationPercent = 0;
                TransferStats = "";
                await _main.ToolsService.CreateRestorePointAsync("DriverMaster — перед обновлением драйверов");
            }

            foreach (var drv in queue)
            {
                if (_cts.Token.IsCancellationRequested) break;

                OperationTitle = drv.DeviceName;
                OperationStage = "Инициализация загрузки...";
                OperationPercent = 0;
                TransferStats = $"Размер: {drv.FormattedSize}";

                var prog = new Progress<(string stage, int percent, long downloadedBytes, double speedMBps, TimeSpan? eta)>(p =>
                {
                    OperationStage = p.stage;
                    OperationPercent = p.percent;
                    string dlStr = SizeFormatter.FormatBytes(p.downloadedBytes);
                    string remStr = drv.SizeBytes > p.downloadedBytes
                        ? SizeFormatter.FormatBytes(drv.SizeBytes - p.downloadedBytes)
                        : "0 МБ";
                    string spdStr = p.speedMBps > 0 ? $"{p.speedMBps:F1} МБ/с" : "—";
                    string etaStr = p.eta.HasValue ? $"{(int)p.eta.Value.TotalMinutes:D2}:{p.eta.Value.Seconds:D2}" : "—";
                    TransferStats = $"Загружено: {dlStr} из {drv.FormattedSize}  •  Осталось: {remStr}  •  Скорость: {spdStr}  •  Осталось времени: {etaStr}";
                });

                var (success, reboot, error) = drv.RuntimeSpec != null
                    ? await _main.GameRuntimeService.DownloadAndInstallRuntimeAsync(drv, prog, _cts.Token)
                    : await _main.UpdateService.DownloadAndInstallSingleAsync(drv, prog, _cts.Token);

                RemainingCount--;
                if (success)
                {
                    InstalledCount++;
                    drv.IsSelected = false;
                    if (reboot) anyRebootRequired = true;
                    _main.LoggingService.AddEntry(new JournalEntry
                    {
                        DriverName = drv.DeviceName,
                        OldVersion = drv.CurrentVersion,
                        NewVersion = drv.NewVersion,
                        Result = reboot ? "Требуется перезагрузка" : "Успешно",
                        ErrorReason = "—"
                    });
                }
                else
                {
                    FailedCount++;
                    _main.LoggingService.AddEntry(new JournalEntry
                    {
                        DriverName = drv.DeviceName,
                        OldVersion = drv.CurrentVersion,
                        NewVersion = drv.NewVersion,
                        Result = "Ошибка",
                        ErrorReason = error
                    });
                }
                _main.JournalVM.Reload();
            }

            string summary = $"Установка завершена.\n\nУспешно установлено: {InstalledCount}\nОшибок: {FailedCount}";
            if (anyRebootRequired)
                summary += "\n\nДля применения изменений требуется перезагрузка компьютера. Вы можете перезагрузить ПК позже.";

            await _main.Dialog.ShowInfoAsync("Результаты установки", summary, FailedCount > 0 ? "Warning" : "Success");
        }
        finally
        {
            IsBusy = false;
            _cts?.Dispose();
            _cts = null;
            RefreshTotals();
        }
    }
}
