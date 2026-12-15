namespace DriverMaster.Models;

public sealed class DeviceInfo
{
    public string Name { get; set; } = "";
    public string DeviceId { get; set; } = "";
    public string Manufacturer { get; set; } = "";
    public int StatusCode { get; set; }
    public string Status => StatusCode == 0 ? "Работает нормально" : $"Код проблемы: {StatusCode}";
}
