using System.Diagnostics;
using System.Runtime.InteropServices;
using DriverMaster.Models;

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

            Type? sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (sessionType == null)
                throw new PlatformNotSupportedException("Служба Microsoft.Update.Session недоступна в системе.");

            dynamic session = Activator.CreateInstance(sessionType)!;
            dynamic searcher = session.CreateUpdateSearcher();
            try { searcher.IncludePotentiallySupersededUpdates = true; } catch { }

            statusProgress?.Report("Поиск подписанных драйверов в каталоге Microsoft...");
            dynamic searchResult = searcher.Search("IsInstalled=0 and Type='Driver'");
            dynamic updates = searchResult.Updates;
            int count = (int)updates.Count;

            statusProgress?.Report($"Найдено пакетов: {count}. Формирование списка...");

            for (int i = 0; i < count; i++)
            {
                dynamic update = updates.Item(i);
                string title = SafeGetString(() => (string)update.Title, "Неизвестное обновление");
                string hwId = SafeGetString(() => (string)update.DriverHardwareID, "");
                string devModel = SafeGetString(() => (string)update.DriverModel, title);
                string manufacturer = SafeGetString(() => (string)update.DriverManufacturer, "Microsoft / OEM");

                string newVer = "Неизвестно";
                try
                {
                    DateTime verDate = (DateTime)update.DriverVerDate;
                    if (verDate != DateTime.MinValue)
                        newVer = $"{verDate:yyyy.MM.dd}";
                }
                catch
                {
                    newVer = ExtractVersionFromTitle(title);
                }
                if (newVer == "Неизвестно")
                    newVer = ExtractVersionFromTitle(title);

                string releaseDate = "Неизвестно";
                try
                {
                    DateTime deployDate = (DateTime)update.LastDeploymentChangeTime;
                    if (deployDate != DateTime.MinValue)
                        releaseDate = deployDate.ToString("dd.MM.yyyy");
                }
                catch { }

                var matchedDevice = installedDevices.FirstOrDefault(d =>
                    !string.IsNullOrEmpty(hwId) &&
                    d.HardwareId.Equals(hwId, StringComparison.OrdinalIgnoreCase));

                long size = 0;
                try { size = Convert.ToInt64(update.MaxDownloadSize); } catch { }
                if (size <= 0)
                {
                    try { size = Convert.ToInt64(update.MinDownloadSize); } catch { }
                }

                string desc = SafeGetString(() => (string)update.Description, "");
                if (string.IsNullOrWhiteSpace(desc))
                    desc = "Официальный драйвер с цифровой подписью Microsoft WHQL.";

                bool requiresReboot = true;
                try
                {
                    int rebootBehavior = (int)update.InstallationBehavior.RebootBehavior;
                    requiresReboot = rebootBehavior != 0; // 0 = irbNeverReboots
                }
                catch { }

                results.Add(new DriverUpdate
                {
                    Title = title,
                    DeviceName = matchedDevice?.Name ?? devModel,
                    Manufacturer = matchedDevice?.Manufacturer ?? manufacturer,
                    CurrentVersion = matchedDevice?.DriverVersion ?? "Неизвестно",
                    CurrentDate = matchedDevice?.DriverDate ?? "Неизвестно",
                    NewVersion = newVer,
                    ReleaseDate = releaseDate,
                    SizeBytes = size,
                    Description = desc,
                    HardwareId = hwId,
                    RequiresReboot = requiresReboot,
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
                Type sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session")!;
                Type collType = Type.GetTypeFromProgID("Microsoft.Update.UpdateColl")!;

                dynamic session = Activator.CreateInstance(sessionType)!;
                dynamic collection = Activator.CreateInstance(collType)!;
                dynamic nativeUpd = item.NativeUpdate;
                collection.Add(nativeUpd);

                bool isDownloaded = false;
                try { isDownloaded = (bool)nativeUpd.IsDownloaded; } catch { }

                if (!isDownloaded)
                {
                    item.Status = "Загрузка...";
                    dynamic downloader = session.CreateUpdateDownloader();
                    downloader.Updates = collection;

                    var sw = Stopwatch.StartNew();
                    dynamic dlJob = downloader.BeginDownload(null, null, null);

                    while (!(bool)dlJob.IsCompleted)
                    {
                        if (ct.IsCancellationRequested)
                        {
                            dlJob.RequestAbort();
                            return (false, false, "Загрузка отменена пользователем.");
                        }

                        dynamic prog = dlJob.GetProgress();
                        int pct = (int)prog.PercentComplete;
                        long downloaded = Convert.ToInt64(prog.TotalBytesDownloaded);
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

                    dynamic dlResult = downloader.EndDownload(dlJob);
                    int dlCode = (int)dlResult.ResultCode;
                    // 2 = orcSucceeded, 3 = orcSucceededWithErrors
                    if (dlCode != 2 && dlCode != 3)
                    {
                        item.Status = "Ошибка загрузки";
                        return (false, false, $"Ошибка загрузки (код Windows Update: {dlCode})");
                    }
                }

                item.Status = "Установка...";
                progress.Report(("Установка в систему", 100, item.SizeBytes, 0, TimeSpan.Zero));

                dynamic installer = session.CreateUpdateInstaller();
                installer.Updates = collection;
                dynamic instResult = installer.Install();

                int instCode = (int)instResult.ResultCode;
                bool ok = instCode == 2 || instCode == 3;
                bool rebootReq = false;
                try { rebootReq = (bool)instResult.RebootRequired; } catch { }

                if (ok)
                {
                    item.Status = rebootReq ? "Требуется перезагрузка" : "Установлено";
                    return (true, rebootReq, "");
                }

                item.Status = "Ошибка установки";
                return (false, false, $"Код результата установки Windows Update: {instCode}");
            }, ct);
        }
        finally
        {
            _installLock.Release();
        }
    }

    private static string SafeGetString(Func<string> getter, string fallback)
    {
        try
        {
            var val = getter();
            return string.IsNullOrWhiteSpace(val) ? fallback : val;
        }
        catch
        {
            return fallback;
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
