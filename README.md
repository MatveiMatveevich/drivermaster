# DriverMaster (Windows 10 / 11 x64)

Полноценное десктопное приложение для поиска, проверки, загрузки и безопасной установки драйверов через официальный **Windows Update Agent API (WHQL)** и **WMI**.

## Сборка локально (Windows x64)

```powershell
dotnet restore DriverMaster.csproj -r win-x64
dotnet publish DriverMaster.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish_out
```

## Автоматическая сборка через GitHub Actions

При загрузке репозитория на GitHub автоматически запустится workflow `.github/workflows/build-windows.yml`, который соберёт `DriverMaster.exe` и упакует его в артефакт `DriverMaster-win-x64.zip`.
