using System.Collections.ObjectModel;
using System.Windows.Data;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class JournalViewModel : ObservableObject
{
    private string _filter = "Все операции";
    private readonly AppState _state;
    public ObservableCollection<JournalEntry> Entries => _state.Journal;
    public ICollectionView FilteredEntries { get; }
    public string Filter { get => _filter; set { if (SetProperty(ref _filter, value)) FilteredEntries.Refresh(); } }
    public ObservableCollection<string> Filters { get; } = ["Все операции", "Успешные", "Ошибки", "Требуется перезагрузка"];

    public JournalViewModel(AppState state)
    {
        _state = state;
        FilteredEntries = CollectionViewSource.GetDefaultView(Entries);
        FilteredEntries.Filter = FilterEntry;
        Entries.CollectionChanged += (_, _) => FilteredEntries.Refresh();
    }

    private bool FilterEntry(object item)
    {
        if (item is not JournalEntry entry) return false;
        return Filter switch
        {
            "Успешные" => entry.Result == "Успешно",
            "Ошибки" => entry.Result == "Ошибка",
            "Требуется перезагрузка" => entry.RebootRequired,
            _ => true
        };
    }
}
