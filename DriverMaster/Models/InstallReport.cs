namespace DriverMaster.Models;

public sealed class InstallReport
{
    public int Succeeded { get; set; }
    public int Failed { get; set; }
    public bool RebootRequired { get; set; }
}
