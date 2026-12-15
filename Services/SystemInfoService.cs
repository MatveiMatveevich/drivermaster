using System;
using System.Diagnostics;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace DriverMaster.Services;

public static class SystemInfoService
{
    public static Task<string> GetSystemSummaryAsync() => Task.Run(() =>
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Операционная система: {RuntimeInformation.OSDescription}");
        sb.AppendLine($"Архитектура ОС: {RuntimeInformation.OSArchitecture}");
        sb.AppendLine($"Имя компьютера: {Environment.MachineName}");
        sb.AppendLine($"Логических процессоров: {Environment.ProcessorCount}");

        try
        {
            using var cpuSearcher = new ManagementObjectSearcher("SELECT Name FROM Win32_Processor");
            foreach (ManagementBaseObject obj in cpuSearcher.Get())
            {
                sb.AppendLine($"Процессор: {obj["Name"]}");
                break;
            }
        }
        catch { }

        try
        {
            using var csSearcher = new ManagementObjectSearcher("SELECT TotalPhysicalMemory, Manufacturer, Model FROM Win32_ComputerSystem");
            foreach (ManagementBaseObject obj in csSearcher.Get())
            {
                if (obj["TotalPhysicalMemory"] != null && ulong.TryParse(obj["TotalPhysicalMemory"].ToString(), out ulong mem))
                {
                    double gb = mem / (1024.0 * 1024.0 * 1024.0);
                    sb.AppendLine($"Оперативная память (ОЗУ): {gb:F1} ГБ");
                }
                sb.AppendLine($"Производитель системы: {obj["Manufacturer"]} {obj["Model"]}");
                break;
            }
        }
        catch { }

        return sb.ToString();
    });

    public static void SetAutoStart(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
            if (key == null) return;
            if (enable)
            {
                string? exePath = Process.GetCurrentProcess().MainModule?.FileName;
                if (!string.IsNullOrEmpty(exePath))
                    key.SetValue("DriverMaster", $""{exePath}"");
            }
            else
            {
                key.DeleteValue("DriverMaster", throwOnMissingValue: false);
            }
        }
        catch { }
    }
}
