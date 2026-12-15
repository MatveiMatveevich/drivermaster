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
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceName, Manufacturer, Description, DriverVersion, DriverDate, DeviceID, HardWareID, InfName, IsSigned, DeviceClass FROM Win32_PnPSignedDriver");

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

                devices.Add(new DeviceInfo
                {
                    Name = name,
                    Manufacturer = obj["Manufacturer"]?.ToString() ?? "Неизвестно",
                    Model = obj["Description"]?.ToString() ?? name,
                    Category = MapCategory(devClass, name),
                    DriverVersion = obj["DriverVersion"]?.ToString() ?? "Неизвестно",
                    DriverDate = formattedDate,
                    Status = "Работает нормально",
                    DeviceId = obj["DeviceID"]?.ToString() ?? "Неизвестно",
                    HardwareId = primaryHwId,
                    InfName = obj["InfName"]?.ToString() ?? "Неизвестно",
                    IsSigned = obj["IsSigned"] is bool b && b
                });
            }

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
