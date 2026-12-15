using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.Json;
using System.Threading.Tasks;
using DriverMaster.Models;
using WUApiLib;

namespace DriverMaster.Services;

public class DeviceService
{
    public Task<List<DeviceInfo>> GetInstalledDevicesAsync() => Task.Run(() =>
    {
        var list = new List<DeviceInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPSignedDriver");
            foreach (ManagementObject obj in searcher.Get())
            {
                string? name = obj["DeviceName"]?.ToString();
                if (string.IsNullOrWhiteSpace(name)) continue;

                string deviceClass = obj["DeviceClass"]?.ToString() ?? "";
                string rawDate = obj["DriverDate"]?.ToString() ?? "";
                string formattedDate = "Неизвестно";
                if (rawDate.Length >= 8)
                {
                    formattedDate = $"{rawDate.Substring(6, 2)}.{rawDate.Substring(4, 2)}.{rawDate.Substring(0, 4)}";
                }

                string hwId = "Неизвестно";
                if (obj["HardWareID"] is string[] hwIds && hwIds.Length > 0)
                    hwId = hwIds[0];

                list.Add(new DeviceInfo
                {
                    Name = name,
                    Manufacturer = obj["Manufacturer"]?.ToString() ?? "Неизвестно",
                    Category = MapCategory(deviceClass, name),
                    DriverVersion = obj["DriverVersion"]?.ToString() ?? "Неизвестно",
                    DriverDate = formattedDate,
                    Status = (obj["Status"]?.ToString() ?? "OK") == "OK" ? "Работает нормально" : "Требует внимания",
                    DeviceId = obj["DeviceID"]?.ToString() ?? "Неизвестно",
                    HardwareId = hwId
                });
            }
        }
        catch { }

        return list.OrderBy(d => d.Category).ThenBy(d => d.Name).ToList();
    });

    private static string MapCategory(string deviceClass, string name)
    {
        string c = deviceClass.ToUpperInvariant();
        string n = name.ToUpperInvariant();
        if (c == "DISPLAY") return "Видеокарты";
        if (c == "PROCESSOR") return "Процессоры";
        if (c == "NET" && (n.Contains("WI-FI") || n.Contains("WIRELESS") || n.Contains("WLAN"))) return "Wi-Fi-адаптеры";
        if (c == "NET") return "Сетевые адаптеры";
        if (c == "BLUETOOTH") return "Bluetooth";
        if (c == "MEDIA" || c == "SOUND") return "Звуковые устройства";
        if (c == "USB") return "Контроллеры USB";
        if (c == "SYSTEM") return "Материнская плата";
        if (c == "MONITOR") return "Мониторы";
        if (c == "DISKDRIVE" || c == "SCSIADAPTER") return "Накопители";
        if (c == "KEYBOARD" || c == "MOUSE" || c == "HIDCLASS") return "Клавиатуры и мыши";
        return "Другие устройства";
    }
}

public class WindowsUpdateDriverService
{
    private IUpdateSession? _session;
    private ISearchResult? _lastSearchResult;

