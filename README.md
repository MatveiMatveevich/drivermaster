# DriverMaster (Windows 10 / 11 x64)

Полноценное настольное Windows-приложение на C# (.NET 8, WPF, MVVM) для поиска, проверки, загрузки и установки драйверов через официальный Windows Update Agent API, WMI и PnPUtil.

## Сборка через GitHub Actions
1. Загрузите содержимое архива в репозиторий GitHub.
2. Перейдите во вкладку **Actions** и запустите **Build DriverMaster (Windows x64)**.
3. Скачайте артефакт **`DriverMaster-win-x64`**, содержащий автономный **`DriverMaster.exe`**.

## Локальная сборка на Windows 10 / 11 (.NET 8 SDK)
```powershell
dotnet publish DriverMaster/DriverMaster.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish/win-x64
```
