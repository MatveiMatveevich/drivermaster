using System.Collections.ObjectModel;
using DriverMaster.Helpers;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public class JournalViewModel : ObservableObject
{
    private readonly LoggingService _logging;
    private List<JournalEntry> _allEntries = new();
    private string _selectedFilter = "Все операции";

    public List<string> Filters { get; } = new()
    {
        "Все операции",
        "Успешные",
        "Ошибки",
        "Требуется перезагрузка"
    };

    public ObservableCollection<JournalEntry> FilteredEntries { get; } = new();

    public string SelectedFilter
    {
        get => _selectedFilter;
        set
        {
            if (SetProperty(ref _selectedFilter, value))
                ApplyFilter();
        }
    }

    public JournalViewModel(LoggingService logging)
    {
        _logging = logging;
        Reload();
    }

    public void Reload()
    {
        _allEntries = _logging.LoadEntries();
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        IEnumerable<JournalEntry> q = _allEntries;
        q = SelectedFilter switch
        {
            "Успешные" => q.Where(e => e.Result == "Успешно"),
            "Ошибки" => q.Where(e => e.Result == "Ошибка"),
            "Требуется перезагрузка" => q.Where(e => e.Result == "Требуется перезагрузка"),
            _ => q
        };

        FilteredEntries.Clear();
        foreach (var item in q)
            FilteredEntries.Add(item);
    }
}
