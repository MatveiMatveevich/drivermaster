using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace DriverMaster.Models;

public class DeviceInfo
{
    public string Name { get; set; } = "Неизвестно";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string Category { get; set; } = "Другие устройства";
    public string DriverVersion { get; set; } = "Неизвестно";
    public string DriverDate { get; set; } = "Неизвестно";
    public string Status { get; set; } = "Работает нормально";
    public string DeviceId { get; set; } = "Неизвестно";
    public string HardwareId { get; set; } = "Неизвестно";
}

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
    public string Description { get; set; } = "";
    public string UpdateId { get; set; } = "";
    public string HardwareId { get; set; } = "";

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "Неизвестно";
        double mb = bytes / (1024.0 * 1024.0);
        return mb < 1024 ? $"{mb:F1} МБ" : $"{mb / 1024.0:F2} ГБ";
    }
}

public class JournalEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string DriverName { get; set; } = "";
    public string OldVersion { get; set; } = "";
    public string NewVersion { get; set; } = "";
    public string Result { get; set; } = "Успешно";
    public string ErrorReason { get; set; } = "-";
}

public class AppSettings
{
    public bool AutoStart { get; set; } = false;
    public bool CheckUpdatesOnStart { get; set; } = false;
    public bool EnableAnimations { get; set; } = true;
    public bool CreateRestorePointBeforeInstall { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public string Theme { get; set; } = "VioletDark";
    public string Language { get; set; } = "Русский";
    public string BackupFolder { get; set; } = @"C:\DriverMaster\Backups";
    public string TempDownloadFolder { get; set; } = @"C:\DriverMaster\Downloads";
}
