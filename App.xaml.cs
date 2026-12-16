using System.IO;
using System.Windows;
using System.Windows.Threading;

namespace DriverMaster;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += OnDomainUnhandledException;
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
        base.OnStartup(e);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        LogCrash("UI Thread", e.Exception);
        MessageBox.Show(
            $"Произошла ошибка при запуске или работе приложения:\n\n{e.Exception.Message}\n\nПодробный лог сохранён в:\n{GetLogPath()}",
            "DriverMaster — Ошибка",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }

    private void OnDomainUnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
            LogCrash("AppDomain", ex);
    }

    private void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        LogCrash("Task", e.Exception);
        e.SetObserved();
    }

    private static string GetLogPath()
    {
        string dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DriverMaster");
        Directory.CreateDirectory(dir);
        return Path.Combine(dir, "crash.log");
    }

    private static void LogCrash(string source, Exception ex)
    {
        try
        {
            string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{source}] {ex}\n----------------------------------------\n";
            File.AppendAllText(GetLogPath(), entry);
        }
        catch { }
    }
}
