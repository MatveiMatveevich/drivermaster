using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;

namespace DriverMaster.Services;

public static class BackupService
{
    public static Task<(bool ok, string message)> BackupDriversAsync(string destinationFolder) => Task.Run(() =>
    {
        try
        {
            Directory.CreateDirectory(destinationFolder);
            var psi = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/export-driver * "{destinationFolder}"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            proc.WaitForExit();
            return proc.ExitCode == 0
                ? (true, $"Резервная копия всех сторонних драйверов сохранена в:
{destinationFolder}")
                : (false, "Ошибка экспорта драйверов через pnputil. Убедитесь, что программа запущена от имени администратора.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    });

    public static Task<(bool ok, string message)> RestoreDriversAsync(string sourceFolder) => Task.Run(() =>
    {
        try
        {
            if (!Directory.Exists(sourceFolder))
                return (false, $"Папка с резервной копией не найдена:
{sourceFolder}");

            var psi = new ProcessStartInfo
            {
                FileName = "pnputil.exe",
                Arguments = $"/add-driver "{sourceFolder}\*.inf" /subdirs /install",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            proc.WaitForExit();
            return (true, "Восстановление драйверов из резервной копии завершено.");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    });
}
