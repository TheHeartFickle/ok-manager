using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

public partial class ChildSessionViewModel : ViewModelBase
{
    private readonly StateStoreService _stateStore;
    private readonly AppState _appState;
    private ChildSessionEnvironmentStatus? _lastEnvStatus;
    private bool _suppressSave;

    public ChildSessionViewModel(
        StateStoreService stateStore,
        AppState appState,
        ChildSessionSystemSupport? systemSupport = null)
    {
        _stateStore = stateStore;
        _appState = appState;

        ResolutionPresets = new ObservableCollection<ChildSessionResolutionPreset>();
        PopulateResolutionPresets();
        _selectedResolution = ResolvePresetFromState(appState);

        _isSystemVersionSupported = systemSupport?.IsSupported ?? true;
        _systemVersionDisplay = !string.IsNullOrWhiteSpace(systemSupport?.OsDisplayName)
            ? systemSupport.OsDisplayName
            : Loc.Get("Child_NotChecked");
        _termServiceStatus = Loc.Get("Child_NotChecked");
        _scheduleServiceStatus = Loc.Get("Child_NotChecked");
        _activeSessionDisplay = Loc.Get("Common_None");
        _statusMessage = _isSystemVersionSupported
            ? Loc.Get("Child_InitialStatus")
            : Loc.Format("Child_UnsupportedAlertMessage", _systemVersionDisplay);
    }

    private void PopulateResolutionPresets()
    {
        ResolutionPresets.Clear();
        ResolutionPresets.Add(new(Loc.Get("Child_Res1080p"), 1920, 1080));
        ResolutionPresets.Add(new("1600 x 900", 1600, 900));
        ResolutionPresets.Add(new(Loc.Get("Child_Res720p"), 1280, 720));
        ResolutionPresets.Add(new(Loc.Get("Child_Res1440p"), 2560, 1440));
        ResolutionPresets.Add(new(Loc.Get("Child_ResMatchPrimary"), 0, 0, MatchPrimary: true));
    }

    private ChildSessionResolutionPreset ResolvePresetFromState(AppState state)
        => state.ChildSessionMatchPrimary
            ? ResolutionPresets.Last()
            : ResolutionPresets.FirstOrDefault(p => p.Width == state.ChildSessionWidth && p.Height == state.ChildSessionHeight)
              ?? ResolutionPresets[0];

