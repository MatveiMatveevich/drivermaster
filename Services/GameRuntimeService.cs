using System.Diagnostics;
using System.IO;
using System.Net.Http;
using Microsoft.Win32;
using DriverMaster.Models;

namespace DriverMaster.Services;

public record GamingRuntimeSpec(
    string Id,
    string Name,
    string EraTag,
    string Architecture,
    string TargetVersion,
    long ApproxBytes,
    string DownloadUrl,
    string InstallerArgs,
    string Description,
    Func<bool> IsInstalledCheck
);

public class GameRuntimeService
{
    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromMinutes(3)
    };

    public static IReadOnlyList<GamingRuntimeSpec> Catalog { get; } = new List<GamingRuntimeSpec>
    {
        new(
            Id: "dx-june2010",
            Name: "DirectX End-User Runtimes (June 2010 / 2012+)",
            EraTag: "Игры 2006–2016+",
            Architecture: "x86 / x64",
            TargetVersion: "9.29.1974 (DX9/DX10/DX11)",
            ApproxBytes: 100_100_000,
            DownloadUrl: "https://download.microsoft.com/download/8/4/A/84A35BF1-DAFE-4AE3-82AF-AD2725B9B41B/directx_Jun2010_redist.exe",
            InstallerArgs: "/Q",
            Description: "Критически важные библиотеки d3dx9_43.dll, d3dx10_43.dll, d3dx11_43.dll и XAudio2 для запуска игр 2010–2016 гг. и старых проектов.",
            IsInstalledCheck: () =>
                File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "d3dx9_43.dll")) &&
                File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "d3dx11_43.dll"))
        ),
        new(
            Id: "vcredist-2012-x64",
            Name: "Microsoft Visual C++ 2012 Redistributable (x64)",
            EraTag: "Игры 2012+",
            Architecture: "x64",
            TargetVersion: "11.0.61030",
            ApproxBytes: 7_180_000,
            DownloadUrl: "https://download.microsoft.com/download/1/6/B/16B06F60-3B20-4FF2-B699-5E9B7962F9AE/VSU_4/vcredist_x64.exe",
            InstallerArgs: "/install /quiet /norestart",
            Description: "Библиотеки msvcr110.dll и msvcp110.dll — обязательны для большинства игр с релиза 2012 года и новее.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\11.0\VC\Runtimes\x64", "msvcr110.dll", is64Bit: true)
        ),
        new(
            Id: "vcredist-2012-x86",
            Name: "Microsoft Visual C++ 2012 Redistributable (x86)",
            EraTag: "Игры 2012+",
            Architecture: "x86",
            TargetVersion: "11.0.61030",
            ApproxBytes: 6_550_000,
            DownloadUrl: "https://download.microsoft.com/download/1/6/B/16B06F60-3B20-4FF2-B699-5E9B7962F9AE/VSU_4/vcredist_x86.exe",
            InstallerArgs: "/install /quiet /norestart",
            Description: "32-битные библиотеки msvcr110.dll и msvcp110.dll для запуска 32-разрядных игр эпохи 2012+.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\11.0\VC\Runtimes\x86", "msvcr110.dll", is64Bit: false)
        ),
        new(
            Id: "vcredist-2013-x64",
            Name: "Microsoft Visual C++ 2013 Redistributable (x64)",
            EraTag: "Игры 2013+",
            Architecture: "x64",
            TargetVersion: "12.0.40664",
            ApproxBytes: 7_190_000,
            DownloadUrl: "https://aka.ms/highdpik熟悉_vcredist_x64_2013",
            InstallerArgs: "/install /quiet /norestart",
            Description: "Библиотеки msvcr120.dll и msvcp120.dll для популярных движков и игр 2013–2018 гг.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\12.0\VC\Runtimes\x64", "msvcr120.dll", is64Bit: true)
        ),
        new(
            Id: "vcredist-2013-x86",
            Name: "Microsoft Visual C++ 2013 Redistributable (x86)",
            EraTag: "Игры 2013+",
            Architecture: "x86",
            TargetVersion: "12.0.40664",
            ApproxBytes: 6_500_000,
            DownloadUrl: "https://aka.ms/highdpik熟悉_vcredist_x86_2013",
            InstallerArgs: "/install /quiet /norestart",
            Description: "32-битные библиотеки msvcr120.dll и msvcp120.dll для 32-битных игр на движках 2013+.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\12.0\VC\Runtimes\x86", "msvcr120.dll", is64Bit: false)
        ),
        new(
            Id: "vcredist-2015-2022-x64",
            Name: "Microsoft Visual C++ 2015–2022 Redistributable (x64)",
            EraTag: "Современные игры",
            Architecture: "x64",
            TargetVersion: "14.40+ (UCRT)",
            ApproxBytes: 25_600_000,
            DownloadUrl: "https://aka.ms/vs/17/release/vc_redist.x64.exe",
            InstallerArgs: "/install /quiet /norestart",
            Description: "Актуальный пакет vcruntime140.dll и Universal CRT для современных игр на Unreal Engine / Unity / DirectX 12.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x64", "vcruntime140.dll", is64Bit: true)
        ),
        new(
            Id: "vcredist-2015-2022-x86",
            Name: "Microsoft Visual C++ 2015–2022 Redistributable (x86)",
            EraTag: "Современные игры",
            Architecture: "x86",
            TargetVersion: "14.40+ (UCRT)",
            ApproxBytes: 13_800_000,
            DownloadUrl: "https://aka.ms/vs/17/release/vc_redist.x86.exe",
            InstallerArgs: "/install /quiet /norestart",
            Description: "32-битный пакет vcruntime140.dll для современных и инди-игр.",
            IsInstalledCheck: () => CheckVcRedistRegistry(@"SOFTWARE\Microsoft\VisualStudio\14.0\VC\Runtimes\x86", "vcruntime140.dll", is64Bit: false)
        ),
        new(
            Id: "openal-runtime",
            Name: "OpenAL 3D Audio Runtime",
            EraTag: "Игры / 3D-звук",
            Architecture: "x86 / x64",
            TargetVersion: "2.1.0",
            ApproxBytes: 850_000,
            DownloadUrl: "https://openal.org/downloads/oalinst.zip",
            InstallerArgs: "/s",
            Description: "Пространственный 3D-звук OpenAL Soft / Creative для многих игр и симуляторов.",
            IsInstalledCheck: () =>
                File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "OpenAL32.dll")) ||
                File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SystemX86), "OpenAL32.dll"))
        )
    };

    public async Task<List<DriverUpdate>> ScanMissingGamingRuntimesAsync(IProgress<string>? statusProgress = null)
    {
        return await Task.Run(() =>
        {
            var missing = new List<DriverUpdate>();
            statusProgress?.Report("Проверка игровых библиотек (DirectX 2010/2012+, VC++ 2012–2022, OpenAL)...");

            foreach (var spec in Catalog)
            {
                bool installed = false;
                try { installed = spec.IsInstalledCheck(); } catch { installed = false; }

                if (!installed)
                {
                    missing.Add(new DriverUpdate
                    {
                        IsSelected = true,
                        Title = $"{spec.Name} [{spec.EraTag}]",
                        DeviceName = $"Игровой рантайм ({spec.Architecture})",
                        Manufacturer = "Microsoft / Gaming Runtime",
                        CurrentVersion = "Не установлен",
                        CurrentDate = "—",
                        NewVersion = spec.TargetVersion,
                        ReleaseDate = "Актуальный пакет",
                        SizeBytes = spec.ApproxBytes,
                        Description = spec.Description,
                        Source = "Игровой сканер рантаймов",
                        HardwareId = $"GAMING\\{spec.Id.ToUpperInvariant()}",
                        RequiresReboot = false,
                        Status = "Не найдено — предлагается установить",
                        RuntimeSpec = spec
                    });
                }
            }

            return missing;
        });
    }

    public async Task<(bool success, bool rebootRequired, string error)> DownloadAndInstallRuntimeAsync(
        DriverUpdate item,
        IProgress<(string stage, int percent, long downloadedBytes, double speedMBps, TimeSpan? eta)> progress,
        CancellationToken ct)
    {
        var spec = item.RuntimeSpec;
        if (spec == null)
            return (false, false, "Спецификация игрового пакета не найдена.");

        // Для vcredist 2013 используем официальные ссылки Microsoft Download Center
        string effectiveUrl = spec.Id switch
        {
            "vcredist-2013-x64" => "https://download.microsoft.com/download/2/E/6/2E61CFA4-993B-4DD4-91DA-3737CD5CD6E3/vcredist_x64.exe",
            "vcredist-2013-x86" => "https://download.microsoft.com/download/2/E/6/2E61CFA4-993B-4DD4-91DA-3737CD5CD6E3/vcredist_x86.exe",
            _ => spec.DownloadUrl
        };

        string tempDir = Path.Combine(Path.GetTempPath(), "DriverMaster", "GamingRuntimes");
        Directory.CreateDirectory(tempDir);
        string installerPath = Path.Combine(tempDir, $"{spec.Id}.exe");

        try
        {
            item.Status = "Загрузка пакета...";
            using var response = await Http.GetAsync(effectiveUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            response.EnsureSuccessStatusCode();

            long totalBytes = response.Content.Headers.ContentLength ?? spec.ApproxBytes;
            long downloaded = 0;
            var sw = Stopwatch.StartNew();

            await using var contentStream = await response.Content.ReadAsStreamAsync(ct);
            await using var fileStream = new FileStream(installerPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, true);

            byte[] buffer = new byte[81920];
            int read;
            while ((read = await contentStream.ReadAsync(buffer, ct)) > 0)
            {
                await fileStream.WriteAsync(buffer.AsMemory(0, read), ct);
                downloaded += read;

                int pct = totalBytes > 0 ? (int)Math.Clamp(downloaded * 100 / totalBytes, 0, 99) : 50;
                double elapsedSec = Math.Max(sw.Elapsed.TotalSeconds, 0.4);
                double speedBps = downloaded / elapsedSec;
                double speedMBps = speedBps / (1024.0 * 1024.0);

                TimeSpan? eta = null;
                if (speedBps > 1024 && totalBytes > downloaded)
                    eta = TimeSpan.FromSeconds((totalBytes - downloaded) / speedBps);

                item.Progress = pct;
                progress.Report(($"Загрузка: {spec.Name}", pct, downloaded, speedMBps, eta));
            }

            item.Status = "Тихая установка...";
            progress.Report(($"Установка: {spec.Name}", 99, totalBytes, 0, TimeSpan.Zero));

            if (spec.Id == "dx-june2010")
            {
                // Распаковка самораспаковывающегося архива DirectX June 2010 и запуск DXSETUP.exe /silent
                string extractDir = Path.Combine(tempDir, "dx_extracted");
                if (Directory.Exists(extractDir))
                    Directory.Delete(extractDir, true);
                Directory.CreateDirectory(extractDir);

                var extractPsi = new ProcessStartInfo
                {
                    FileName = installerPath,
                    Arguments = $"/Q /T:\"{extractDir}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var extractProc = Process.Start(extractPsi);
                if (extractProc != null)
                    await extractProc.WaitForExitAsync(ct);

                string dxSetup = Path.Combine(extractDir, "DXSETUP.exe");
                if (!File.Exists(dxSetup))
                    return (false, false, "Не найден DXSETUP.exe после распаковки пакета DirectX.");

                var setupPsi = new ProcessStartInfo
                {
                    FileName = dxSetup,
                    Arguments = "/silent",
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using var setupProc = Process.Start(setupPsi);
                if (setupProc != null)
                    await setupProc.WaitForExitAsync(ct);

                item.Progress = 100;
                item.Status = "Установлено";
                return (true, false, "");
            }

            var psi = new ProcessStartInfo
            {
                FileName = installerPath,
                Arguments = spec.InstallerArgs,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi);
            if (proc == null)
                return (false, false, "Не удалось запустить установщик рантайма.");

            await proc.WaitForExitAsync(ct);

            bool ok = proc.ExitCode == 0 || proc.ExitCode == 3010;
            bool rebootReq = proc.ExitCode == 3010;

            if (ok)
            {
                item.Progress = 100;
                item.Status = rebootReq ? "Требуется перезагрузка" : "Установлено";
                return (true, rebootReq, "");
            }

            item.Status = "Ошибка установки";
            return (false, false, $"Код выхода установщика: {proc.ExitCode}");
        }
        catch (OperationCanceledException)
        {
            item.Status = "Отменено";
            return (false, false, "Установка отменена пользователем.");
        }
        catch (Exception ex)
        {
            item.Status = "Ошибка";
            return (false, false, ex.Message);
        }
    }

    private static bool CheckVcRedistRegistry(string subKeyPath, string dllName, bool is64Bit)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(subKeyPath);
            object? installedVal = key?.GetValue("Installed");
            if (installedVal is int i && i == 1)
                return true;
        }
        catch { }

        string sysDir = is64Bit
            ? Environment.GetFolderPath(Environment.SpecialFolder.System)
            : Environment.GetFolderPath(Environment.SpecialFolder.SystemX86);
        return File.Exists(Path.Combine(sysDir, dllName));
    }
}
