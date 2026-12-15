namespace DriverMaster.Models;
public sealed class LogEntry
{
 public string Driver { get; set; } = "";
 public string OldVersion { get; set; } = "";
 public string NewVersion { get; set; } = "";
 public DateTime Date { get; set; } = DateTime.Now;
 public string Result { get; set; } = "";
 public string Error { get; set; } = "";
}
