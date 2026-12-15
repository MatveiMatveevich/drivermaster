namespace DriverMaster.Models;

public class JournalEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string FormattedDate => Timestamp.ToString("dd.MM.yyyy HH:mm");
    public string DriverName { get; set; } = "";
    public string OldVersion { get; set; } = "Неизвестно";
    public string NewVersion { get; set; } = "Неизвестно";
    public string Result { get; set; } = "Успешно";
    public string ErrorReason { get; set; } = "—";
}
