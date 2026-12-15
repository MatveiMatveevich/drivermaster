using System.IO;

namespace DriverMaster.Models;

public class AppSettings
{
    public bool AutoStart { get; set; } = false;
    public bool ScanOnStartup { get; set; } = false;
    public bool EnableAnimations { get; set; } = true;
    public bool ShowNotifications { get; set; } = true;
    public bool CreateRestorePointBeforeInstall { get; set; } = true;
    public string ThemeMode { get; set; } = "Фиолетовая (DriverMaster)";
    public string Language { get; set; } = "Русский";
    public string BackupFolder { get; set; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DriverMaster", "Backups");
    public string DownloadFolder { get; set; } = Path.Combine(
        Path.GetTempPath(), "DriverMasterDownloads");
}
