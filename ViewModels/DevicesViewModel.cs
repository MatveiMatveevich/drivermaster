using System.Collections.ObjectModel;
using System.Windows.Input;
using DriverMaster.Helpers;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public class DevicesViewModel : ObservableObject
{
    private readonly DeviceService _deviceService;
    private List<DeviceInfo> _allDevices = new();
    private string _selectedCategory = "Все категории";
    private string _searchQuery = "";
    private DeviceInfo? _selectedDevice;

    public List<string> Categories { get; } = new()
    {
        "Все категории",
        "Видеокарты",
        "Процессоры",
        "Сетевые адаптеры",
        "Wi-Fi-адаптеры",
        "Bluetooth",
        "Звуковые устройства",
        "Контроллеры USB",
        "Материнская плата",
        "Мониторы",
        "Накопители",
        "Клавиатуры и мыши",
        "Другие устройства"
    };

    public ObservableCollection<DeviceInfo> FilteredDevices { get; } = new();

    public string SelectedCategory
    {
        get => _selectedCategory;
        set
        {
            if (SetProperty(ref _selectedCategory, value))
                ApplyFilter();
        }
    }

    public string SearchQuery
    {
        get => _searchQuery;
        set
        {
            if (SetProperty(ref _searchQuery, value))
                ApplyFilter();
        }
    }

    public DeviceInfo? SelectedDevice
    {
        get => _selectedDevice;
        set => SetProperty(ref _selectedDevice, value);
    }

    public ICommand RefreshCommand { get; }
    public ICommand CloseDetailsCommand { get; }

    public DevicesViewModel(DeviceService deviceService)
    {
        _deviceService = deviceService;
        RefreshCommand = new RelayCommand(async _ => await LoadAsync());
        CloseDetailsCommand = new RelayCommand(_ => SelectedDevice = null);
    }

    public async Task EnsureLoadedAsync()
    {
        if (_allDevices.Count == 0)
            await LoadAsync();
    }

    public async Task LoadAsync()
    {
        var list = await _deviceService.GetInstalledDevicesAsync();
        SetDevices(list);
    }

    public void SetDevices(List<DeviceInfo> devices)
    {
        _allDevices = devices;
        ApplyFilter();
    }

    public IReadOnlyList<DeviceInfo> GetAllDevices() => _allDevices;

    private void ApplyFilter()
    {
        IEnumerable<DeviceInfo> query = _allDevices;

        if (!string.IsNullOrWhiteSpace(SelectedCategory) && SelectedCategory != "Все категории")
            query = query.Where(d => d.Category == SelectedCategory);

        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            string q = SearchQuery.Trim();
            query = query.Where(d =>
                d.Name.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.Manufacturer.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                d.HardwareId.Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        FilteredDevices.Clear();
        foreach (var d in query)
            FilteredDevices.Add(d);
    }
}
