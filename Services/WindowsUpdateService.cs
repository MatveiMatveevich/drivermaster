using DriverMaster.Models;

namespace DriverMaster.Services;

public sealed class WindowsUpdateService
{
    public Task<List<DriverUpdate>> SearchDriverUpdatesAsync(IReadOnlyList<DeviceInfo> devices) =>
        Task.Run(() => SearchDriverUpdates(devices));

    private static List<DriverUpdate> SearchDriverUpdates(IReadOnlyList<DeviceInfo> devices)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Windows Update доступен только в Windows.");
        var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session");
        if (sessionType is null) throw new InvalidOperationException("Компонент Windows Update Agent не найден.");

        dynamic session = Activator.CreateInstance(sessionType)!;
        dynamic searcher = session.CreateUpdateSearcher();
        dynamic searchResult = searcher.Search("IsInstalled=0 and Type='Driver'");
        dynamic updates = searchResult.Updates;
        var result = new List<DriverUpdate>();

        for (var i = 0; i < (int)updates.Count; i++)
        {
            dynamic update = updates.Item(i);
            try
            {
                dynamic identity = update.Identity;
                var updateId = Convert.ToString(identity.UpdateID) ?? "";
                var title = Convert.ToString(update.Title) ?? "Обновление драйвера";
                var manufacturer = TryString(() => update.DriverManufacturer);
                var model = TryString(() => update.DriverModel);
                var provider = TryString(() => update.DriverProvider);
                // Windows Update Agent exposes DriverVerDate and hardware identity, but not a
                // consistently available structured driver-version property. Do not parse a
                // version from a localized title: show "Неизвестно" instead.
                const string newVersion = "Неизвестно";
                var hardwareId = TryString(() => update.DriverHardwareID);
                var description = TryString(() => update.Description);
                var releaseDate = TryDate(() => update.DriverVerDate) ?? TryDate(() => update.LastDeploymentChangeTime);
                var size = TryLong(() => update.MaxDownloadSize);
                var device = MatchDevice(devices, title, model, manufacturer, hardwareId);

                result.Add(new DriverUpdate
                {
                    UpdateId = updateId,
                    Title = title,
                    Manufacturer = FirstUseful(manufacturer, provider, device?.Manufacturer),
                    DeviceName = FirstUseful(model, device?.Name, title),
                    OldVersion = device?.DriverVersion ?? "Неизвестно",
                    OldDate = device?.DriverDateText ?? "Неизвестно",
                    NewVersion = string.IsNullOrWhiteSpace(newVersion) ? "Неизвестно" : newVersion,
                    ReleaseDate = releaseDate,
                    DownloadSizeBytes = size > 0 ? size : null,
                    Description = string.IsNullOrWhiteSpace(description) ? "Описание не предоставлено Windows Update." : description,
                    IsDownloaded = TryBool(() => update.IsDownloaded),
                    Status = TryBool(() => update.IsDownloaded) ? "Загружен" : "Доступно"
                });
            }
            catch
            {
                // Один некорректный элемент каталога не должен прерывать общий поиск.
            }
        }

