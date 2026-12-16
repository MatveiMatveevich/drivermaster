using System.Windows.Input;
using DriverMaster.Helpers;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public class MainViewModel : ObservableObject
{
    private object? _currentView;
    private string _activeSection = "Scan";

    public DeviceService DeviceService { get; } = new();
    public WindowsUpdateService UpdateService { get; } = new();
    public GameRuntimeService GameRuntimeService { get; } = new();
    public SystemToolsService ToolsService { get; } = new();
    public LoggingService LoggingService { get; } = new();
    public SettingsService SettingsService { get; } = new();
    public DialogService Dialog { get; } = new();
    public AppSettings Settings { get; }

    public ScanViewModel ScanVM { get; }
    public DriversViewModel DriversVM { get; }
    public DevicesViewModel DevicesVM { get; }
    public JournalViewModel JournalVM { get; }
    public ToolsViewModel ToolsVM { get; }
    public SettingsViewModel SettingsVM { get; }

    public object? CurrentView
    {
        get => _currentView;
        set => SetProperty(ref _currentView, value);
    }

    public string ActiveSection
    {
        get => _activeSection;
        set => SetProperty(ref _activeSection, value);
    }

    public ICommand NavigateCommand { get; }
    public ICommand NavigateCategoryCommand { get; }

    public MainViewModel()
    {
        Settings = SettingsService.Load();

        DriversVM = new DriversViewModel(this);
        DevicesVM = new DevicesViewModel(DeviceService);
        JournalVM = new JournalViewModel(LoggingService);
        ToolsVM = new ToolsViewModel(this);
        SettingsVM = new SettingsViewModel(this);
        ScanVM = new ScanViewModel(this);

        NavigateCommand = new RelayCommand(param => Navigate(param?.ToString() ?? "Scan"));
        NavigateCategoryCommand = new RelayCommand(param =>
        {
            Navigate("Devices");
            if (param is string cat)
                DevicesVM.SelectedCategory = cat;
        });

        CurrentView = ScanVM;
        _ = DevicesVM.EnsureLoadedAsync();

        if (Settings.ScanOnStartup)
            _ = ScanVM.StartScanAsync();
    }

    public void Navigate(string section)
    {
        ActiveSection = section;
        CurrentView = section switch
        {
            "Scan" => ScanVM,
            "Drivers" => DriversVM,
            "Devices" => DevicesVM,
            "Journal" => JournalVM,
            "Tools" => ToolsVM,
            "Settings" => SettingsVM,
            _ => ScanVM
        };
    }
}
