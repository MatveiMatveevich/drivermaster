using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using DriverMaster.Models;
using DriverMaster.Services;
using System.Windows;

namespace DriverMaster.ViewModels;

public sealed class DriversViewModel : ObservableObject
{
    private readonly AppState _state;
    private readonly Func<Task> _refresh;
    private DriverUpdate? _selectedUpdate;
    private bool _isBusy;
    private string _operationText = "Обновления проверяются через Windows Update. Неизвестные размеры и версии не подменяются примерными значениями.";
    public ObservableCollection<DriverUpdate> Updates => _state.Updates;
    public DriverUpdate? SelectedUpdate { get => _selectedUpdate; set => SetProperty(ref _selectedUpdate, value); }
    public bool IsBusy { get => _isBusy; private set { if (SetProperty(ref _isBusy, value)) { OnPropertyChanged(nameof(IsNotBusy)); InstallCommand.RaiseCanExecuteChanged(); RefreshCommand.RaiseCanExecuteChanged(); } } }
    public bool IsNotBusy => !IsBusy;
    public string OperationText { get => _operationText; private set => SetProperty(ref _operationText, value); }
    public int SelectedCount => Updates.Count(x => x.IsSelected);
    public string SelectedSizeText => _state.SelectedSizeText(Updates);
    public AsyncCommand InstallCommand { get; }
    public AsyncCommand RefreshCommand { get; }
    public RelayCommand SelectAllCommand { get; }
    public RelayCommand ClearSelectionCommand { get; }

    public DriversViewModel(AppState state, Func<Task> refresh)
    {
        _state = state;
        _refresh = refresh;
        InstallCommand = new AsyncCommand(InstallSelectedAsync, () => !IsBusy && SelectedCount > 0);
        RefreshCommand = new AsyncCommand(RefreshAsync, () => !IsBusy);
        SelectAllCommand = new RelayCommand(_ => SetSelection(true));
        ClearSelectionCommand = new RelayCommand(_ => SetSelection(false));
        Updates.CollectionChanged += OnCollectionChanged;
        AttachItems();
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (DriverUpdate item in e.NewItems) item.PropertyChanged += OnUpdatePropertyChanged;
        if (e.OldItems is not null) foreach (DriverUpdate item in e.OldItems) item.PropertyChanged -= OnUpdatePropertyChanged;
        OnPropertyChanged(nameof(SelectedCount));
        OnPropertyChanged(nameof(SelectedSizeText));
    }

    private void AttachItems()
    {
        foreach (var update in Updates) update.PropertyChanged += OnUpdatePropertyChanged;
    }

    private void OnUpdatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DriverUpdate.IsSelected))
        {
            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(SelectedSizeText));
            InstallCommand.RaiseCanExecuteChanged();
        }
    }

    private void SetSelection(bool value)
    {
        foreach (var update in Updates) update.IsSelected = value;
    }

    private async Task RefreshAsync()
    {
        await _refresh();
        SelectedUpdate = null;
    }

    private async Task InstallSelectedAsync()
    {
        var selected = Updates.Where(x => x.IsSelected).ToList();
        if (selected.Count == 0) return;
        if (!WindowsUpdateService.IsRunningAsAdministrator())
        {
            MessageBox.Show("Для установки драйверов Windows требует права администратора. Закройте DriverMaster и запустите DriverMaster.exe через «Запуск от имени администратора», затем повторите операцию.", "Требуются права администратора", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        var size = _state.SelectedSizeText(Updates);
        var confirm = MessageBox.Show(
            $"Будет выполнена загрузка и установка {selected.Count} выбранных обновлений через Windows Update.\n\nПримерный размер: {size}.\n\nПродолжить?",
            "Подтверждение установки драйверов", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        IsBusy = true;
        try
        {
            if (_state.Settings.CreateRestorePointBeforeInstall)
            {
                var backupConfirm = MessageBox.Show("В настройках включено создание точки восстановления. Создать её перед установкой? Для этого Windows запросит права администратора.", "Точка восстановления", MessageBoxButton.YesNoCancel, MessageBoxImage.Question);
                if (backupConfirm == MessageBoxResult.Cancel) return;
                if (backupConfirm == MessageBoxResult.Yes)
                {
                    OperationText = "Создание точки восстановления Windows...";
                    try { await _state.ToolsService.CreateRestorePointAsync(); }
                    catch (Exception ex)
                    {
                        var proceed = MessageBox.Show("Не удалось создать точку восстановления:\n" + ex.Message + "\n\nПродолжить установку без неё?", "Предупреждение", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                        if (proceed != MessageBoxResult.Yes) return;
                    }
                }
            }

            foreach (var update in selected) update.Status = "Подготовка";
            OperationText = "Загрузка пакетов через Windows Update. Точный прогресс передачи Windows не предоставляет.";
            var outcomes = await _state.InstallSelectedAsync(selected);
            var success = outcomes.Count(x => x.Success);
            var errors = outcomes.Count - success;
            var reboot = outcomes.Any(x => x.RebootRequired);
            OperationText = $"Завершено. Успешно: {success}; ошибок: {errors}." + (reboot ? " Требуется перезагрузка." : "");
            if (_state.Settings.Notifications || errors > 0)
                MessageBox.Show(OperationText, "Результат установки", MessageBoxButton.OK, errors == 0 ? MessageBoxImage.Information : MessageBoxImage.Warning);
            if (success > 0)
            {
                OperationText += " Обновляю сведения...";
                await RefreshAsync();
                OperationText = $"Данные обновлены. Успешно установлено: {success}; ошибок: {errors}." + (reboot ? " Требуется перезагрузка." : "");
            }
        }
        catch (Exception ex)
        {
            OperationText = "Операция завершилась ошибкой: " + ex.Message;
            MessageBox.Show(ex.Message, "Ошибка установки", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
            OnPropertyChanged(nameof(SelectedCount));
            OnPropertyChanged(nameof(SelectedSizeText));
        }
    }
}
