using System.Management;
using DriverMaster.Models;
namespace DriverMaster.Services;
public sealed class DeviceService
{
 public Task<List<DeviceInfo>> GetDevicesAsync() => Task.Run(() =>
 {
  var list = new List<DeviceInfo>();
  using var searcher = new ManagementObjectSearcher(
   "SELECT * FROM Win32_PnPSignedDriver");
  foreach (ManagementObject d in searcher.Get())
  {
   string Get(string key) => Convert.ToString(d[key]) is { Length: > 0 } s ? s : "Неизвестно";
   var name = Get("DeviceName");
   var cls = Get("DeviceClass").ToUpperInvariant();
   list.Add(new DeviceInfo {
    Name=name, Manufacturer=Get("Manufacturer"), Model=Get("DeviceName"),
    DriverVersion=Get("DriverVersion"),
    DriverDate=FormatWmiDate(Get("DriverDate")),
    DeviceId=Get("DeviceID"), HardwareId=Get("HardwareID"),
    Status="Установлен", Category=CategoryFor(cls, name)
   });
  }
  return list.OrderBy(x => x.Category).ThenBy(x => x.Name).ToList();
 });
 private static string FormatWmiDate(object? value)
 {
  var s = Convert.ToString(value);
  if (string.IsNullOrWhiteSpace(s)) return "Неизвестно";
  try { return ManagementDateTimeConverter.ToDateTime(s).ToString("dd.MM.yyyy"); }
  catch { return "Неизвестно"; }
 }
 private static string CategoryFor(string cls, string name)
 {
  if (cls.Contains("DISPLAY")) return "Видеокарты";
  if (cls.Contains("NET")) return "Сетевые адаптеры";
  if (cls.Contains("MEDIA") || name.Contains("audio", StringComparison.OrdinalIgnoreCase)) return "Звуковые устройства";
  if (cls.Contains("USB")) return "Контроллеры USB";
  if (cls.Contains("MONITOR")) return "Мониторы";
  if (cls.Contains("BLUETOOTH")) return "Bluetooth";
  if (cls.Contains("PROCESSOR")) return "Процессоры";
  return "Другие устройства";
 }
}
