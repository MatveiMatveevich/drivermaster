namespace DriverMaster.Models;

public sealed class DriverUpdate
{
    public string Title { get; set; } = "";
    public string UpdateId { get; set; } = "";
    public int Revision { get; set; }
    public bool Downloaded { get; set; }
    public bool EulaAccepted { get; set; }
    public bool IsSelected { get; set; } = true;
    public string Id => $"{UpdateId}:{Revision}";
}
