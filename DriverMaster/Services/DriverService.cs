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
        $session = New-Object -ComObject Microsoft.Update.Session
        $searcher = $session.CreateUpdateSearcher()
        $result = $searcher.Search("IsInstalled=0 and Type='Driver' and IsHidden=0")
        $items = @()
        for ($i = 0; $i -lt $result.Updates.Count; $i++) {
            $u = $result.Updates.Item($i)
            $items += [PSCustomObject]@{
                Title = [string]$u.Title
                UpdateId = [string]$u.Identity.UpdateID
                Revision = [int]$u.Identity.RevisionNumber
                Downloaded = [bool]$u.IsDownloaded
                EulaAccepted = [bool]$u.EulaAccepted
            }
        }
        ConvertTo-Json -InputObject @($items) -Depth 3 -Compress
        """;

    public async Task<IReadOnlyList<DeviceInfo>> ScanDevicesAsync(CancellationToken ct = default)
    {
        var json = await shell.RunAsync(ScanDevicesScript, ct);
        if (string.IsNullOrWhiteSpace(json)) return [];
        return JsonSerializer.Deserialize<List<DeviceInfo>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }

    public async Task<IReadOnlyList<DriverUpdate>> SearchDriverUpdatesAsync(CancellationToken ct = default)
    {
        var json = await shell.RunAsync(SearchDriversScript, ct);
        if (string.IsNullOrWhiteSpace(json)) return [];
        return JsonSerializer.Deserialize<List<DriverUpdate>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
    }

    public async Task InstallAsync(IEnumerable<DriverUpdate> updates, CancellationToken ct = default)
    {
        var ids = updates.Select(x => new { UpdateId = x.UpdateId, Revision = x.Revision }).ToArray();
        if (ids.Length == 0) return;

        // Only install updates explicitly selected in the UI. The update IDs are serialized
        // as JSON and passed through a Base64-encoded PowerShell script, not interpolated as code.
        var idsJson = JsonSerializer.Serialize(ids);
        var idsBase64 = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(idsJson));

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
                    if ($candidate.Identity.UpdateID -eq $wanted.UpdateId -and
                        $candidate.Identity.RevisionNumber -eq [int]$wanted.Revision) {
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

            [PSCustomObject]@{
                DownloadResult = [int]$downloadResult.ResultCode
                InstallResult = [int]$installResult.ResultCode
                RebootRequired = [bool]$installResult.RebootRequired
                Updates = @($installResult.GetUpdateResult(0).ResultCode)
            } | ConvertTo-Json -Compress
            """;

        await shell.RunAsync(script, ct);
    }
}
