using System.Text.Json;
using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class DriverService(PowerShellService shell)
{
    private const string ScanDevicesScript = """
        $ErrorActionPreference = 'Stop'
        $items = @(Get-CimInstance Win32_PnPEntity | ForEach-Object {
            [PSCustomObject]@{
                Name = [string]$_.Name
                DeviceId = [string]$_.PNPDeviceID
                Manufacturer = [string]$_.Manufacturer
                StatusCode = [int]$_.ConfigManagerErrorCode
            }
        })
        ConvertTo-Json -InputObject $items -Depth 3 -Compress
        """;

    private const string SearchDriversScript = """
        $ErrorActionPreference = 'Stop'
        $installed = @(Get-CimInstance Win32_PnPSignedDriver | ForEach-Object {
            [PSCustomObject]@{
                DeviceName = [string]$_.DeviceName
                DeviceId = [string]$_.DeviceID
                DriverVersion = [string]$_.DriverVersion
                DriverDate = if ($_.DriverDate) { ([datetime]$_.DriverDate).ToString('o') } else { $null }
                Provider = [string]$_.DriverProviderName
            }
        })
        $session = New-Object -ComObject Microsoft.Update.Session
        $searcher = $session.CreateUpdateSearcher()
        $result = $searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
        $items = @()
        for ($i = 0; $i -lt $result.Updates.Count; $i++) {
            $u = $result.Updates.Item($i)
            $driver = $null
            try { $driver = $u.Driver } catch {}
            $hardwareIds = @()
            $model = ''
            $version = ''
            $releaseDate = $null
            $provider = ''
            if ($driver) {
                try { $hardwareIds = @($driver.DriverHardwareID) } catch {}
                try { $model = [string]$driver.DriverModel } catch {}
                try { $version = [string]$driver.DriverVersion } catch {}
                try { if ($driver.DriverVerDate) { $releaseDate = ([datetime]$driver.DriverVerDate).ToString('o') } } catch {}
                try { $provider = [string]$driver.DriverProvider } catch {}
            }
            $current = $null
            if ($hardwareIds.Count -gt 0) {
                foreach ($candidateInstalled in $installed) {
                    foreach ($hardwareId in $hardwareIds) {
                        if ($hardwareId -and ($candidateInstalled.DeviceId -like ($hardwareId + '*') -or $hardwareId -like ($candidateInstalled.DeviceId + '*'))) {
                            $current = $candidateInstalled
                            break
                        }
                    }
                    if ($current) { break }
                }
            }
            if (-not $current -and $model) {
                $current = $installed | Where-Object { $_.DeviceName -eq $model } | Select-Object -First 1
            }
            $items += [PSCustomObject]@{
                Title = [string]$u.Title
                UpdateId = [string]$u.Identity.UpdateID
                Revision = [int]$u.Identity.RevisionNumber
                Downloaded = [bool]$u.IsDownloaded
                EulaAccepted = [bool]$u.EulaAccepted
                SizeBytes = [long]$u.MaxDownloadSize
                NewVersion = $version
                ReleaseDate = $releaseDate
                CurrentVersion = if ($current -and $current.DriverVersion) { [string]$current.DriverVersion } else { 'Не найден' }
                CurrentDate = if ($current -and $current.DriverDate) { [string]$current.DriverDate } else { $null }
                Provider = if ($provider) { $provider } elseif ($current) { [string]$current.Provider } else { '' }
            }
        }
        ConvertTo-Json -InputObject @($items) -Depth 4 -Compress
        """;

    public async Task<IReadOnlyList<DeviceInfo>> ScanDevicesAsync(CancellationToken ct = default)
    {
        var json = await shell.RunAsync(ScanDevicesScript, ct);
        if (string.IsNullOrWhiteSpace(json)) return [];
        return JsonSerializer.Deserialize<List<DeviceInfo>>(json, JsonOptions) ?? [];
    }

    public async Task<int> GetInstalledDriverCountAsync(CancellationToken ct = default)
    {
        const string script = """
            $ErrorActionPreference = 'Stop'
            $count = @(Get-CimInstance Win32_PnPSignedDriver).Count
            [PSCustomObject]@{ Count = [int]$count } | ConvertTo-Json -Compress
            """;
        var json = await shell.RunAsync(script, ct);
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("Count", out var count) ? count.GetInt32() : 0;
    }

    public async Task<IReadOnlyList<DriverUpdate>> SearchDriverUpdatesAsync(CancellationToken ct = default)
    {
        var json = await shell.RunAsync(SearchDriversScript, ct);
        if (string.IsNullOrWhiteSpace(json)) return [];
        var updates = JsonSerializer.Deserialize<List<DriverUpdate>>(json, JsonOptions) ?? [];
        foreach (var update in updates)
        {
            if (update.CurrentDate is { } current && current.Kind == DateTimeKind.Unspecified)
                update.CurrentDate = DateTime.SpecifyKind(current, DateTimeKind.Local);
        }
        return updates;
    }

    public async Task<InstallReport> InstallAsync(IEnumerable<DriverUpdate> updates, CancellationToken ct = default)
    {
        var ids = updates.Select(x => new { UpdateId = x.UpdateId, Revision = x.Revision }).ToArray();
        if (ids.Length == 0) return new InstallReport();
        var idsBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(JsonSerializer.Serialize(ids)));

        var script = $$"""
            $ErrorActionPreference = 'Stop'
            $idsJson = [System.Text.Encoding]::UTF8.GetString([System.Convert]::FromBase64String('{{idsBase64}}'))
            $ids = ConvertFrom-Json -InputObject $idsJson
            $session = New-Object -ComObject Microsoft.Update.Session
            $searcher = $session.CreateUpdateSearcher()
            $found = $searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
            $collection = New-Object -ComObject Microsoft.Update.UpdateColl
            foreach ($wanted in $ids) {
                for ($i = 0; $i -lt $found.Updates.Count; $i++) {
                    $candidate = $found.Updates.Item($i)
                    if ($candidate.Identity.UpdateID -eq $wanted.UpdateId -and $candidate.Identity.RevisionNumber -eq [int]$wanted.Revision) {
                        if (-not $candidate.EulaAccepted) { $candidate.AcceptEula() }
                        [void]$collection.Add($candidate)
                    }
                }
            }
            if ($collection.Count -eq 0) { throw 'Выбранные драйверы больше не доступны в Центре обновления.' }
            $downloader = $session.CreateUpdateDownloader()
            $downloader.Updates = $collection
            $downloadResult = $downloader.Download()
            $installer = $session.CreateUpdateInstaller()
            $installer.Updates = $collection
            $installResult = $installer.Install()
            $results = @()
            for ($i = 0; $i -lt $collection.Count; $i++) {
                $r = $installResult.GetUpdateResult($i)
                $results += [PSCustomObject]@{ ResultCode = [int]$r.ResultCode }
            }
            [PSCustomObject]@{
                Succeeded = @($results | Where-Object { $_.ResultCode -eq 2 -or $_.ResultCode -eq 3 }).Count
                Failed = @($results | Where-Object { $_.ResultCode -ne 2 -and $_.ResultCode -ne 3 }).Count
                RebootRequired = [bool]$installResult.RebootRequired
            } | ConvertTo-Json -Compress
            """;

        var output = await shell.RunAsync(script, ct);
        return JsonSerializer.Deserialize<InstallReport>(output, JsonOptions) ?? new InstallReport();
    }

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
}
