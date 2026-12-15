using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace DriverMaster.Models;

public sealed class DriverUpdate : INotifyPropertyChanged
{
    private bool _isSelected = true;
    public string Title { get; set; } = "";
    public string UpdateId { get; set; } = "";
    public int Revision { get; set; }
    public bool Downloaded { get; set; }
    public bool EulaAccepted { get; set; }
    public long SizeBytes { get; set; }
    public string NewVersion { get; set; } = "Не указана";
    public DateTime? ReleaseDate { get; set; }
    public string CurrentVersion { get; set; } = "Не найден";
    public DateTime? CurrentDate { get; set; }
    public string Provider { get; set; } = "";
    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected == value) return; _isSelected = value; OnPropertyChanged(); }
    }
    public string Id => $"{UpdateId}:{Revision}";
    public string SizeText => FormatSize(SizeBytes);
    public string NewDateText => ReleaseDate?.ToString("dd.MM.yyyy") ?? "Нет данных";
    public string CurrentDateText => CurrentDate?.ToString("dd.MM.yyyy") ?? "Нет данных";

    public static string FormatSize(long bytes)
    {
        if (bytes <= 0) return "Неизвестно";
        string[] units = ["Б", "КБ", "МБ", "ГБ", "ТБ"];
        double size = bytes;
        var unit = 0;
        while (size >= 1024 && unit < units.Length - 1) { size /= 1024; unit++; }
        return $"{size:0.##} {units[unit]}";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
