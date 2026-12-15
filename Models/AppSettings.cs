namespace DriverMaster.Models;

public sealed class AppSettings
{
    public bool AutoStart { get; set; }
    public bool CheckUpdatesAtStartup { get; set; }
    public bool EnableAnimations { get; set; } = true;
    public bool CreateRestorePointBeforeInstall { get; set; } = true;
    public bool Notifications { get; set; } = true;
    public string Theme { get; set; } = "Фиолетовая";
    public string Language { get; set; } = "Русский";
    public string BackupFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DriverMaster Backups");
    public string DownloadFolder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DriverMaster", "Downloads");
}
