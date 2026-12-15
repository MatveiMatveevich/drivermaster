using DriverMaster.Services;

namespace DriverMaster.Models;

public sealed class DriverUpdate : ObservableObject
{
    private bool _isSelected;
    private string _status = "Доступно";

    public string UpdateId { get; set; } = "";
    public string Title { get; set; } = "Неизвестное обновление";
    public string Manufacturer { get; set; } = "Неизвестно";
    public string DeviceName { get; set; } = "Неизвестно";
    public string OldVersion { get; set; } = "Неизвестно";
    public string OldDate { get; set; } = "Неизвестно";
    public string NewVersion { get; set; } = "Неизвестно";
    public DateTime? ReleaseDate { get; set; }
    public string ReleaseDateText => ReleaseDate?.ToString("dd.MM.yyyy") ?? "Неизвестно";
    public long? DownloadSizeBytes { get; set; }
    public string SizeText => DownloadSizeBytes.HasValue ? SizeFormatter.Format(DownloadSizeBytes.Value) : "Неизвестно";
    public string Description { get; set; } = "Описание не предоставлено Windows Update.";
    public string Source { get; set; } = "Windows Update";
    public bool IsDownloaded { get; set; }

    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }
}
