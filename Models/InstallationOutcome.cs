namespace DriverMaster.Models;

public sealed class InstallationOutcome
{
    public string UpdateId { get; set; } = "";
    public string Title { get; set; } = "Обновление драйвера";
    public bool Success { get; set; }
    public string Status { get; set; } = "Неизвестно";
    public string Error { get; set; } = "";
    public bool RebootRequired { get; set; }
}