    public Task<List<DriverUpdate>> SearchDriverUpdatesAsync(
        List<DeviceInfo> installedDevices,
        IProgress<(string status, int percent)> progress) => Task.Run(() =>
    {
        var results = new List<DriverUpdate>();
        try
        {
            progress.Report(("Инициализация Windows Update Agent...", 15));
            _session = new UpdateSession();
            var searcher = _session.CreateUpdateSearcher();

            progress.Report(("Запрос доступных драйверов в Центре обновления Windows...", 45));
            _lastSearchResult = searcher.Search("IsInstalled=0 and Type='Driver'");

            progress.Report(("Сопоставление версий и оборудования...", 80));
            foreach (IUpdate update in _lastSearchResult.Updates)
            {
                if (update is IWindowsDriverUpdate driverUpdate)
                {
                    var matched = installedDevices.FirstOrDefault(d =>
                        (!string.IsNullOrEmpty(driverUpdate.DriverHardwareID) &&
                         d.HardwareId.Contains(driverUpdate.DriverHardwareID, StringComparison.OrdinalIgnoreCase)));

                    results.Add(new DriverUpdate
                    {
                        UpdateId = update.Identity.UpdateID,
                        DeviceName = string.IsNullOrWhiteSpace(driverUpdate.DriverModel) ? update.Title : driverUpdate.DriverModel,
                        Manufacturer = string.IsNullOrWhiteSpace(driverUpdate.DriverManufacturer) ? "Неизвестно" : driverUpdate.DriverManufacturer,
                        CurrentVersion = matched?.DriverVersion ?? "Неизвестно",
                        CurrentDate = matched?.DriverDate ?? "Неизвестно",
                        NewVersion = update.Title,
                        ReleaseDate = driverUpdate.DriverVerDate > DateTime.MinValue ? driverUpdate.DriverVerDate.ToString("dd.MM.yyyy") : "Неизвестно",
                        SizeBytes = (long)update.MaxDownloadSize,
                        Description = string.IsNullOrWhiteSpace(update.Description) ? "Официальное обновление драйвера через Windows Update." : update.Description,
                        HardwareId = driverUpdate.DriverHardwareID ?? "Неизвестно"
                    });
                }
            }
            progress.Report(("Сканирование завершено", 100));
        }
        catch (Exception ex)
        {
            progress.Report(($"Ошибка службы обновлений: {ex.Message}", 100));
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
                return (false, false, "Сессия поиска не инициализирована. Выполните повторное сканирование.");

            var updatesToProcess = new UpdateCollection();
            foreach (IUpdate u in _lastSearchResult.Updates)
            {
                if (u.Identity.UpdateID == target.UpdateId)
                {
                    updatesToProcess.Add(u);
                    break;
                }
            }

            if (updatesToProcess.Count == 0)
                return (false, false, "Пакет обновления больше не найден в кэше сессии.");

            progress.Report(("Загрузка пакета из Windows Update...", 30));
            var downloader = _session.CreateUpdateDownloader();
            downloader.Updates = updatesToProcess;
            var dlResult = downloader.Download();

            if (dlResult.ResultCode != OperationResultCode.orcSucceeded &&
                dlResult.ResultCode != OperationResultCode.orcSucceededWithErrors)
            {
                return (false, false, $"Ошибка загрузки (код: {dlResult.ResultCode}).");
            }

            progress.Report(("Установка драйвера в систему...", 75));
            var installer = _session.CreateUpdateInstaller();
            installer.Updates = updatesToProcess;
            var instResult = installer.Install();

            progress.Report(("Завершено", 100));
            bool ok = instResult.ResultCode == OperationResultCode.orcSucceeded ||
                      instResult.ResultCode == OperationResultCode.orcSucceededWithErrors;

            return (ok, instResult.RebootRequired, ok ? "" : $"Ошибка установки (код: {instResult.ResultCode})");
        }
        catch (Exception ex)
        {
            return (false, false, ex.Message);
        }
    });
}

public static class MaintenanceService
{
    public static Task<(bool ok, string message)> CreateRestorePointAsync() => Task.Run(() =>
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Checkpoint-Computer -Description 'DriverMaster Backup' -RestorePointType 'DEVICE_DRIVER_INSTALL'\"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            string err = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            return proc.ExitCode == 0
                ? (true, "Точка восстановления Windows успешно создана.")
                : (false, $"Не удалось создать точку восстановления: {err}");
        }
        catch (Exception ex) { return (false, ex.Message); }
    });

    public static Task<(bool ok, string message)> BackupDriversAsync(string destinationFolder) => Task.Run(() =>
    {
        try
        {
            Directory.CreateDirectory(destinationFolder);
            var psi = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/export-driver * \"{destinationFolder}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            proc.WaitForExit();
            return proc.ExitCode == 0
                ? (true, $"Резервная копия драйверов сохранена в {destinationFolder}")
                : (false, "Ошибка экспорта драйверов через pnputil.");
        }
        catch (Exception ex) { return (false, ex.Message); }
    });

    public static Task<(bool ok, string message)> RestoreDriversAsync(string sourceFolder) => Task.Run(() =>
    {
        try
        {
            if (!Directory.Exists(sourceFolder))
                return (false, "Папка с резервной копией не найдена.");

            var psi = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/add-driver \"{sourceFolder}\\*.inf\" /subdirs /install",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            proc.WaitForExit();
            return (true, "Восстановление драйверов из резервной копии завершено.");
        }
        catch (Exception ex) { return (false, ex.Message); }
    });
}

public static class StorageService
{
    private static readonly string BaseDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriverMaster");
    private static readonly string JournalPath = Path.Combine(BaseDir, "journal.json");
    private static readonly string SettingsPath = Path.Combine(BaseDir, "settings.json");

    public static List<JournalEntry> LoadJournal()
    {
        try
        {
            if (!File.Exists(JournalPath)) return new();
            return JsonSerializer.Deserialize<List<JournalEntry>>(File.ReadAllText(JournalPath)) ?? new();
        }
        catch { return new(); }
    }

    public static void SaveJournal(IEnumerable<JournalEntry> entries)
    {
        Directory.CreateDirectory(BaseDir);
        File.WriteAllText(JournalPath, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new();
        }
        catch { return new(); }
    }

    public static void SaveSettings(AppSettings settings)
    {
        Directory.CreateDirectory(BaseDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }
}
