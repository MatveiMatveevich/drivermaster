namespace DriverMaster.Models;

public class AppSettings
{
    public bool AutoStart { get; set; } = false;
    public bool CheckUpdatesOnStart { get; set; } = false;
    public bool EnableAnimations { get; set; } = true;
    public bool CreateRestorePointBeforeInstall { get; set; } = true;
    public bool EnableNotifications { get; set; } = true;
    public string Theme { get; set; } = "Фиолетовая";
    public string Language { get; set; } = "Русский";
    public string BackupFolder { get; set; } = @"C:\DriverMaster\Backups";
    public string TempDownloadFolder { get; set; } = @"C:\DriverMaster\Downloads";
}