        return result.OrderBy(x => x.Title).ToList();
    }

    public Task<List<InstallationOutcome>> InstallSelectedAsync(IReadOnlyCollection<string> updateIds) =>
        Task.Run(() => InstallSelected(updateIds));

    private static List<InstallationOutcome> InstallSelected(IReadOnlyCollection<string> updateIds)
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException("Установка драйверов доступна только в Windows.");
        if (updateIds.Count == 0) return [];
        if (!IsAdministrator()) throw new InvalidOperationException("Для установки драйверов нужны права администратора. Закройте программу и запустите её от имени администратора, затем повторите установку.");

        var sessionType = Type.GetTypeFromProgID("Microsoft.Update.Session") ?? throw new InvalidOperationException("Windows Update Agent не найден.");
        dynamic session = Activator.CreateInstance(sessionType)!;
        dynamic searcher = session.CreateUpdateSearcher();
        dynamic searchResult = searcher.Search("IsInstalled=0 and Type='Driver'");
        dynamic available = searchResult.Updates;
        var collectionType = Type.GetTypeFromProgID("Microsoft.Update.UpdateColl") ?? throw new InvalidOperationException("Не удалось создать коллекцию обновлений Windows.");
        dynamic selected = Activator.CreateInstance(collectionType)!;
        var titles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < (int)available.Count; i++)
        {
            dynamic update = available.Item(i);
            dynamic identity = update.Identity;
            var id = Convert.ToString(identity.UpdateID) ?? "";
            if (!updateIds.Contains(id, StringComparer.OrdinalIgnoreCase)) continue;
            try
            {
                if (!TryBool(() => update.EulaAccepted)) update.AcceptEula();
                selected.Add(update);
                titles[id] = Convert.ToString(update.Title) ?? "Обновление драйвера";
            }
            catch (Exception ex)
            {
                titles[id] = Convert.ToString(update.Title) ?? "Обновление драйвера";
                // Ошибка согласия с условиями фиксируется ниже как отдельный результат.
                titles[id] += "|EULA:" + ex.Message;
            }
        }

        if ((int)selected.Count == 0)
        {
            return updateIds.Select(id => new InstallationOutcome { UpdateId = id, Title = titles.TryGetValue(id, out var t) ? t : "Обновление драйвера", Success = false, Status = "Не найдено", Error = "Обновление больше не доступно в каталоге Windows Update." }).ToList();
        }

        dynamic downloader = session.CreateUpdateDownloader();
        downloader.Updates = selected;
        dynamic downloadResult = downloader.Download();
        var downloadCode = Convert.ToInt32(downloadResult.ResultCode);
        if (downloadCode >= 4)
        {
            return updateIds.Select(id => new InstallationOutcome { UpdateId = id, Title = titles.TryGetValue(id, out var t) ? t : "Обновление драйвера", Success = false, Status = "Ошибка загрузки", Error = "Windows Update не смог загрузить пакет. Код результата: " + downloadCode }).ToList();
        }

        dynamic installer = session.CreateUpdateInstaller();
        if (TryBool(() => installer.IsBusy))
            throw new InvalidOperationException("Сейчас Windows уже выполняет другую операцию обновления. Повторите попытку позже.");
        installer.Updates = selected;
        dynamic installResult = installer.Install();
        var rebootRequired = TryBool(() => installResult.RebootRequired);
        var outcomes = new List<InstallationOutcome>();
        for (var i = 0; i < (int)selected.Count; i++)
        {
            dynamic item = selected.Item(i);
            dynamic identity = item.Identity;
            var id = Convert.ToString(identity.UpdateID) ?? "";
            dynamic itemResult = installResult.GetUpdateResult(i);
            var code = Convert.ToInt32(itemResult.ResultCode);
            var success = code is 2 or 3;
            var hresult = TryString(() => itemResult.HResult);
            outcomes.Add(new InstallationOutcome
            {
                UpdateId = id,
                Title = titles.TryGetValue(id, out var title) ? title : (Convert.ToString(item.Title) ?? "Обновление драйвера"),
                Success = success,
                Status = success ? (code == 3 ? "Установлено с предупреждениями" : "Установлено") : "Ошибка установки",
                Error = success ? "" : $"Windows Update вернул код {code}, HRESULT {hresult}.",
                RebootRequired = rebootRequired
            });
        }

        foreach (var id in updateIds.Where(id => outcomes.All(o => !o.UpdateId.Equals(id, StringComparison.OrdinalIgnoreCase))))
            outcomes.Add(new InstallationOutcome { UpdateId = id, Title = titles.TryGetValue(id, out var title) ? title : "Обновление драйвера", Success = false, Status = "Не установлено", Error = "Обновление не было передано установщику." });

        return outcomes;
    }

    public static bool IsRunningAsAdministrator() => IsAdministrator();

    private static bool IsAdministrator()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        return new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    private static DeviceInfo? MatchDevice(IReadOnlyList<DeviceInfo> devices, string title, string model, string manufacturer, string hardwareId)
    {
        if (!string.IsNullOrWhiteSpace(hardwareId))
        {
            var match = devices.FirstOrDefault(d => d.HardwareIds.Any(id => hardwareId.Contains(id, StringComparison.OrdinalIgnoreCase) || id.Contains(hardwareId, StringComparison.OrdinalIgnoreCase)));
            if (match is not null) return match;
        }
        var search = (model + " " + title).Trim();
        if (search.Length < 4) return null;
        return devices.FirstOrDefault(d =>
            (!string.IsNullOrWhiteSpace(manufacturer) && d.Manufacturer.Contains(manufacturer, StringComparison.OrdinalIgnoreCase)) &&
            ((!string.IsNullOrWhiteSpace(model) && model.Length >= 4 && d.Name.Contains(model, StringComparison.OrdinalIgnoreCase))
             || (d.Name.Length >= 8 && search.Contains(d.Name, StringComparison.OrdinalIgnoreCase))));
    }

    private static string FirstUseful(params string?[] values) => values.FirstOrDefault(v => !string.IsNullOrWhiteSpace(v)) ?? "Неизвестно";
    private static string TryString(Func<object?> read) { try { return Convert.ToString(read()) ?? ""; } catch { return ""; } }
    private static bool TryBool(Func<object?> read) { try { return Convert.ToBoolean(read()); } catch { return false; } }
    private static long TryLong(Func<object?> read) { try { return Convert.ToInt64(read()); } catch { return 0; } }
    private static DateTime? TryDate(Func<object?> read) { try { var v = read(); return v is DateTime d ? d : DateTime.TryParse(Convert.ToString(v), out var parsed) ? parsed : null; } catch { return null; } }
}
