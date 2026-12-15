using System.Diagnostics;
using System.Text;

namespace DriverMaster.Services;

public sealed class PowerShellService
{
    public async Task<string> RunAsync(string script, CancellationToken cancellationToken = default)
    {
        // PowerShell receives UTF-16LE Base64 to avoid quoting and encoding issues.
        // Force UTF-8 output so Cyrillic device names survive PowerShell redirection.
        script = "[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)\n" + script;
        var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
        var start = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            Arguments = $"-NoLogo -NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        using var process = new Process { StartInfo = start };
        process.Start();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var stdout = await stdoutTask;
        var stderr = await stderrTask;
        if (process.ExitCode != 0)
            throw new InvalidOperationException(string.IsNullOrWhiteSpace(stderr)
                ? $"PowerShell завершился с кодом {process.ExitCode}."
                : stderr.Trim());

        return stdout.Trim();
    }
}
