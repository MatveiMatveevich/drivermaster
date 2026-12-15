using System.Collections.ObjectModel;
using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class AppState
{
    private readonly DeviceService _deviceService = new();
    private readonly WindowsUpdateService _updateService = new();
    private readonly JournalService _journalService = new();
    public SettingsService SettingsService { get; } = new();
    public SystemToolsService ToolsService { get; } = new();
    public AppSettings Settings { get; }
    public ObservableCollection<DeviceInfo> Devices { get; } = [];
    public ObservableCollection<DriverUpdate> Updates { get; } = [];
    public ObservableCollection<JournalEntry> Journal { get; } = [];
    public string LastScanWarning { get; private set; } = "";
    public DateTime? LastScanAt { get; private set; }

    public AppState()
    {
        Settings = SettingsService.Load();
        foreach (var item in _journalService.Load().OrderByDescending(x => x.Date)) Journal.Add(item);
    }

    public async Task ScanAsync(Action<string>? report = null, IProgress<int>? deviceProgress = null)
    {
        report?.Invoke("Получение списка устройств Windows...");
        var devices = await _deviceService.GetDevicesAsync(deviceProgress);
        Devices.Clear();
        foreach (var item in devices) Devices.Add(item);

        Updates.Clear();
        LastScanWarning = "";
        report?.Invoke("Поиск обновлений драйверов в Windows Update...");
        try
        {
            var updates = await _updateService.SearchDriverUpdatesAsync(devices);
            foreach (var item in updates) Updates.Add(item);
        }
        catch (Exception ex)
        {
            LastScanWarning = ex.Message;
        }
        LastScanAt = DateTime.Now;
        report?.Invoke(LastScanWarning.Length > 0 ? "Сканирование завершено с предупреждением." : "Сканирование завершено.");
    }

    public async Task<List<InstallationOutcome>> InstallSelectedAsync(IReadOnlyCollection<DriverUpdate> selected)
    {
        var outcomes = await _updateService.InstallSelectedAsync(selected.Select(x => x.UpdateId).Where(x => !string.IsNullOrWhiteSpace(x)).ToList());
        foreach (var result in outcomes)
        {
            var update = selected.FirstOrDefault(x => x.UpdateId.Equals(result.UpdateId, StringComparison.OrdinalIgnoreCase));
            if (update is not null) update.Status = result.Status;
            AddJournal(new JournalEntry
            {
                Date = DateTime.Now,
                DriverName = result.Title,
                OldVersion = update?.OldVersion ?? "Неизвестно",
                NewVersion = update?.NewVersion ?? "Неизвестно",
                Result = result.Success ? "Успешно" : "Ошибка",
                Details = result.Success ? result.Status : result.Error,
                RebootRequired = result.RebootRequired
            });
        }
        return outcomes;
    }

    public void AddJournal(JournalEntry entry)
    {
        Journal.Insert(0, entry);
        while (Journal.Count > 1000) Journal.RemoveAt(Journal.Count - 1);
        _journalService.Save(Journal);
    }

    public string AllUpdatesSizeText => GetSizeSummary(Updates);

    public string SelectedSizeText(IEnumerable<DriverUpdate> updates) => GetSizeSummary(updates.Where(x => x.IsSelected));

    private static string GetSizeSummary(IEnumerable<DriverUpdate> source)
    {
        var items = source.ToList();
        var known = items.Where(x => x.DownloadSizeBytes.HasValue).Sum(x => x.DownloadSizeBytes!.Value);
        var unknown = items.Count(x => !x.DownloadSizeBytes.HasValue);
        var text = SizeFormatter.Format(known);
        return unknown > 0 ? $"{text} + неизвестный размер у {unknown}" : text;
    }
}
