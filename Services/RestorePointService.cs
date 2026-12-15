using System;
using System.Diagnostics;
using System.Threading.Tasks;

namespace DriverMaster.Services;

public static class RestorePointService
{
    public static Task<(bool ok, string message)> CreateRestorePointAsync() => Task.Run(() =>
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoProfile -ExecutionPolicy Bypass -Command "Checkpoint-Computer -Description 'DriverMaster Restore Point' -RestorePointType 'DEVICE_DRIVER_INSTALL'"",
                UseShellExecute = false,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi)!;
            string err = proc.StandardError.ReadToEnd();
            proc.WaitForExit();
            return proc.ExitCode == 0
                ? (true, "Точка восстановления Windows успешно создана.")
                : (false, $"Не удалось создать точку восстановления (возможно, защита системы отключена в Windows):
{err}");
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    });
}
