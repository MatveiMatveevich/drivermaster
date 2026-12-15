using System.Diagnostics;
using System.IO;
using System.Management;
using System.Text;
using DriverMaster.Models;
using Microsoft.Win32;

namespace DriverMaster.Services;

public class SystemToolsService
{
    public async Task<(bool success, string message)> CreateRestorePointAsync(string description)
    {
        return await Task.Run(() =>
        {
            try
            {
                var scope = new ManagementScope(@"\\localhost\root\default");
                var path = new ManagementPath("SystemRestore");
                using var process = new ManagementClass(scope, path, new ObjectGetOptions());
                using var inParams = process.GetMethodParameters("CreateRestorePoint");
                inParams["Description"] = description;
                inParams["RestorePointType"] = 12;
                inParams["EventType"] = 100;

                using var outParams = process.InvokeMethod("CreateRestorePoint", inParams, null);
                uint ret = Convert.ToUInt32(outParams["ReturnValue"]);
                return ret == 0
                    ? (true, "Точка восстановления Windows успешно создана.")
                    : (false, $"Не удалось создать точку восстановления (код WMI: {ret}). Проверьте, включена ли защита системы в свойствах диска C:.");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка: {ex.Message}");
            }
        });
    }

    public async Task<(bool success, string message)> BackupDriversAsync(string targetFolder)
    {
        return await Task.Run(() =>
        {
            try
            {
                string subFolder = Path.Combine(targetFolder, $"Backup_{DateTime.Now:yyyyMMdd_HHmmss}");
                Directory.CreateDirectory(subFolder);

                var psi = new ProcessStartInfo("pnputil.exe", $"/export-driver * \"{subFolder}\"")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using var proc = Process.Start(psi)!;
                proc.WaitForExit();

                return proc.ExitCode == 0
                    ? (true, $"Резервная копия драйверов успешно сохранена в:\n{subFolder}")
                    : (false, $"pnputil завершился с кодом {proc.ExitCode}.");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка резервного копирования: {ex.Message}");
            }
        });
    }

    public async Task<(bool success, string message)> RestoreDriversAsync(string backupFolder)
    {
        return await Task.Run(() =>
        {
            try
            {
                if (!Directory.Exists(backupFolder))
                    return (false, "Указанная папка резервной копии не существует.");

                var psi = new ProcessStartInfo("pnputil.exe", $"/add-driver \"{backupFolder}\\*.inf\" /subdirs /install")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var proc = Process.Start(psi)!;
                proc.WaitForExit();

                return (true, "Восстановление драйверов из резервной копии завершено.");
            }
            catch (Exception ex)
            {
                return (false, $"Ошибка восстановления: {ex.Message}");
            }
        });
    }

    public string GetSystemSummary()
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Версия ядра ОС: {Environment.OSVersion.VersionString}");
        sb.AppendLine($"Архитектура: {(Environment.Is64BitOperatingSystem ? "x64 (64-разрядная)" : "x86")}");
        sb.AppendLine($"Имя компьютера: {Environment.MachineName}");
        sb.AppendLine($"Логических процессоров: {Environment.ProcessorCount}");

        try
        {
            using var osSearcher = new ManagementObjectSearcher("SELECT Caption, BuildNumber, TotalVisibleMemorySize FROM Win32_OperatingSystem");
            foreach (ManagementObject os in osSearcher.Get())
            {
                sb.AppendLine($"Редакция Windows: {os["Caption"]}");
                sb.AppendLine($"Номер сборки: {os["BuildNumber"]}");
                if (ulong.TryParse(os["TotalVisibleMemorySize"]?.ToString(), out ulong kb))
                    sb.AppendLine($"Оперативная память: {kb / (1024 * 1024)} ГБ");
            }
        }
        catch { }

        return sb.ToString();
    }

    public void ExportDevicesToCsv(IEnumerable<DeviceInfo> devices, string filePath)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Категория;Устройство;Производитель;Версия драйвера;Дата;Состояние;Код устройства;HardwareID");
        foreach (var d in devices)
        {
            sb.AppendLine($"\"{d.Category}\";\"{d.Name}\";\"{d.Manufacturer}\";\"{d.DriverVersion}\";\"{d.DriverDate}\";\"{d.Status}\";\"{d.DeviceId}\";\"{d.HardwareId}\"");
        }
        File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
    }

    public void SetAutoStart(bool enable)
    {
        const string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using var key = Registry.CurrentUser.OpenSubKey(runKey, true);
        if (key == null) return;

        if (enable)
        {
            string exePath = Process.GetCurrentProcess().MainModule?.FileName ?? "";
            if (!string.IsNullOrEmpty(exePath))
                key.SetValue("DriverMaster", $"\"{exePath}\"");
        }
        else
        {
            key.DeleteValue("DriverMaster", false);
        }
    }
}
