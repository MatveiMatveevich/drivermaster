using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class SystemToolsService
{
    public async Task CreateRestorePointAsync()
    {
        const string command = "Checkpoint-Computer -Description 'DriverMaster' -RestorePointType 'MODIFY_SETTINGS'";
        await RunElevatedAsync("powershell.exe", $"-NoProfile -NonInteractive -Command \"{command}\"");
    }

    public async Task BackupDriversAsync(string folder)
    {
        Directory.CreateDirectory(folder);
        await RunElevatedAsync("pnputil.exe", $"/export-driver * \"{folder}\"");
    }

    public async Task RestoreDriversAsync(string folder)
    {
        if (!Directory.Exists(folder)) throw new DirectoryNotFoundException("Папка резервной копии не найдена.");
        if (!Directory.EnumerateFiles(folder, "*.inf", SearchOption.AllDirectories).Any()) throw new InvalidOperationException("В выбранной папке не найдены INF-файлы драйверов.");
        var infPattern = Path.Combine(folder, "*.inf");
        await RunElevatedAsync("pnputil.exe", $"/add-driver \"{infPattern}\" /subdirs /install");
    }

    public static string GetSystemInfo()
    {
        var osName = "Windows";
        var displayVersion = "";
        var build = "";
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            osName = Convert.ToString(key?.GetValue("ProductName")) ?? osName;
            displayVersion = Convert.ToString(key?.GetValue("DisplayVersion")) ?? "";
            build = Convert.ToString(key?.GetValue("CurrentBuildNumber")) ?? "";
        }
        catch { }
        return $"Операционная система: {osName}\nВерсия: {displayVersion}\nСборка: {build}\nАрхитектура: {RuntimeInformation.OSArchitecture}\nПроцессорная архитектура приложения: {RuntimeInformation.ProcessArchitecture}\nКомпьютер: {Environment.MachineName}\nПользователь: {Environment.UserName}\nВерсия .NET: {Environment.Version}";
    }

    public static void SetAutoStart(bool enabled)
    {
        const string keyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        using var key = Registry.CurrentUser.OpenSubKey(keyPath, writable: true) ?? Registry.CurrentUser.CreateSubKey(keyPath, writable: true);
        if (key is null) throw new InvalidOperationException("Не удалось открыть ключ автозапуска текущего пользователя.");
        if (enabled)
        {
            var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Не удалось определить путь к DriverMaster.exe.");
            key.SetValue("DriverMaster", $"\"{exe}\"");
        }
        else key.DeleteValue("DriverMaster", throwOnMissingValue: false);
    }

    public static string ExportDevicesCsv(IEnumerable<DeviceInfo> devices)
    {
        static string Escape(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        var lines = new List<string> { "Устройство;Производитель;Категория;Версия драйвера;Дата драйвера;Состояние;ID устройства;Hardware ID;INF" };
        lines.AddRange(devices.Select(d => string.Join(";", new[]
        {
            Escape(d.Name), Escape(d.Manufacturer), Escape(d.Category), Escape(d.DriverVersion), Escape(d.DriverDateText),
            Escape(d.Status), Escape(d.DeviceId), Escape(d.HardwareIdText.Replace(Environment.NewLine, " | ")), Escape(d.DriverInf)
        })));
        return string.Join(Environment.NewLine, lines);
    }

    private static async Task RunElevatedAsync(string executable, string arguments)
    {
        var start = new ProcessStartInfo
        {
            FileName = executable,
            Arguments = arguments,
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Normal
        };
        using var process = Process.Start(start) ?? throw new InvalidOperationException("Не удалось запустить системную команду.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0) throw new InvalidOperationException($"Системная команда завершилась с кодом {process.ExitCode}. Проверьте права администратора и сообщения в открывшемся окне.");
    }
}
