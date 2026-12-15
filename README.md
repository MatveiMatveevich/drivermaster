# DriverMaster

Windows WPF application (.NET 8, x64) for inventorying PnP devices and discovering/installing driver updates exposed by Windows Update Agent.

## Build
Requires Windows 10/11 x64 and .NET 8 SDK.

```powershell
dotnet restore
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

## Current implementation
- Dark purple WPF interface and section navigation.
- Device inventory via `Win32_PnPSignedDriver` (System.Management).
- Driver update discovery via Windows Update Agent COM query (`Type='Driver'`).
- Download/install selected updates through Windows Update Agent.
- Persistent operation journal in `%LOCALAPPDATA%\DriverMaster\journal.json`.
- CSV device export and basic system information.
- GitHub Actions workflow produces `DriverMaster-win-x64.zip`.

## Important limitations
- Windows Update only exposes updates applicable/offered to this machine; this is not a universal driver catalog.
- WUA metadata may not expose old/new driver versions, release dates, or exact download sizes. The UI intentionally shows `Неизвестно` rather than fabricating values.
- Some updates require administrator privileges or a reboot. Run elevated if Windows requests it.
- Restore point creation, backup/restore, automatic startup, language switching, notification settings, detailed progress/speed estimates, and full test coverage are not implemented yet.
- Installation success is based on Windows Update Agent result codes; check Windows Update history / Device Manager after installation.
