# DriverMaster (Windows 10 / 11 x64)

Полноценное настольное приложение на C# (.NET 8, WPF, MVVM) для поиска, проверки, загрузки и установки драйверов через официальный Windows Update Agent API, WMI и PnPUtil.

## Как собрать готовый `DriverMaster.exe`

### Вариант 1: Через GitHub Actions (автоматически в облаке)
1. Создайте репозиторий на GitHub и загрузите в него все файлы из этого архива (сохраняя папку `.github/workflows/build-windows.yml`).
2. Откройте вкладку **Actions** в репозитории и запустите workflow **Build DriverMaster (Windows x64)**.
3. Скачайте готовый артефакт **`DriverMaster-win-x64`**, содержащий автономный `DriverMaster.exe`.

### Вариант 2: Локально на Windows 10/11 (требуется .NET 8 SDK)
Выполните в терминале в корне распакованной папки:
```powershell
dotnet publish DriverMaster/DriverMaster.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o ./publish/win-x64
```
Готовый исполняемый файл появится по пути `publish/win-x64/DriverMaster.exe`.
