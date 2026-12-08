using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

public sealed partial class EmulatorInstanceItemViewModel : ViewModelBase
{
    private readonly EmulatorManagerService _manager;
    private readonly Action<string>? _setStatusBar;
    private readonly Func<bool>? _shouldAutoHideWindow;

    public EmulatorInstanceItemViewModel(
        EmulatorInstanceInfo info,
        EmulatorManagerService manager,
        Action<string>? setStatusBar = null,
        Func<bool>? shouldAutoHideWindow = null)
    {
        _manager = manager;
        _setStatusBar = setStatusBar;
        _shouldAutoHideWindow = shouldAutoHideWindow;
        Info = info;
        _name = info.Name;
        _adbAddress = info.AdbAddress;
        _status = info.Status;
        _resolutionText = info.Width.HasValue && info.Height.HasValue
            ? $"{info.Width} x {info.Height}"
            : string.Empty;
    }

    public EmulatorInstanceInfo Info { get; private set; }
    public string InstanceKey => Info.InstanceKey;
    public string BrandName => Info.BrandName;
    public string Index => Info.Index;
    public string IndexBadge => $"#{Info.Index}";

    [ObservableProperty]
    private string _name;

    [ObservableProperty]
    private string _adbAddress;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasResolution))]
    private string _resolutionText;

    public bool HasResolution => !string.IsNullOrEmpty(ResolutionText);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(StatusText))]
    [NotifyPropertyChangedFor(nameof(IsRunning))]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(CanStop))]
    private EmulatorInstanceStatus _status;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(CanStop))]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    private string? _errorMessage;

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);
    public bool IsRunning => Status == EmulatorInstanceStatus.Online;
    public bool CanStart => !IsBusy && Status is EmulatorInstanceStatus.Offline or EmulatorInstanceStatus.Unknown or EmulatorInstanceStatus.Error;
    public bool CanStop => !IsBusy && Status is EmulatorInstanceStatus.Online or EmulatorInstanceStatus.Starting;

    public string StatusText => Status switch
    {
        EmulatorInstanceStatus.Online => Loc.Get("Emulator_StatusOnline"),
        EmulatorInstanceStatus.Starting => Loc.Get("Emulator_StatusStarting"),
        EmulatorInstanceStatus.Stopping => Loc.Get("Emulator_StatusStopping"),
        EmulatorInstanceStatus.Offline => Loc.Get("Emulator_StatusOffline"),
        EmulatorInstanceStatus.Error => Loc.Get("Emulator_StatusError"),
        _ => Loc.Get("Common_Unknown")
    };

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(StatusText));
    }

    public void UpdateFrom(EmulatorInstanceInfo info)
    {
        Info = info;
        Name = info.Name;
        AdbAddress = info.AdbAddress;
        ResolutionText = info.Width.HasValue && info.Height.HasValue
            ? $"{info.Width} x {info.Height}"
            : string.Empty;
        if (!IsBusy)
        {
            Status = info.Status;
        }
    }

    [RelayCommand]
    private async Task StartAsync()
    {
        if (!CanStart) return;

        IsBusy = true;
        ErrorMessage = null;
        Status = EmulatorInstanceStatus.Starting;
        _setStatusBar?.Invoke(Loc.Format("Emulator_StartingInstance", BrandName, Index, Name));

        try
        {
            var updated = await _manager.StartInstanceAsync(
                Info,
                status => Dispatcher.UIThread.Post(() => Status = status),
                hideWindow: _shouldAutoHideWindow?.Invoke() ?? false);
            Info = updated;
            Name = updated.Name;
            AdbAddress = updated.AdbAddress;
            Status = updated.Status;
            _setStatusBar?.Invoke(Loc.Format("Emulator_StartedInstance", BrandName, Index, Name));
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Status = EmulatorInstanceStatus.Error;
            _setStatusBar?.Invoke(Loc.Format("Emulator_StartFailed", BrandName, Index, ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task StopAsync()
    {
        if (!CanStop) return;

        IsBusy = true;
        ErrorMessage = null;
        Status = EmulatorInstanceStatus.Stopping;
        _setStatusBar?.Invoke(Loc.Format("Emulator_StoppingInstance", BrandName, Index, Name));

        try
        {
            var updated = await _manager.StopInstanceAsync(
                Info,
                status => Dispatcher.UIThread.Post(() => Status = status));
            Info = updated;
            Name = updated.Name;
            AdbAddress = updated.AdbAddress;
            Status = updated.Status;
            _setStatusBar?.Invoke(Loc.Format("Emulator_StoppedInstance", BrandName, Index, Name));
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
            Status = EmulatorInstanceStatus.Error;
            _setStatusBar?.Invoke(Loc.Format("Emulator_StopFailed", BrandName, Index, ex.Message));
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed partial class EmulatorViewModel : ViewModelBase
{
    private readonly EmulatorManagerService _manager;
    private readonly StateStoreService? _stateStore;
    private readonly AppState? _appState;
    private readonly Action<string>? _setStatusBar;
    private bool _hasScanned;
    private bool _suppressStateSave;

    public EmulatorViewModel(
        EmulatorManagerService manager,
        Action<string>? setStatusBar = null,
        StateStoreService? stateStore = null,
        AppState? appState = null)
    {
        _manager = manager;
        _setStatusBar = setStatusBar;
        _stateStore = stateStore;
        _appState = appState;
        _statusMessage = Loc.Get("Emulator_InitialStatus");
        _autoHideEmulatorWindow = appState?.AutoHideEmulatorWindow ?? false;
    }

    [ObservableProperty]
    private bool _autoHideEmulatorWindow;

    partial void OnAutoHideEmulatorWindowChanged(bool value)
    {
        if (_suppressStateSave || _appState is null || _stateStore is null)
            return;
        _appState.AutoHideEmulatorWindow = value;
        _ = _stateStore.SaveAsync(_appState);
    }

    public void ApplyLoadedState()
    {
        if (_appState is null)
            return;
        _suppressStateSave = true;
        try
        {
            AutoHideEmulatorWindow = _appState.AutoHideEmulatorWindow;
        }
        finally
        {
            _suppressStateSave = false;
        }
    }

    public ObservableCollection<EmulatorInstanceItemViewModel> Instances { get; } = new();

    public event Action<IReadOnlyList<EmulatorInstanceInfo>>? InstancesUpdated;

    public void RefreshLocalization()
    {
        foreach (var inst in Instances)
        {
            inst.RefreshLocalization();
        }

        if (IsScanning)
        {
            StatusMessage = Loc.Get("Emulator_Scanning");
        }
        else if (!_hasScanned)
        {
            StatusMessage = Loc.Get("Emulator_InitialStatus");
        }
        else
        {
            var runningCount = Instances.Count(i => i.IsRunning);
            StatusMessage = Instances.Count == 0
                ? Loc.Get("Emulator_NoneDetected")
                : Loc.Format("Emulator_DetectedCount", Instances.Count, runningCount);
        }
    }

    public void UpdateInstanceInfo(EmulatorInstanceInfo updated)
    {
        var existing = Instances.FirstOrDefault(i =>
            string.Equals(i.InstanceKey, updated.InstanceKey, StringComparison.OrdinalIgnoreCase));
        existing?.UpdateFrom(updated);
        InstancesUpdated?.Invoke(Instances.Select(i => i.Info).ToList());
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRefresh))]
    private bool _isScanning;

    [ObservableProperty]
    private string _statusMessage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowEmptyInstancesHint))]
    private bool _hasInstances;

    public bool CanRefresh => !IsScanning;
    public bool ShowEmptyInstancesHint => !HasInstances && !IsScanning;

    [RelayCommand]
    public async Task RefreshAsync()
    {
        if (IsScanning) return;

        IsScanning = true;
        StatusMessage = Loc.Get("Emulator_Scanning");
        OnPropertyChanged(nameof(ShowEmptyInstancesHint));

        try
        {
            var (_, instances) = await _manager.DiscoverAllAsync();

            var existingByKey = Instances.ToDictionary(i => i.InstanceKey, StringComparer.OrdinalIgnoreCase);
            var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var info in instances)
            {
                incomingKeys.Add(info.InstanceKey);
                if (existingByKey.TryGetValue(info.InstanceKey, out var existing))
                {
                    existing.UpdateFrom(info);
                }
                else
                {
                    Instances.Add(new EmulatorInstanceItemViewModel(info, _manager, _setStatusBar, () => AutoHideEmulatorWindow));
                }
            }

            for (var i = Instances.Count - 1; i >= 0; i--)
            {
                if (!incomingKeys.Contains(Instances[i].InstanceKey))
                {
                    Instances.RemoveAt(i);
                }
            }

            _hasScanned = true;
            HasInstances = Instances.Count > 0;
            InstancesUpdated?.Invoke(Instances.Select(i => i.Info).ToList());

            var runningCount = Instances.Count(i => i.IsRunning);
            StatusMessage = Instances.Count == 0
                ? Loc.Get("Emulator_NoneDetected")
                : Loc.Format("Emulator_DetectedCount", Instances.Count, runningCount);
            // The count stays on the emulator page: the status bar is for news, not standing state.
        }
        catch (Exception ex)
        {
            StatusMessage = Loc.Format("Emulator_ScanFailed", ex.Message);
            _setStatusBar?.Invoke(StatusMessage);
        }
        finally
        {
            IsScanning = false;
            OnPropertyChanged(nameof(ShowEmptyInstancesHint));
        }
    }
}
