using System.IO;
using System.Text.Json;
using DriverMaster.Models;
namespace DriverMaster.Services;
public sealed class JournalService
{
 private readonly string _path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"DriverMaster","journal.json");
 public List<LogEntry> Load(){try{return JsonSerializer.Deserialize<List<LogEntry>>(File.ReadAllText(_path))??new();}catch{return new();}}
 public void Save(List<LogEntry> items){Directory.CreateDirectory(Path.GetDirectoryName(_path)!);File.WriteAllText(_path,JsonSerializer.Serialize(items,new JsonSerializerOptions{WriteIndented=true}));}
}
