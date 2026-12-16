using System;
using System.Diagnostics;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Programmka.Middleware;

namespace Programmka.Models;

public partial class ToggleAction : ObservableObject
{
    public string OnStatus { get; }
    public string OffStatus { get; }

    private readonly Func<bool, Task> _callback;
    private bool _restoring;

    public ToggleAction(string onStatus, string offStatus, bool initial, Action<bool> callback)
        : this(onStatus, offStatus, initial, value =>
        {
            callback(value);
            return Task.CompletedTask;
        })
    {
    }

    public ToggleAction(string onStatus, string offStatus, bool initial, Func<bool, Task> callback)
    {
        OnStatus = onStatus;
        OffStatus = offStatus;
        isChecked = initial;
        statusText = initial ? OnStatus : OffStatus;
        _callback = callback;
    }

    [ObservableProperty] private bool isChecked;
    [ObservableProperty] private string statusText;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanChange))]
    private bool isChanging;

    public bool CanChange => !IsChanging;

    partial void OnIsCheckedChanged(bool value) => _ = ApplyValueAsync(value);

    private async Task ApplyValueAsync(bool value)
    {
        if (_restoring) return;

        IsChanging = true;
        try
        {
            await _callback(value);
            StatusText = value ? OnStatus : OffStatus;
            CommandMiddleware.SetStatus?.Invoke("Успешно");
        }
        catch (Exception error)
        {
            Trace.TraceError("Не удалось изменить параметр: {0}", error);
            _restoring = true;
            try
            {
                IsChecked = !value;
                StatusText = IsChecked ? OnStatus : OffStatus;
            }
            finally
            {
                _restoring = false;
            }

            CommandMiddleware.SetStatus?.Invoke("Ошибка. Подробности в журнале.");
        }
        finally
        {
            IsChanging = false;
        }
    }
}
