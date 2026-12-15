using System;

namespace DriverMaster.Models;

public class JournalEntry
{
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string DriverName { get; set; } = "";
    public string OldVersion { get; set; } = "";
    public string NewVersion { get; set; } = "";
    public string Result { get; set; } = "Успешно";
    public string ErrorReason { get; set; } = "-";
}
