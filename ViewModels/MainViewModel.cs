using DriverMaster.Services;

namespace DriverMaster.ViewModels;

public sealed class MainViewModel : ObservableObject
{
    private object _currentPage;
    private string _pageTitle = "Сканирование";
    private readonly AppState _state;
    public ScanViewModel ScanPage { get; }
    public DriversViewModel DriversPage { get; }
    public DevicesViewModel DevicesPage { get; }
    public JournalViewModel JournalPage { get; }
    public ToolsViewModel ToolsPage { get; }
    public SettingsViewModel SettingsPage { get; }
    public object CurrentPage { get => _currentPage; private set => SetProperty(ref _currentPage, value); }
    public string PageTitle { get => _pageTitle; private set => SetProperty(ref _pageTitle, value); }
    public string SelectedSection { get; private set; } = "Scan";
    public RelayCommand NavigateCommand { get; }

    public MainViewModel()
    {
        _state = new AppState();
        ScanPage = new ScanViewModel(_state);
        DriversPage = new DriversViewModel(_state, ScanPage.ScanAsync);
        DevicesPage = new DevicesViewModel(_state);
        JournalPage = new JournalViewModel(_state);
        ToolsPage = new ToolsViewModel(_state);
        SettingsPage = new SettingsViewModel(_state, enabled => ScanPage.AnimationsEnabled = enabled);
        _currentPage = ScanPage;
        NavigateCommand = new RelayCommand(parameter => Navigate(Convert.ToString(parameter) ?? "Scan"));
    }

    public async Task InitializeAsync()
    {
        if (_state.Settings.CheckUpdatesAtStartup) await ScanPage.ScanAsync();
    }

    private void Navigate(string section)
    {
        SelectedSection = section;
        switch (section)
        {
            case "Drivers": CurrentPage = DriversPage; PageTitle = "Обновления драйверов"; break;
            case "Devices": CurrentPage = DevicesPage; PageTitle = "Устройства компьютера"; break;
            case "Journal": CurrentPage = JournalPage; PageTitle = "Журнал операций"; break;
            case "Tools": CurrentPage = ToolsPage; PageTitle = "Системные инструменты"; break;
            case "Settings": CurrentPage = SettingsPage; PageTitle = "Настройки"; break;
            default: CurrentPage = ScanPage; PageTitle = "Сканирование"; break;
        }
        OnPropertyChanged(nameof(SelectedSection));
    }
}
