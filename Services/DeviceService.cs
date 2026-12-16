using System.Management;
using DriverMaster.Models;

namespace DriverMaster.Services;

public class DeviceService
{
    public async Task<List<DeviceInfo>> GetInstalledDevicesAsync(IProgress<(string stage, int count)>? progress = null)
    {
        return await Task.Run(() =>
        {
            var devices = new List<DeviceInfo>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            using (var searcher = new ManagementObjectSearcher(
                "SELECT DeviceName, Manufacturer, Description, DriverVersion, DriverDate, DeviceID, HardWareID, InfName, IsSigned, DeviceClass FROM Win32_PnPSignedDriver"))
            {
                int count = 0;
                foreach (ManagementObject obj in searcher.Get())
                {
                    string? name = obj["DeviceName"]?.ToString();
                    if (string.IsNullOrWhiteSpace(name)) continue;

                    count++;
                    if (count % 8 == 0)
                        progress?.Report(($"Проверка устройства: {name}", count));

                    string rawDate = obj["DriverDate"]?.ToString() ?? "";
                    string formattedDate = ParseWmiDate(rawDate);
                    string[]? hwIds = obj["HardWareID"] as string[];
                    string primaryHwId = hwIds is { Length: > 0 } ? hwIds[0] : "Неизвестно";
                    string devClass = obj["DeviceClass"]?.ToString() ?? "";
                    string devId = obj["DeviceID"]?.ToString() ?? "Неизвестно";

                    seenIds.Add(devId);

                    devices.Add(new DeviceInfo
                    {
                        Name = name,
                        Manufacturer = obj["Manufacturer"]?.ToString() ?? "Неизвестно",
                        Model = obj["Description"]?.ToString() ?? name,
                        Category = MapCategory(devClass, name),
                        DriverVersion = obj["DriverVersion"]?.ToString() ?? "Неизвестно",
                        DriverDate = formattedDate,
                        Status = "Работает нормально",
                        DeviceId = devId,
                        HardwareId = primaryHwId,
                        InfName = obj["InfName"]?.ToString() ?? "Неизвестно",
                        IsSigned = obj["IsSigned"] is bool b && b
                    });
                }
            }

            // Дополнительно проверяем Win32_PnPEntity на устройства с ошибками / без установленного драйвера
            try
            {
                using var errSearcher = new ManagementObjectSearcher(
                    "SELECT Name, Manufacturer, Description, DeviceID, HardwareID, PNPClass, ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0");
                foreach (ManagementObject obj in errSearcher.Get())
                {
                    string devId = obj["DeviceID"]?.ToString() ?? Guid.NewGuid().ToString();
                    string name = obj["Name"]?.ToString() ?? obj["Description"]?.ToString() ?? "Неизвестное устройство";
                    string[]? hwIds = obj["HardwareID"] as string[];
                    string primaryHwId = hwIds is { Length: > 0 } ? hwIds[0] : "Неизвестно";
                    string devClass = obj["PNPClass"]?.ToString() ?? "";
                    int errCode = 0;
                    try { errCode = Convert.ToInt32(obj["ConfigManagerErrorCode"]); } catch { }

                    string statusText = errCode == 28
                        ? "Драйвер не установлен (Код 28)"
                        : $"Требуется внимание (Код ошибки {errCode})";

                    var existing = devices.FirstOrDefault(d => d.DeviceId.Equals(devId, StringComparison.OrdinalIgnoreCase));
                    if (existing != null)
                    {
                        existing.Status = statusText;
                        if (existing.HardwareId == "Неизвестно" && primaryHwId != "Неизвестно")
                            existing.HardwareId = primaryHwId;
                    }
                    else if (!seenIds.Contains(devId))
                    {
                        devices.Add(new DeviceInfo
                        {
                            Name = name,
                            Manufacturer = obj["Manufacturer"]?.ToString() ?? "Неизвестно",
                            Model = obj["Description"]?.ToString() ?? name,
                            Category = MapCategory(devClass, name),
                            DriverVersion = "Не установлен",
                            DriverDate = "—",
                            Status = statusText,
                            DeviceId = devId,
                            HardwareId = primaryHwId,
                            InfName = "Не установлен",
                            IsSigned = false
                        });
                    }
                }
            }
            catch { }

            return devices.OrderBy(d => d.Category).ThenBy(d => d.Name).ToList();
        });
    }

    private static string ParseWmiDate(string wmiDate)
    {
        if (wmiDate.Length >= 8 &&
            int.TryParse(wmiDate[..4], out int y) &&
            int.TryParse(wmiDate.Substring(4, 2), out int m) &&
            int.TryParse(wmiDate.Substring(6, 2), out int d))
        {
            return $"{d:D2}.{m:D2}.{y}";
        }
        return "Неизвестно";
    }

    private static string MapCategory(string deviceClass, string name)
    {
        string cls = deviceClass.ToUpperInvariant();
        string lowerName = name.ToLowerInvariant();

        if (cls == "DISPLAY") return "Видеокарты";
        if (cls == "PROCESSOR") return "Процессоры";
        if (cls == "NET")
        {
            if (lowerName.Contains("wi-fi") || lowerName.Contains("wireless") || lowerName.Contains("wlan"))
                return "Wi-Fi-адаптеры";
            return "Сетевые адаптеры";
        }
        if (cls == "BLUETOOTH") return "Bluetooth";
        if (cls is "MEDIA" or "AUDIOENDPOINT") return "Звуковые устройства";
        if (cls == "USB") return "Контроллеры USB";
        if (cls == "SYSTEM") return "Материнская плата";
        if (cls == "MONITOR") return "Мониторы";
        if (cls is "DISKDRIVE" or "SCSIADAPTER" or "HDC") return "Накопители";
        if (cls is "KEYBOARD" or "MOUSE" or "HIDCLASS") return "Клавиатуры и мыши";

        return "Другие устройства";
    }
}
