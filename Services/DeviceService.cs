using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Threading.Tasks;
using DriverMaster.Models;

namespace DriverMaster.Services;

public class DeviceService
{
    public Task<List<DeviceInfo>> GetInstalledDevicesAsync() => Task.Run(() =>
    {
        var list = new List<DeviceInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPSignedDriver");
            foreach (ManagementBaseObject obj in searcher.Get())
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

                string statusRaw = obj["Status"]?.ToString() ?? "OK";

                list.Add(new DeviceInfo
                {
                    Name = name,
                    Model = obj["Description"]?.ToString() ?? name,
                    Manufacturer = obj["Manufacturer"]?.ToString() ?? "Неизвестно",
                    Category = MapCategory(deviceClass, name),
                    DriverVersion = obj["DriverVersion"]?.ToString() ?? "Неизвестно",
                    DriverDate = formattedDate,
                    Status = statusRaw == "OK" ? "Работает нормально" : $"Требует внимания ({statusRaw})",
                    DeviceId = obj["DeviceID"]?.ToString() ?? "Неизвестно",
                    HardwareId = hwId
                });
            }
        }
        catch
        {
            // Игнорируем единичные ограничения доступа WMI
        }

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
