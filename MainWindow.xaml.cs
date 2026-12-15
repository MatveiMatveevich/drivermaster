using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using DriverMaster.Models;
using DriverMaster.Services;

namespace DriverMaster;
public partial class MainWindow : Window
{
 private readonly DeviceService _deviceService=new();
 private readonly WindowsUpdateService _updateService=new();
 private readonly JournalService _journalService=new();
 private List<DeviceInfo> _devices=new();
 public ObservableCollection<DriverUpdate> Updates {get;}=new();
 public MainWindow(){InitializeComponent(); DataContext=this; RefreshJournal(); }
 private void ShowPage(string page,string title)
 {
  PageTitle.Text=title; ScanPage.Visibility=DriversPage.Visibility=DevicesPage.Visibility=JournalPage.Visibility=InfoPage.Visibility=Visibility.Collapsed;
  switch(page){case "scan":ScanPage.Visibility=Visibility.Visible;break;case "drivers":DriversPage.Visibility=Visibility.Visible;break;
   case "devices":DevicesPage.Visibility=Visibility.Visible;break;case "journal":JournalPage.Visibility=Visibility.Visible;break;
   default:InfoPage.Visibility=Visibility.Visible;InfoHeading.Text=title;break;}
 }
 private void ScanNav_Click(object s,RoutedEventArgs e)=>ShowPage("scan","Сканирование");
 private void DriversNav_Click(object s,RoutedEventArgs e)=>ShowPage("drivers","Обновления драйверов");
 private async void DevicesNav_Click(object s,RoutedEventArgs e){ShowPage("devices","Устройства");await RefreshDevices();}
 private void JournalNav_Click(object s,RoutedEventArgs e){ShowPage("journal","Журнал");RefreshJournal();}
 private void ToolsNav_Click(object s,RoutedEventArgs e){ShowPage("info","Инструменты");InfoBody.Text="Доступно: просмотр системной информации и экспорт списка устройств. Создание точек восстановления и резервное копирование пока не реализованы в этой версии.";}
 private void SettingsNav_Click(object s,RoutedEventArgs e){ShowPage("info","Настройки");InfoBody.Text="Настройки этой сборки: фиолетовая тёмная тема включена. Автозапуск, локализация и пользовательские пути пока не реализованы.";}
 private async void StartScan_Click(object s,RoutedEventArgs e)
 {
  StartScanButton.IsEnabled=false; ScanProgress.Value=10; ScanStatus.Text="Проверка устройств…";
  try
  {
   _devices=await _deviceService.GetDevicesAsync(); ScanProgress.Value=55; ScanStatus.Text="Поиск обновлений Windows…";
   var found=await _updateService.SearchDriversAsync(); Updates.Clear(); foreach(var u in found)Updates.Add(u);
   ScanProgress.Value=100; ScanStatus.Text="Проверка завершена";
   DeviceCount.Text=_devices.Count.ToString(); DriverCount.Text=_devices.Count.ToString(); UpdateCount.Text=found.Count.ToString();
   HealthStatus.Text=found.Count==0?"Актуально":"Есть обновления";
   ScanSummary.Text=$"Найдено устройств: {_devices.Count}. Доступно обновлений драйверов: {found.Count}. Источник: Windows Update.";
   DriversInfo.Text=$"Найдено обновлений: {found.Count}. Данные получены от Windows Update Agent.";
  }
  catch(Exception ex){ScanStatus.Text="Ошибка сканирования";ScanSummary.Text=ex.Message;HealthStatus.Text="Ошибка";}
  finally{StartScanButton.IsEnabled=true;}
 }
 private async Task RefreshDevices()
 {
  try{_devices=await _deviceService.GetDevicesAsync();ApplyDeviceFilter();}
  catch(Exception ex){MessageBox.Show("Не удалось получить список устройств:\n"+ex.Message,"DriverMaster",MessageBoxButton.OK,MessageBoxImage.Error);}
 }
 private void ApplyDeviceFilter(){var q=DeviceSearch.Text?.Trim()??"";DevicesGrid.ItemsSource=string.IsNullOrEmpty(q)?_devices:_devices.Where(d=>d.Name.Contains(q,StringComparison.OrdinalIgnoreCase)||d.Manufacturer.Contains(q,StringComparison.OrdinalIgnoreCase)||d.Category.Contains(q,StringComparison.OrdinalIgnoreCase)).ToList();}
 private async void RefreshDevices_Click(object s,RoutedEventArgs e)=>await RefreshDevices();
 private void DeviceSearch_TextChanged(object s,TextChangedEventArgs e){if(DevicesGrid!=null)ApplyDeviceFilter();}
 private async void RefreshDrivers_Click(object s,RoutedEventArgs e)
 {try{DriversInfo.Text="Поиск…";var found=await _updateService.SearchDriversAsync();Updates.Clear();foreach(var u in found)Updates.Add(u);DriversInfo.Text=$"Найдено обновлений: {found.Count}";}catch(Exception ex){MessageBox.Show(ex.Message);}}
 private void SelectAll_Click(object s,RoutedEventArgs e){foreach(var u in Updates)u.Selected=true;DriversGrid.Items.Refresh();}
 private void DriversGrid_SelectionChanged(object s,SelectionChangedEventArgs e){}
 private async void InstallSelected_Click(object s,RoutedEventArgs e)
 {
  var selected=Updates.Where(x=>x.Selected).ToList();if(selected.Count==0){MessageBox.Show("Выберите хотя бы одно обновление.");return;}
  if(MessageBox.Show($"Установить выбранные обновления ({selected.Count}) через Windows Update?","Подтверждение",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes)return;
  try
  {
   foreach(var u in selected)u.Status="Установка";DriversGrid.Items.Refresh();
   var progress=new Progress<string>(m=>DriversInfo.Text=m);
   var result=await _updateService.InstallAsync(selected,progress);
   foreach(var u in selected)u.Status="Обработано";
   var journal=_journalService.Load();
   foreach(var u in selected)journal.Add(new LogEntry{Driver=u.Device,OldVersion=u.CurrentVersion,NewVersion=u.NewVersion,Result="Установка обработана"});
   _journalService.Save(journal);RefreshJournal();
   MessageBox.Show($"Успешно: {result.Installed}\nОшибок: {result.Failed}\nПерезагрузка: {(result.RebootRequired?"требуется":"не требуется/не сообщено")}","Результат установки");
   if(result.RebootRequired)MessageBox.Show("Windows Update сообщил о необходимости перезагрузки. Сохраните работу и перезагрузите компьютер позже.");
  }catch(Exception ex){MessageBox.Show(ex.Message,"Ошибка установки",MessageBoxButton.OK,MessageBoxImage.Error);}
 }
 private void RefreshJournal_Click(object s,RoutedEventArgs e)=>RefreshJournal();
 private void RefreshJournal(){JournalGrid.ItemsSource=_journalService.Load().OrderByDescending(x=>x.Date).ToList();}
 private async void ExportDevices_Click(object s,RoutedEventArgs e)
 {
  try{if(_devices.Count==0)_devices=await _deviceService.GetDevicesAsync();var path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),"DriverMaster-devices.csv");
   var sb=new StringBuilder("Категория;Устройство;Производитель;Версия драйвера;Дата;Код устройства;Hardware ID\n");
   foreach(var d in _devices)sb.AppendLine(string.Join(";",new[]{d.Category,d.Name,d.Manufacturer,d.DriverVersion,d.DriverDate,d.DeviceId,d.HardwareId}.Select(EscapeCsv)));
   File.WriteAllText(path,sb.ToString(),new UTF8Encoding(true));MessageBox.Show("Файл сохранён:\n"+path);}
  catch(Exception ex){MessageBox.Show(ex.Message);}
 }
 private static string EscapeCsv(string x)=>"\""+(x??"").Replace("\"","\"\"")+"\"";
 private void SystemInfo_Click(object s,RoutedEventArgs e)
 {var os=System.Runtime.InteropServices.RuntimeInformation.OSDescription;var arch=System.Runtime.InteropServices.RuntimeInformation.OSArchitecture;MessageBox.Show($"{os}\nАрхитектура: {arch}\n.NET: {Environment.Version}\nКомпьютер: {Environment.MachineName}","Сведения о системе");}
}
