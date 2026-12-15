using System.IO;
using System.Text.Json;
using DriverMaster.Models;

namespace DriverMaster.Services;

public class LoggingService
{
    private readonly string _logPath;

    public LoggingService()
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DriverMaster");
        Directory.CreateDirectory(dir);
        _logPath = Path.Combine(dir, "journal.json");
    }

    public List<JournalEntry> LoadEntries()
    {
        if (!File.Exists(_logPath)) return new List<JournalEntry>();
        try
        {
            string json = File.ReadAllText(_logPath);
            return JsonSerializer.Deserialize<List<JournalEntry>>(json) ?? new List<JournalEntry>();
        }
        catch { return new List<JournalEntry>(); }
    }

    public void AddEntry(JournalEntry entry)
    {
        var list = LoadEntries();
        list.Insert(0, entry);
        File.WriteAllText(_logPath, JsonSerializer.Serialize(list, new JsonSerializerOptions { WriteIndented = true }));
    }
}
