namespace DriverMaster.Models;

public class DeviceInfo
{
    public string Name { get; set; } = "Неизвестно";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string Model { get; set; } = "Неизвестно";
    public string Category { get; set; } = "Другие устройства";
    public string DriverVersion { get; set; } = "Неизвестно";
    public string DriverDate { get; set; } = "Неизвестно";
    public string Status { get; set; } = "Работает нормально";
    public string DeviceId { get; set; } = "Неизвестно";
    public string HardwareId { get; set; } = "Неизвестно";
    public string InfName { get; set; } = "Неизвестно";
    public bool IsSigned { get; set; }
    public string SignedText => IsSigned ? "Подписан (WHQL / Цифровая)" : "Без цифровой подписи";
}
