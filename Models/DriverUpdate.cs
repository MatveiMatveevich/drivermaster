namespace DriverMaster.Models;
public sealed class DriverUpdate
{
 public bool Selected { get; set; } = true;
 public string Device { get; set; } = "Неизвестно";
 public string Manufacturer { get; set; } = "Неизвестно";
 public string CurrentVersion { get; set; } = "Неизвестно";
 public string CurrentDate { get; set; } = "Неизвестно";
 public string NewVersion { get; set; } = "Неизвестно";
 public string ReleaseDate { get; set; } = "Неизвестно";
 public string Size { get; set; } = "Неизвестно";
 public string Status { get; set; } = "Доступно";
 public string Description { get; set; } = "";
 public string UpdateId { get; set; } = "";
}
