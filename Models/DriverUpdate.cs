using DriverMaster.Helpers;

namespace DriverMaster.Models;

public class DriverUpdate : ObservableObject
{
    private bool _isSelected = true;
    private string _status = "Доступно обновление";
    private int _progress;

    public event Action? SelectionChanged;

    public bool IsSelected
    {
        get => _isSelected;
        set
        {
            if (SetProperty(ref _isSelected, value))
                SelectionChanged?.Invoke();
        }
    }

    public string Title { get; set; } = "Неизвестно";
    public string DeviceName { get; set; } = "Неизвестно";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string CurrentVersion { get; set; } = "Неизвестно";
    public string CurrentDate { get; set; } = "Неизвестно";
    public string NewVersion { get; set; } = "Неизвестно";
    public string ReleaseDate { get; set; } = "Неизвестно";
    public long SizeBytes { get; set; }
    public string FormattedSize => SizeFormatter.FormatBytes(SizeBytes);
    public string Description { get; set; } = "Официальный пакет драйвера из каталога Windows Update.";
    public string Source { get; set; } = "Windows Update (Доверенный источник)";
    public string HardwareId { get; set; } = "";
    public bool RequiresReboot { get; set; }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public int Progress
    {
        get => _progress;
        set => SetProperty(ref _progress, value);
    }

    internal object? NativeUpdate { get; set; }
    internal Services.GamingRuntimeSpec? RuntimeSpec { get; set; }
}