    /// <summary>Syncs resolution preset from <see cref="AppState"/> after async startup load.</summary>
    public void ApplyLoadedState()
    {
        _suppressSave = true;
        try
        {
            SelectedResolution = ResolvePresetFromState(_appState);
        }
        finally
        {
            _suppressSave = false;
        }
    }

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(PreviewButtonText));
        _suppressSave = true;
        try
        {
            PopulateResolutionPresets();
            SelectedResolution = ResolvePresetFromState(_appState);
        }
        finally
        {
            _suppressSave = false;
        }

        OnPropertyChanged(nameof(IsWindows64BitDisplay));
        OnPropertyChanged(nameof(IsChildSessionsEnabledDisplay));
        OnPropertyChanged(nameof(IsRdpHardwareGpuEnabledDisplay));
        OnPropertyChanged(nameof(IsAgentConnectedDisplay));
        OnPropertyChanged(nameof(ConnectionStatusText));

        if (_lastEnvStatus is { } status)
        {
            ActiveSessionDisplay = status.ActiveChildSessionId.HasValue
                ? Loc.Format("Child_SessionIdFmt", status.ActiveChildSessionId.Value)
                : Loc.Get("Common_None");
            StatusMessage = !status.IsSystemVersionSupported
                ? Loc.Format("Child_UnsupportedAlertMessage", status.SystemVersionDisplay)
                : status.IsReady ? Loc.Get("Child_EnvReady") : Loc.Get("Child_EnvNotReady");
        }
        else
        {
            TermServiceStatus = Loc.Get("Child_NotChecked");
            ScheduleServiceStatus = Loc.Get("Child_NotChecked");
            ActiveSessionDisplay = Loc.Get("Common_None");
            StatusMessage = IsSystemVersionSupported
                ? Loc.Get("Child_InitialStatus")
                : Loc.Format("Child_UnsupportedAlertMessage", SystemVersionDisplay);
        }
    }

    public ObservableCollection<ChildSessionResolutionPreset> ResolutionPresets { get; }
    public ObservableCollection<string> Diagnostics { get; } = new();

    [ObservableProperty]
    private ChildSessionResolutionPreset _selectedResolution;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected))]
    [NotifyPropertyChangedFor(nameof(CanConnect))]
    [NotifyPropertyChangedFor(nameof(CanDisconnect))]
    [NotifyPropertyChangedFor(nameof(ConnectionStatusText))]
    private ChildSessionConnectionState _connectionState = ChildSessionConnectionState.Disconnected;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewButtonText))]
    private bool _isPreviewVisible;

    /// <summary>One button shows or hides the preview window, so it says what it will do.</summary>
    public string PreviewButtonText => Loc.Get(IsPreviewVisible ? "Child_HidePreviewBtn" : "Child_ShowPreviewBtn");

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWindows64BitDisplay))]
    private bool _isWindows64Bit;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanConnect))]
    [NotifyPropertyChangedFor(nameof(ConnectionStatusText))]
    private bool _isSystemVersionSupported = true;

    [ObservableProperty]
    private string _systemVersionDisplay;

    [ObservableProperty]
    private bool _isAdministrator;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsChildSessionsEnabledDisplay))]
    private bool _isChildSessionsEnabled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsRdpHardwareGpuEnabledDisplay))]
    private bool _isRdpHardwareGpuEnabled;

    [ObservableProperty]
    private string _termServiceStatus;

    [ObservableProperty]
    private bool _isTermServiceRunning;

    [ObservableProperty]
    private string _scheduleServiceStatus;

    [ObservableProperty]
    private bool _isScheduleServiceRunning;

    [ObservableProperty]
    private string _activeSessionDisplay;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAgentConnectedDisplay))]
    private bool _isAgentConnected;

    [ObservableProperty]
    private bool _isEnvironmentReady;

    [ObservableProperty]
    private string _statusMessage;

    /// <summary>True when the user let passwordless accounts sign in to the Child Session (LimitBlankPasswordUse = 0).</summary>
    [ObservableProperty]
    private bool _isBlankPasswordRemoteLogonAllowed;

    public bool IsConnected => ConnectionState == ChildSessionConnectionState.Connected;
    public bool CanConnect => IsSystemVersionSupported && ConnectionState is ChildSessionConnectionState.Disconnected or ChildSessionConnectionState.Error;
    public bool CanDisconnect => ConnectionState is ChildSessionConnectionState.Connected or ChildSessionConnectionState.Connecting;

    public string IsWindows64BitDisplay => IsWindows64Bit ? Loc.Get("Common_Yes64Bit") : Loc.Get("Common_No");
    public string IsChildSessionsEnabledDisplay => IsChildSessionsEnabled ? Loc.Get("Common_Enabled") : Loc.Get("Common_Disabled");
    public string IsRdpHardwareGpuEnabledDisplay => IsRdpHardwareGpuEnabled ? Loc.Get("Common_Enabled") : Loc.Get("Common_Disabled");
    public string IsAgentConnectedDisplay => IsAgentConnected ? Loc.Get("Common_Connected") : Loc.Get("Common_Disconnected");

    public string ConnectionStatusText => !IsSystemVersionSupported
        ? Loc.Get("Child_SystemUnsupportedShort")
        : ConnectionState switch
        {
            ChildSessionConnectionState.Connected => Loc.Get("Common_Connected"),
            ChildSessionConnectionState.Connecting => Loc.Get("Common_Connecting"),
            ChildSessionConnectionState.Error => Loc.Get("Common_ConnectionError"),
            _ => Loc.Get("Common_Disconnected")
        };

    public Func<Task>? CheckEnvironmentHandler { get; set; }
    public Func<Task>? RepairEnvironmentHandler { get; set; }
    public Func<Task>? ConnectHandler { get; set; }
    public Func<Task>? DisconnectHandler { get; set; }
    public Func<Task>? LogoffOtherSessionsHandler { get; set; }
    public Func<Task>? RestoreBlankPasswordRestrictionHandler { get; set; }
    public Action<bool>? SetPreviewVisibilityHandler { get; set; }
    public event Action<GameResolution>? EffectiveResolutionChanged;

    public GameResolution GetEffectiveResolution()
    {
        if (SelectedResolution is { MatchPrimary: false, Width: > 0, Height: > 0 } preset)
            return new GameResolution(preset.Width, preset.Height);

        var bounds = System.Windows.Forms.Screen.PrimaryScreen?.Bounds;
        return bounds is { Width: > 0, Height: > 0 }
            ? new GameResolution(bounds.Value.Width, bounds.Value.Height)
            : new GameResolution(1920, 1080);
    }

    partial void OnSelectedResolutionChanged(ChildSessionResolutionPreset value)
    {
        if (value is null) return;
        if (!_suppressSave)
        {
            _appState.ChildSessionMatchPrimary = value.MatchPrimary;
            if (!value.MatchPrimary)
            {
                _appState.ChildSessionWidth = value.Width;
                _appState.ChildSessionHeight = value.Height;
            }
            _ = _stateStore.SaveAsync(_appState);
        }
        EffectiveResolutionChanged?.Invoke(GetEffectiveResolution());
    }

    public void ApplyEnvironmentStatus(ChildSessionEnvironmentStatus status)
    {
        _lastEnvStatus = status;
        IsWindows64Bit = status.IsWindows64Bit;
        IsSystemVersionSupported = status.IsSystemVersionSupported;
        if (!string.IsNullOrWhiteSpace(status.SystemVersionDisplay))
            SystemVersionDisplay = status.SystemVersionDisplay;
        IsAdministrator = status.IsAdministrator;
        IsChildSessionsEnabled = status.IsChildSessionsEnabled;
        IsRdpHardwareGpuEnabled = status.IsRdpHardwareGpuEnabled;
        TermServiceStatus = status.TermServiceStatus;
        IsTermServiceRunning = status.IsTermServiceRunning;
        ScheduleServiceStatus = status.ScheduleServiceStatus;
        IsScheduleServiceRunning = status.IsScheduleServiceRunning;
        ActiveSessionDisplay = status.ActiveChildSessionId.HasValue
            ? Loc.Format("Child_SessionIdFmt", status.ActiveChildSessionId.Value)
            : Loc.Get("Common_None");
        IsAgentConnected = status.IsAgentConnected;
        IsEnvironmentReady = status.IsReady;

        Diagnostics.Clear();
        foreach (var msg in status.DiagnosticMessages)
        {
            Diagnostics.Add(msg);
        }

        StatusMessage = !status.IsSystemVersionSupported
            ? Loc.Format("Child_UnsupportedAlertMessage", status.SystemVersionDisplay)
            : status.IsReady
                ? Loc.Get("Child_EnvReady")
                : Loc.Get("Child_EnvNotReady");
    }

    [RelayCommand]
    private async Task CheckEnvironmentAsync()
    {
        if (CheckEnvironmentHandler is not null)
        {
            await CheckEnvironmentHandler();
        }
    }

    [RelayCommand]
    private async Task RepairEnvironmentAsync()
    {
        if (RepairEnvironmentHandler is not null)
        {
            await RepairEnvironmentHandler();
        }
    }

    [RelayCommand]
    private async Task ConnectAsync()
    {
        if (ConnectHandler is not null)
        {
            await ConnectHandler();
        }
    }

    [RelayCommand]
    private async Task DisconnectAsync()
    {
        if (DisconnectHandler is not null)
        {
            await DisconnectHandler();
        }
    }

    [RelayCommand]
    private async Task LogoffOtherSessionsAsync()
    {
        if (LogoffOtherSessionsHandler is not null)
        {
            await LogoffOtherSessionsHandler();
        }
    }

    [RelayCommand]
    private async Task RestoreBlankPasswordRestrictionAsync()
    {
        if (RestoreBlankPasswordRestrictionHandler is not null)
        {
            await RestoreBlankPasswordRestrictionHandler();
        }
    }

    [RelayCommand]
    private void TogglePreview()
    {
        IsPreviewVisible = !IsPreviewVisible;
        SetPreviewVisibilityHandler?.Invoke(IsPreviewVisible);
    }

    [RelayCommand]
    private void ShowPreview()
    {
        IsPreviewVisible = true;
        SetPreviewVisibilityHandler?.Invoke(true);
    }

    [RelayCommand]
    private void HidePreview()
    {
        IsPreviewVisible = false;
        SetPreviewVisibilityHandler?.Invoke(false);
    }
}
