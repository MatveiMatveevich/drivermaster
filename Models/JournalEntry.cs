namespace DriverMaster.Models;

public sealed class JournalEntry
{
    public DateTime Date { get; set; } = DateTime.Now;
    public string DriverName { get; set; } = "";
    public string OldVersion { get; set; } = "Неизвестно";
    public string NewVersion { get; set; } = "Неизвестно";
    public string Result { get; set; } = "";
    public string Details { get; set; } = "";
    public bool RebootRequired { get; set; }
    public string DateText => Date.ToString("dd.MM.yyyy HH:mm:ss");
}
