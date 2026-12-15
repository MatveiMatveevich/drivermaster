using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using DriverMaster.Models;

namespace DriverMaster.Services;

public static class LoggingService
{
    private static readonly string BaseDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DriverMaster");
    private static readonly string JournalPath = Path.Combine(BaseDir, "journal.json");
    private static readonly string SettingsPath = Path.Combine(BaseDir, "settings.json");

    public static List<JournalEntry> LoadJournal()
    {
        try
        {
            if (!File.Exists(JournalPath)) return new();
            return JsonSerializer.Deserialize<List<JournalEntry>>(File.ReadAllText(JournalPath)) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public static void SaveJournal(IEnumerable<JournalEntry> entries)
    {
        Directory.CreateDirectory(BaseDir);
        File.WriteAllText(JournalPath, JsonSerializer.Serialize(entries, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static AppSettings LoadSettings()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsPath)) ?? new();
        }
        catch
        {
            return new();
        }
    }

    public static void SaveSettings(AppSettings settings)
    {
        Directory.CreateDirectory(BaseDir);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
    }
}
