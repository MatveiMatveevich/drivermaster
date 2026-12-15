using System.Management;
using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class DeviceService
{
    public Task<List<DeviceInfo>> GetDevicesAsync(IProgress<int>? progress = null) => Task.Run(() => GetDevices(progress));

    private static List<DeviceInfo> GetDevices(IProgress<int>? progress)
    {
        var drivers = new Dictionary<string, (string Version, DateTime? Date, string Inf, string Manufacturer)>(StringComparer.OrdinalIgnoreCase);
        using (var signedSearcher = new ManagementObjectSearcher("SELECT DeviceID, DriverVersion, DriverDate, InfName, Manufacturer FROM Win32_PnPSignedDriver"))
        using (var signedResults = signedSearcher.Get())
        {
            foreach (ManagementObject item in signedResults)
            {
                using (item)
                {
                    var id = ReadString(item, "DeviceID");
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    drivers[id] = (
                        ReadString(item, "DriverVersion"),
                        ReadDate(item["DriverDate"]),
                        ReadString(item, "InfName"),
                        ReadString(item, "Manufacturer"));
                }
            }
        }

        var devices = new List<DeviceInfo>();
        var checkedCount = 0;
        using var searcher = new ManagementObjectSearcher("SELECT Name, Manufacturer, PNPClass, PNPDeviceID, HardwareID, Status, ConfigManagerErrorCode FROM Win32_PnPEntity");
        using var results = searcher.Get();
        foreach (ManagementObject item in results)
        {
            using (item)
            {
                checkedCount++;
                progress?.Report(checkedCount);
                var id = ReadString(item, "PNPDeviceID");
                if (string.IsNullOrWhiteSpace(id)) continue;
                var name = ReadString(item, "Name");
                var manufacturer = ReadString(item, "Manufacturer");
                var pnpClass = ReadString(item, "PNPClass");
                var hardwareIds = ReadStringArray(item["HardwareID"]);
                drivers.TryGetValue(id, out var driver);
                var errorCode = ReadInt(item["ConfigManagerErrorCode"]);
                var status = errorCode == 0
                    ? (ReadString(item, "Status") is "OK" or "" ? "Работает" : ReadString(item, "Status"))
                    : $"Проблема (код {errorCode})";

                devices.Add(new DeviceInfo
                {
                    Name = EmptyFallback(name),
                    Model = EmptyFallback(name),
                    Manufacturer = EmptyFallback(!string.IsNullOrWhiteSpace(driver.Manufacturer) ? driver.Manufacturer : manufacturer),
                    Category = Categorize(pnpClass, id, name),
                    DriverVersion = EmptyFallback(driver.Version),
                    DriverDate = driver.Date,
                    Status = status,
                    DeviceId = id,
                    HardwareIds = hardwareIds,
                    HardwareIdText = hardwareIds.Count == 0 ? id : string.Join(Environment.NewLine, hardwareIds),
                    DriverInf = EmptyFallback(driver.Inf)
                });
            }
        }

        return devices.OrderBy(d => d.Category).ThenBy(d => d.Name).ToList();
    }

    private static string ReadString(ManagementBaseObject item, string property)
    {
        try { return Convert.ToString(item[property])?.Trim() ?? ""; }
        catch { return ""; }
    }

    private static int ReadInt(object? value)
    {
        try { return Convert.ToInt32(value); }
        catch { return 0; }
    }

    private static DateTime? ReadDate(object? value)
    {
        try
        {
            if (value is DateTime date) return date;
            var text = Convert.ToString(value);
            if (string.IsNullOrWhiteSpace(text)) return null;
            if (DateTime.TryParse(text, out var parsed)) return parsed;
            return ManagementDateTimeConverter.ToDateTime(text);
        }
        catch { return null; }
    }

    private static List<string> ReadStringArray(object? value)
    {
        if (value is string one) return [one];
        if (value is Array array) return array.Cast<object?>().Select(v => Convert.ToString(v) ?? "").Where(v => v.Length > 0).ToList();
        return [];
    }

    private static string EmptyFallback(string? value) => string.IsNullOrWhiteSpace(value) ? "Неизвестно" : value;

    private static string Categorize(string pnpClass, string id, string name)
    {
        var c = (pnpClass + " " + id + " " + name).ToUpperInvariant();
        if (c.Contains("DISPLAY") || c.Contains("VIDEO") || c.Contains("VGA")) return "Видеокарты";
        if (c.Contains("NET") || c.Contains("WIFI") || c.Contains("WI-FI") || c.Contains("WIRELESS")) return "Сетевые адаптеры";
        if (c.Contains("BLUETOOTH")) return "Bluetooth";
        if (c.Contains("MEDIA") || c.Contains("AUDIO") || c.Contains("SOUND")) return "Звуковые устройства";
        if (c.Contains("USB")) return "Контроллеры USB";
        if (c.Contains("MONITOR")) return "Мониторы";
        if (c.Contains("DISK") || c.Contains("STORAGE") || c.Contains("SCSI")) return "Накопители";
        if (c.Contains("HID") || c.Contains("KEYBOARD") || c.Contains("MOUSE")) return "Клавиатуры и мыши";
        if (c.Contains("PROCESSOR") || c.Contains("CPU")) return "Процессоры";
        if (c.Contains("SYSTEM")) return "Системные устройства";
        return "Другие устройства";
    }
}
