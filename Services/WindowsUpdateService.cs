using System.Diagnostics;
using DriverMaster.Models;
using WUApiLib;

namespace DriverMaster.Services;

public class WindowsUpdateService
{
    private readonly SemaphoreSlim _installLock = new(1, 1);

    public async Task<List<DriverUpdate>> SearchDriverUpdatesAsync(
        List<DeviceInfo> installedDevices,
        IProgress<string>? statusProgress = null)
    {
        return await Task.Run(() =>
        {
            var results = new List<DriverUpdate>();
            statusProgress?.Report("Подключение к Windows Update Agent...");

            var session = new UpdateSession();
            var searcher = session.CreateUpdateSearcher();

            statusProgress?.Report("Поиск подписанных драйверов в каталоге Microsoft...");
            ISearchResult searchResult = searcher.Search("IsInstalled=0 and Type='Driver'");

            statusProgress?.Report($"Найдено пакетов: {searchResult.Updates.Count}. Формирование списка...");

            foreach (IUpdate update in searchResult.Updates)
            {
                string hwId = "";
                string devName = update.Title;
                string manufacturer = "Microsoft / OEM";
                string newVer = "Неизвестно";

                if (update is IWindowsDriverUpdate driverUpdate)
                {
                    hwId = driverUpdate.DriverHardwareID ?? "";
                    devName = !string.IsNullOrWhiteSpace(driverUpdate.DriverModel)
                        ? driverUpdate.DriverModel
                        : update.Title;
                    manufacturer = driverUpdate.DriverManufacturer ?? "Неизвестно";
                    newVer = driverUpdate.DriverVerDate != DateTime.MinValue
                        ? $"{driverUpdate.DriverVerDate:yyyy.MM.dd}"
                        : ExtractVersionFromTitle(update.Title);
                }

                var matchedDevice = installedDevices.FirstOrDefault(d =>
                    !string.IsNullOrEmpty(hwId) &&
                    d.HardwareId.Equals(hwId, StringComparison.OrdinalIgnoreCase));

                long size = (long)update.MaxDownloadSize;
                if (size <= 0) size = (long)update.MinDownloadSize;

                results.Add(new DriverUpdate
                {
                    Title = update.Title,
                    DeviceName = matchedDevice?.Name ?? devName,
                    Manufacturer = matchedDevice?.Manufacturer ?? manufacturer,
                    CurrentVersion = matchedDevice?.DriverVersion ?? "Неизвестно",
                    CurrentDate = matchedDevice?.DriverDate ?? "Неизвестно",
                    NewVersion = newVer,
                    ReleaseDate = update.LastDeploymentChangeTime != DateTime.MinValue
                        ? update.LastDeploymentChangeTime.ToString("dd.MM.yyyy")
                        : "Неизвестно",
                    SizeBytes = size,
                    Description = string.IsNullOrWhiteSpace(update.Description)
                        ? "Официальный драйвер с цифровой подписью Microsoft WHQL."
                        : update.Description,
                    HardwareId = hwId,
                    RequiresReboot = update.InstallationBehavior?.RebootBehavior != InstallationRebootBehavior.irbNeverReboots,
                    NativeUpdate = update
                });
            }

            return results;
        });
    }

    public async Task<(bool success, bool rebootRequired, string error)> DownloadAndInstallSingleAsync(
        DriverUpdate item,
        IProgress<(string stage, int percent, long downloadedBytes, double speedMBps, TimeSpan? eta)> progress,
        CancellationToken ct)
    {
        if (item.NativeUpdate == null)
            return (false, false, "Объект обновления недоступен.");

        await _installLock.WaitAsync(ct);
        try
        {
            return await Task.Run(() =>
            {
                var session = new UpdateSession();
                var collection = new UpdateCollection();
                collection.Add(item.NativeUpdate);

                if (!item.NativeUpdate.IsDownloaded)
                {
                    item.Status = "Загрузка...";
                    var downloader = session.CreateUpdateDownloader();
                    downloader.Updates = collection;

                    var sw = Stopwatch.StartNew();
                    var dlJob = downloader.BeginDownload(null, null, null);

                    while (!dlJob.IsCompleted)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            dlJob.RequestAbort();
                            return (false, false, "Загрузка отменена пользователем.");
                        }

                        var prog = dlJob.GetProgress();
                        int pct = prog.PercentComplete;
                        long downloaded = (long)prog.TotalBytesDownloaded;
                        double elapsedSec = Math.Max(sw.Elapsed.TotalSeconds, 0.5);
                        double speedBps = downloaded / elapsedSec;
                        double speedMBps = speedBps / (1024.0 * 1024.0);

                        TimeSpan? eta = null;
                        if (speedBps > 1024 && item.SizeBytes > downloaded)
                        {
                            double remSec = (item.SizeBytes - downloaded) / speedBps;
                            eta = TimeSpan.FromSeconds(remSec);
                        }

                        item.Progress = pct;
                        progress.Report(("Загрузка драйвера", pct, downloaded, speedMBps, eta));
                        Thread.Sleep(350);
                    }

                    var dlResult = downloader.EndDownload(dlJob);
                    if (dlResult.ResultCode != OperationResultCode.orcSucceeded &&
                        dlResult.ResultCode != OperationResultCode.orcSucceededWithErrors)
                    {
                        item.Status = "Ошибка загрузки";
                        return (false, false, $"Ошибка загрузки (код: {dlResult.ResultCode})");
                    }
                }

                item.Status = "Установка...";
                progress.Report(("Установка в систему", 100, item.SizeBytes, 0, TimeSpan.Zero));

                var installer = session.CreateUpdateInstaller();
                installer.Updates = collection;
                IInstallationResult instResult = installer.Install();

                bool ok = instResult.ResultCode is OperationResultCode.orcSucceeded
                    or OperationResultCode.orcSucceededWithErrors;

                if (ok)
                {
                    item.Status = instResult.RebootRequired ? "Требуется перезагрузка" : "Установлено";
                    return (true, instResult.RebootRequired, "");
                }

                item.Status = "Ошибка установки";
                return (false, false, $"Код результата установки: {instResult.ResultCode}");
            }, ct);
        }
        finally
        {
            _installLock.Release();
        }
    }

    private static string ExtractVersionFromTitle(string title)
    {
        var parts = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts.Reverse())
        {
            if (part.Count(c => c == '.') >= 2 && char.IsDigit(part[0]))
                return part;
        }
        return "Актуальная (WU)";
    }
}
