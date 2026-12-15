using CommunityToolkit.Mvvm.ComponentModel;

namespace DriverMaster.Models;

public partial class DriverUpdate : ObservableObject
{
    [ObservableProperty] private bool _isSelected = true;
    [ObservableProperty] private string _status = "Доступно обновление";
    [ObservableProperty] private double _progress;

    public string DeviceName { get; set; } = "Неизвестно";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string CurrentVersion { get; set; } = "Неизвестно";
    public string CurrentDate { get; set; } = "Неизвестно";
    public string NewVersion { get; set; } = "Неизвестно";
    public string ReleaseDate { get; set; } = "Неизвестно";
    public long SizeBytes { get; set; }
    public string FormattedSize => FormatSize(SizeBytes);
    public string Source { get; set; } = "Windows Update (Центр обновления Windows)";
    public string Description { get; set; } = "Официальное обновление драйвера из каталога Microsoft Windows Update.";
    public string UpdateId { get; set; } = "";
    public string HardwareId { get; set; } = "Неизвестно";

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "Неизвестно";
        double mb = bytes / (1024.0 * 1024.0);
        return mb < 1024 ? $"{mb:F1} МБ" : $"{mb / 1024.0:F2} ГБ";
    }
}
