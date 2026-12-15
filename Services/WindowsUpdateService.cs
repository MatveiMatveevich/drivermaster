using DriverMaster.Models;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
namespace DriverMaster.Services;

/// <summary>Driver update discovery/install via the built-in Windows Update Agent COM API.</summary>
public sealed class WindowsUpdateService
{
 public Task<List<DriverUpdate>> SearchDriversAsync() => Task.Run(() =>
 {
  var result = new List<DriverUpdate>();
  dynamic? session = null; dynamic? searcher = null; dynamic? found = null;
  try
  {
   var type = Type.GetTypeFromProgID("Microsoft.Update.Session")
    ?? throw new InvalidOperationException("Windows Update Agent недоступен.");
   session = Activator.CreateInstance(type);
   searcher = session!.CreateUpdateSearcher();
   found = searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0");
   for (int i=0; i < (int)found.Updates.Count; i++)
   {
    dynamic u = found.Updates.Item(i);
    string title = Convert.ToString(u.Title) ?? "Неизвестно";
    string date = "Неизвестно";
    try { date = ((DateTime)u.LastDeploymentChangeTime).ToString("dd.MM.yyyy"); } catch { }
    string size = "Неизвестно";
    try { size = FormatBytes((long)u.MaxDownloadSize); } catch { }
    string id = "";
    try { id = Convert.ToString(u.Identity.UpdateID) ?? ""; } catch { }
    result.Add(new DriverUpdate { Device=title, Manufacturer="Windows Update",
      ReleaseDate=date, Size=size, NewVersion="Неизвестно",
      Description=title, UpdateId=id, Status="Доступно" });
   }
  }
  finally { Release(found); Release(searcher); Release(session); }
  return result;
 });
 public Task<(int Installed,int Failed,bool RebootRequired)> InstallAsync(
  IReadOnlyList<DriverUpdate> updates, IProgress<string>? progress=null) => Task.Run(() =>
 {
  int ok=0, failed=0; bool reboot=false;
  foreach (var item in updates)
  {
   progress?.Report($"Установка: {item.Device}");
   dynamic? session=null; dynamic? searcher=null; dynamic? found=null;
   dynamic? collection=null; dynamic? downloader=null; dynamic? installer=null;
   try
   {
    var type=Type.GetTypeFromProgID("Microsoft.Update.Session")
     ?? throw new InvalidOperationException("Windows Update Agent недоступен.");
    session=Activator.CreateInstance(type);
    searcher=session!.CreateUpdateSearcher();
    found=searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0");
    collection=Activator.CreateInstance(Type.GetTypeFromProgID("Microsoft.Update.UpdateColl")!);
    bool matched=false;
    for(int i=0;i<(int)found.Updates.Count;i++)
    {
     dynamic u=found.Updates.Item(i);
     string id=Convert.ToString(u.Identity.UpdateID) ?? "";
     if(id==item.UpdateId && !string.IsNullOrEmpty(id)){ collection!.Add(u); matched=true; break; }
    }
    if(!matched) throw new InvalidOperationException("Обновление больше не найдено. Выполните поиск повторно.");
    downloader=session.CreateUpdateDownloader(); downloader.Updates=collection; downloader.Download();
    installer=session.CreateUpdateInstaller(); installer.Updates=collection;
    dynamic installResult=installer.Install();
    int code=(int)installResult.ResultCode;
    if(code==2 || code==3){ok++; try{if((int)installResult.RebootRequired==1)reboot=true;}catch{}}
    else {failed++;}
    Release(installResult);
   }
   catch { failed++; }
   finally { Release(installer); Release(downloader); Release(collection); Release(found); Release(searcher); Release(session); }
  }
  return (ok,failed,reboot);
 });
 private static void Release(object? o){try{if(o!=null && Marshal.IsComObject(o)) Marshal.FinalReleaseComObject(o);}catch{}}
 public static string FormatBytes(long bytes) => bytes < 1024L*1024*1024
  ? $"{bytes/1024d/1024d:0.#} МБ" : $"{bytes/1024d/1024d/1024d:0.##} ГБ";
}
