using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class DevicesViewModel : ObservableObject
{
    private readonly AppState _state;
    private string _searchText = "";
    private string _selectedCategory = "Все категории";
    private DeviceInfo? _selectedDevice;
    public ObservableCollection<DeviceInfo> Devices => _state.Devices;
    public ICollectionView FilteredDevices { get; }
    public ObservableCollection<string> Categories { get; } = ["Все категории", "Видеокарты", "Процессоры", "Сетевые адаптеры", "Bluetooth", "Звуковые устройства", "Контроллеры USB", "Мониторы", "Накопители", "Клавиатуры и мыши", "Системные устройства", "Другие устройства"];
    public string SearchText { get => _searchText; set { if (SetProperty(ref _searchText, value)) FilteredDevices.Refresh(); } }
    public string SelectedCategory { get => _selectedCategory; set { if (SetProperty(ref _selectedCategory, value)) FilteredDevices.Refresh(); } }
    public DeviceInfo? SelectedDevice { get => _selectedDevice; set => SetProperty(ref _selectedDevice, value); }
    public int DeviceCount => Devices.Count;

    public DevicesViewModel(AppState state)
    {
        _state = state;
        FilteredDevices = CollectionViewSource.GetDefaultView(Devices);
        FilteredDevices.Filter = Filter;
        Devices.CollectionChanged += (_, _) => { OnPropertyChanged(nameof(DeviceCount)); FilteredDevices.Refresh(); };
    }

    private bool Filter(object value)
    {
        if (value is not DeviceInfo device) return false;
        if (SelectedCategory != "Все категории" && device.Category != SelectedCategory) return false;
        if (string.IsNullOrWhiteSpace(SearchText)) return true;
        return device.Name.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || device.Manufacturer.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || device.DeviceId.Contains(SearchText, StringComparison.OrdinalIgnoreCase)
            || device.HardwareIdText.Contains(SearchText, StringComparison.OrdinalIgnoreCase);
    }
}
