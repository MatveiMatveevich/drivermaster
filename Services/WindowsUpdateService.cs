using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DriverMaster.Models;

namespace DriverMaster.Services;

public class WindowsUpdateService
{
    private dynamic? _session;
    private dynamic? _lastSearchResult;

    public Task<List<DriverUpdate>> SearchDriverUpdatesAsync(
        List<DeviceInfo> installedDevices,
        IProgress<(string status, int percent)> progress) => Task.Run(() =>
    {
        var results = new List<DriverUpdate>();
        try
        {
            progress.Report(("Инициализация службы Windows Update Agent...", 15));
            Type? sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (sessionType == null)
            {
                progress.Report(("Служба Windows Update Agent недоступна в системе.", 100));
                return results;
            }

            _session = Activator.CreateInstance(sessionType);
            if (_session == null)
            {
                progress.Report(("Не удалось создать сессию Windows Update.", 100));
                return results;
            }

            dynamic searcher = _session.CreateUpdateSearcher();

            progress.Report(("Поиск доступных драйверов в Центре обновления Windows...", 45));
            _lastSearchResult = searcher.Search("IsInstalled=0 and Type='Driver'");

            progress.Report(("Анализ найденных пакетов и сопоставление версий...", 80));
            dynamic updates = _lastSearchResult.Updates;
            int count = (int)updates.Count;

            for (int i = 0; i < count; i++)
            {
                dynamic update = updates.Item(i);
                string updateId = SafeString(() => update.Identity.UpdateID, Guid.NewGuid().ToString());
                string title = SafeString(() => update.Title, "Обновление драйвера");
                string model = SafeString(() => update.DriverModel, title);
                string manufacturer = SafeString(() => update.DriverManufacturer, "Неизвестно");
                string hwId = SafeString(() => update.DriverHardwareID, "Неизвестно");
                string desc = SafeString(() => update.Description, "Официальное обновление драйвера через Windows Update.");
                long size = SafeLong(() => update.MaxDownloadSize, 0L);

                string releaseDate = "Неизвестно";
                try
                {
                    DateTime dt = (DateTime)update.DriverVerDate;
                    if (dt > DateTime.MinValue && dt.Year > 1990)
                        releaseDate = dt.ToString("dd.MM.yyyy");
                }
                catch { }

                var matched = installedDevices.FirstOrDefault(d =>
                    !string.IsNullOrEmpty(hwId) && hwId != "Неизвестно" &&
                    d.HardwareId.Contains(hwId, StringComparison.OrdinalIgnoreCase));

                results.Add(new DriverUpdate
                {
                    UpdateId = updateId,
                    DeviceName = string.IsNullOrWhiteSpace(model) ? title : model,
                    Manufacturer = string.IsNullOrWhiteSpace(manufacturer) ? "Неизвестно" : manufacturer,
                    CurrentVersion = matched?.DriverVersion ?? "Неизвестно",
                    CurrentDate = matched?.DriverDate ?? "Неизвестно",
                    NewVersion = title,
                    ReleaseDate = releaseDate,
                    SizeBytes = size,
                    Description = desc,
                    HardwareId = hwId
                });
            }

            progress.Report(("Сканирование завершено", 100));
        }
        catch (Exception ex)
        {
            progress.Report(($"Ошибка проверки обновлений: {ex.Message}", 100));
        }
        return results;
    });

    public Task<(bool success, bool rebootRequired, string error)> DownloadAndInstallSingleAsync(
        DriverUpdate target,
        IProgress<(string stage, double percent)> progress) => Task.Run(() =>
    {
        try
        {
            if (_session == null || _lastSearchResult == null)
                return (false, false, "Сессия поиска не активна. Нажмите «Повторный поиск».");

            Type? collType = Type.GetTypeFromProgID("Microsoft.Update.UpdateColl");
            if (collType == null)
                return (false, false, "Компонент Microsoft.Update.UpdateColl недоступен.");

            dynamic updatesToProcess = Activator.CreateInstance(collType)!;
            dynamic allUpdates = _lastSearchResult.Updates;
            int count = (int)allUpdates.Count;

            for (int i = 0; i < count; i++)
            {
                dynamic u = allUpdates.Item(i);
                string uid = SafeString(() => u.Identity.UpdateID, "");
                if (uid == target.UpdateId)
                {
                    updatesToProcess.Add(u);
                    break;
                }
            }

            if ((int)updatesToProcess.Count == 0)
                return (false, false, "Выбранный драйвер не найден в текущей сессии обновлений.");

            progress.Report(("Загрузка пакета из Windows Update...", 35));
            dynamic downloader = _session.CreateUpdateDownloader();
            downloader.Updates = updatesToProcess;
            dynamic dlResult = downloader.Download();
            int dlCode = (int)dlResult.ResultCode;

            // 2 = orcSucceeded, 3 = orcSucceededWithErrors
            if (dlCode != 2 && dlCode != 3)
                return (false, false, $"Ошибка загрузки пакета драйвера (код Windows Update: {dlCode}).");

            progress.Report(("Установка драйвера в систему...", 75));
            dynamic installer = _session.CreateUpdateInstaller();
            installer.Updates = updatesToProcess;
            dynamic instResult = installer.Install();
            int instCode = (int)instResult.ResultCode;
            bool reboot = (bool)instResult.RebootRequired;

            progress.Report(("Завершено", 100));
            bool ok = instCode == 2 || instCode == 3;
            return (ok, reboot, ok ? "" : $"Ошибка установки драйвера (код Windows Update: {instCode}).");
        }
        catch (Exception ex)
        {
            return (false, false, ex.Message);
        }
    });

    private static string SafeString(Func<object?> getter, string fallback)
    {
        try
        {
            var val = getter()?.ToString();
            return string.IsNullOrWhiteSpace(val) ? fallback : val;
        }
        catch
        {
            return fallback;
        }
    }

    private static long SafeLong(Func<object?> getter, long fallback)
    {
        try
        {
            var val = getter();
            return val == null ? fallback : Convert.ToInt64(val);
        }
        catch
        {
            return fallback;
        }
    }
}
