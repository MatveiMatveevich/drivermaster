using System.Text.Json;
using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class JournalService
{
    private readonly string _folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DriverMaster");
    private string FilePath => Path.Combine(_folder, "journal.json");

    public List<JournalEntry> Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return [];
            return JsonSerializer.Deserialize<List<JournalEntry>>(File.ReadAllText(FilePath)) ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void Save(IEnumerable<JournalEntry> entries)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
    }
}
