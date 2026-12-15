using DriverMaster.Helpers;

namespace DriverMaster.Services;

public class DialogService : ObservableObject
{
    private bool _isOpen;
    private string _title = "";
    private string _message = "";
    private bool _isConfirmation;
    private string _iconKind = "Info";
    private TaskCompletionSource<bool>? _tcs;

    public bool IsOpen { get => _isOpen; set => SetProperty(ref _isOpen, value); }
    public string Title { get => _title; set => SetProperty(ref _title, value); }
    public string Message { get => _message; set => SetProperty(ref _message, value); }
    public bool IsConfirmation { get => _isConfirmation; set => SetProperty(ref _isConfirmation, value); }
    public string IconKind { get => _iconKind; set => SetProperty(ref _iconKind, value); }

    public RelayCommand ConfirmCommand { get; }
    public RelayCommand CancelCommand { get; }

    public DialogService()
    {
        ConfirmCommand = new RelayCommand(_ => Close(true));
        CancelCommand = new RelayCommand(_ => Close(false));
    }

    public Task ShowInfoAsync(string title, string message, string iconKind = "Info")
    {
        Title = title;
        Message = message;
        IconKind = iconKind;
        IsConfirmation = false;
        IsOpen = true;
        _tcs = new TaskCompletionSource<bool>();
        return _tcs.Task;
    }

    public Task<bool> ShowConfirmAsync(string title, string message, string iconKind = "Question")
    {
        Title = title;
        Message = message;
        IconKind = iconKind;
        IsConfirmation = true;
        IsOpen = true;
        _tcs = new TaskCompletionSource<bool>();
        return _tcs.Task;
    }

    private void Close(bool result)
    {
        IsOpen = false;
        _tcs?.TrySetResult(result);
    }
}
