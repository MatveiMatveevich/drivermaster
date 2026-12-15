namespace DriverMaster.Models;

public sealed class DeviceInfo
{
    public string Name { get; set; } = "Неизвестное устройство";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string Model { get; set; } = "Неизвестно";
    public string Category { get; set; } = "Другие устройства";
    public string DriverVersion { get; set; } = "Неизвестно";
    public DateTime? DriverDate { get; set; }
    public string DriverDateText => DriverDate?.ToString("dd.MM.yyyy") ?? "Неизвестно";
    public string Status { get; set; } = "Неизвестно";
    public string DeviceId { get; set; } = "Неизвестно";
    public string HardwareIdText { get; set; } = "Неизвестно";
    public List<string> HardwareIds { get; set; } = [];
    public string DriverInf { get; set; } = "Неизвестно";
    public bool HasDriver => !string.IsNullOrWhiteSpace(DriverVersion) && DriverVersion != "Неизвестно";
}
