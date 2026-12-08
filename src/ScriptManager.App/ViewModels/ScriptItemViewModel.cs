using System.Collections.ObjectModel;
using Avalonia.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.App.Services;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.App.ViewModels;

/// <summary>
/// An entry of a project's queue dropdown: not in the queue, start the project normally (Task null),
/// or run one ok-script one-time task.
/// </summary>
public sealed record QueueTaskOption(bool InQueue, OkScriptTask? Task, string Label)
{
    public static QueueTaskOption CreateNotQueued() => new(false, null, Loc.Get("Scripts_QueueNotQueued"));
    public static QueueTaskOption CreateRunProject() => new(true, null, Loc.Get("Scripts_QueueRunProject"));

    /// <summary>Value saved in <see cref="InstalledScriptState.QueueTask"/>.</summary>
    public string? StateValue => !InQueue ? null : Task?.ClassName ?? string.Empty;

    public override string ToString() => Label;
}

/// <summary>An entry of the queue resolution dropdown; Resolution null = do not resize.</summary>
public sealed record ResolutionOption(GameResolution? Resolution, string Label)
{
    public static ResolutionOption CreateNoResize() => new(null, Loc.Get("Scripts_NoResize"));

    public static ResolutionOption For(GameResolution resolution) => new(resolution, resolution.ToString());

    public override string ToString() => Label;
}

public sealed record SessionModeOption(ExecutionSessionMode Mode, string Label)
{
    public override string ToString() => Label;
}

public sealed partial class EmulatorTargetOptionViewModel : ViewModelBase
{
    public EmulatorTargetOptionViewModel(EmulatorInstanceInfo info, bool isSelected)
    {
        Info = info;
        _isSelected = isSelected;
    }

    public EmulatorInstanceInfo Info { get; private set; }
    public string InstanceKey => Info.InstanceKey;
    public string DisplayName => $"{Info.BrandName} #{Info.Index}（{Info.Name}）";
    public string ShortName => $"{Info.BrandName} #{Info.Index}";
    public string AdbAddress => Info.AdbAddress;

    public string StatusText => Info.Status switch
    {
        EmulatorInstanceStatus.Online => Loc.Get("Emulator_StatusOnline"),
        EmulatorInstanceStatus.Starting => Loc.Get("Emulator_StatusStartingShort"),
        EmulatorInstanceStatus.Stopping => Loc.Get("Emulator_StatusStoppingShort"),
        EmulatorInstanceStatus.Offline => Loc.Get("Emulator_StatusOffline"),
        EmulatorInstanceStatus.Error => Loc.Get("Emulator_StatusError"),
        _ => Loc.Get("Common_Unknown")
    };

    [ObservableProperty]
    private bool _isSelected;

    public void UpdateInfo(EmulatorInstanceInfo info)
    {
        Info = info;
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(ShortName));
        OnPropertyChanged(nameof(AdbAddress));
        OnPropertyChanged(nameof(StatusText));
    }

    public void RefreshLocalization()
    {
        OnPropertyChanged(nameof(StatusText));
    }
}

public partial class ScriptItemViewModel : ViewModelBase
{
    public ScriptManifest Manifest { get; }
    private readonly AppPaths _paths;
    private readonly bool _isChildSessionSupportedBySystem;
    private SessionModeOption _mainDesktopOption;
    private SessionModeOption _childSessionOption;

    private GameResolution? _childSessionMaxResolution;

    public ScriptItemViewModel(
        ScriptManifest manifest,
        InstalledScriptState? state,
        AppPaths paths,
        bool isChildSessionSupportedBySystem = true,
        GameResolution? childSessionMaxResolution = null)
    {
        Manifest = manifest;
        _paths = paths;
        _isChildSessionSupportedBySystem = isChildSessionSupportedBySystem;
        _childSessionMaxResolution = childSessionMaxResolution;

        var supportsChildSession = manifest.SupportsDesktop && manifest.SupportsChildSession && _isChildSessionSupportedBySystem;
        InstalledVersion = state?.InstalledVersion;
        var initialMode = state?.PreferredSessionMode is { } preferred &&
                          (preferred == ExecutionSessionMode.MainDesktop || supportsChildSession)
            ? preferred
            : manifest.DefaultSessionMode;

        _mainDesktopOption = new SessionModeOption(ExecutionSessionMode.MainDesktop, Loc.Get("Common_MainDesktop"));
        _childSessionOption = new SessionModeOption(ExecutionSessionMode.ChildSession, Loc.Get("Common_ChildSession"));
        _availableSessionModes = supportsChildSession
            ? new[] { _mainDesktopOption, _childSessionOption }
            : new[] { _mainDesktopOption };

        _selectedSessionModeOption = initialMode == ExecutionSessionMode.ChildSession && supportsChildSession
            ? _childSessionOption
            : _mainDesktopOption;

        _desktopTargetEnabled = manifest.SupportsDesktop && (state?.DesktopTargetEnabled ?? manifest.DesktopTargetEnabledByDefault);
        _savedEmulatorInstanceKeys = state?.SelectedEmulatorInstanceKeys?
            .Where(k => !string.IsNullOrWhiteSpace(k))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList() ?? new List<string>();

        _savedQueueTask = state?.QueueTask;
        LoadQueueTimeoutFromState(state);
        _lastReportPath = state?.LastReportPath is { } report && File.Exists(report) ? report : null;

        GameResolution? savedResize = null;
        if (GameResolution.TryParse(state?.QueueResize, out var parsed) && parsed is not null)
        {
            savedResize = parsed;
        }
        var initialCap = EffectiveResolutionCap;
        savedResize = GameResolution.ClampToMax(savedResize, initialCap);
        _resolutionOptions = BuildResolutionOptions(savedResize, initialCap);
        _selectedResolutionOption = _resolutionOptions.First(o => o.Resolution == savedResize);
        _queueTaskOptions = new[] { QueueTaskOption.CreateNotQueued() };
        _selectedQueueTaskOption = _queueTaskOptions[0];
        _statusMessage = Loc.Get("Common_Ready");

        RefreshInstallStatus();
    }

    private GameResolution? EffectiveResolutionCap =>
        SelectedSessionMode == ExecutionSessionMode.ChildSession ? _childSessionMaxResolution : null;

    private static IReadOnlyList<ResolutionOption> BuildResolutionOptions(GameResolution? extra, GameResolution? maxResolution)
    {
        var presets = GameResolution.PresetsWithin(maxResolution);
        var options = new List<ResolutionOption> { ResolutionOption.CreateNoResize() };
        options.AddRange(presets.Select(ResolutionOption.For));
        if (extra is not null
            && (maxResolution is null || extra.FitsWithin(maxResolution))
            && !presets.Contains(extra))
        {
            options.Add(ResolutionOption.For(extra));
        }
        return options;
    }

    public void UpdateChildSessionMaxResolution(GameResolution? maxResolution)
    {
        if (Equals(_childSessionMaxResolution, maxResolution))
            return;
        _childSessionMaxResolution = maxResolution;
        RefreshResolutionOptions();
    }

    private void RefreshResolutionOptions()
    {
        var cap = EffectiveResolutionCap;
        var previous = _selectedResolutionOption.Resolution;
        var clamped = GameResolution.ClampToMax(previous, cap);
        var selectionChanged = !Equals(previous, clamped);

        var wasRefreshing = IsRefreshingQueueOptions;
        if (!selectionChanged)
            IsRefreshingQueueOptions = true;
        try
        {
            ResolutionOptions = BuildResolutionOptions(clamped, cap);
            SelectedResolutionOption = ResolutionOptions.First(o => o.Resolution == clamped);
        }
        finally
        {
            IsRefreshingQueueOptions = wasRefreshing;
        }
    }

    public void RefreshLocalization()
    {
        IsRefreshingQueueOptions = true;
        try
        {
            var currentMode = SelectedSessionMode;
            _mainDesktopOption = new SessionModeOption(ExecutionSessionMode.MainDesktop, Loc.Get("Common_MainDesktop"));
            _childSessionOption = new SessionModeOption(ExecutionSessionMode.ChildSession, Loc.Get("Common_ChildSession"));
            AvailableSessionModes = SupportsChildSession
                ? new[] { _mainDesktopOption, _childSessionOption }
                : new[] { _mainDesktopOption };
            SelectedSessionModeOption = currentMode == ExecutionSessionMode.ChildSession && SupportsChildSession
                ? _childSessionOption
                : _mainDesktopOption;

            var cap = EffectiveResolutionCap;
            var currentResize = GameResolution.ClampToMax(_selectedResolutionOption.Resolution, cap);
            ResolutionOptions = BuildResolutionOptions(currentResize, cap);
            SelectedResolutionOption = ResolutionOptions.First(o => o.Resolution == currentResize);

            if (HasOneTimeTasks)
            {
                var options = OneTimeTasks.Select(t => new QueueTaskOption(true, t, t.ClassName)).ToList();
                QueueTaskOptions = options;
                SelectedQueueTaskOption = _savedQueueTask is null
                    ? QueueTaskOption.CreateNotQueued()
                    : options.FirstOrDefault(o => o.StateValue == _savedQueueTask) ?? QueueTaskOption.CreateNotQueued();
            }
            else
            {
                QueueTaskOptions = Array.Empty<QueueTaskOption>();
                SelectedQueueTaskOption = _savedQueueTask is null
                    ? QueueTaskOption.CreateNotQueued()
                    : QueueTaskOption.CreateRunProject();
            }
        }
        finally
        {
            IsRefreshingQueueOptions = false;
        }

        foreach (var emu in EmulatorTargetOptions)
        {
            emu.RefreshLocalization();
        }

        OnPropertyChanged(nameof(Name));
        OnPropertyChanged(nameof(Description));
        OnPropertyChanged(nameof(TitleVersion));
        OnPropertyChanged(nameof(SourceSummary));
        OnPropertyChanged(nameof(RemoveButtonText));
        OnPropertyChanged(nameof(RemoveButtonTooltip));
        OnPropertyChanged(nameof(VersionDisplay));
        OnPropertyChanged(nameof(InstallButtonText));
        OnPropertyChanged(nameof(RunAloneTooltip));
        OnPropertyChanged(nameof(StatusBadgeText));
        OnPropertyChanged(nameof(QueueBadgeText));
        OnPropertyChanged(nameof(TargetSummaryText));
        OnPropertyChanged(nameof(TargetSequenceText));
        OnPropertyChanged(nameof(QueueTimeoutTooltip));
        if (RunState == ScriptRunState.Idle && QueueStatus is null)
        {
            StatusMessage = Loc.Get("Common_Ready");
        }
    }

    public string Id => Manifest.Id;
    public string Name => Manifest.GetLocalizedName();
    public Bitmap? Icon => ProjectIcons.Load(Manifest.IconPath);
    public bool HasIcon => Icon is not null;

    /// <summary>Stand-in for a missing icon: the first letter of the project's name.</summary>
    public string IconInitial => string.IsNullOrWhiteSpace(Name) ? "?" : char.ToUpperInvariant(Name.Trim()[0]).ToString();

    /// <summary>Version shown after the title: the installed one, with the newer release when there is one.</summary>
    public string TitleVersion => !IsInstalled
        ? string.Empty
        : HasUpdate && LatestRelease is not null
            ? $"{InstalledVersion ?? Loc.Get("Scripts_LocalLabel")} → {LatestRelease.TagName}"
            : InstalledVersion ?? string.Empty;
    /// <summary>The project's page (its GitHub repository), when the manifest names one.</summary>
    public string? HomepageUrl => Uri.TryCreate(Manifest.HomepageUrl, UriKind.Absolute, out var uri) &&
                                  uri.Scheme == Uri.UriSchemeHttps
        ? uri.AbsoluteUri
        : null;
    public bool HasHomepage => HomepageUrl is not null;

    [RelayCommand]
    private void OpenHomepage()
    {
        if (HomepageUrl is { } url)
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true });
    }

    public string Description => Manifest.GetLocalizedDescription();
    public string Category => Manifest.Category;
    public string SourceSummary => IsCustom
        ? Loc.Format("Custom_SourceSummary", ExecutablePath)
        : IsLocal
        ? $"{Loc.Get("Scripts_LocalLabel")}: {InstallDirectory}"
        : UsesGit
            ? $"Git Clone: {InstallDirectory}"
            : DescribeSource(Manifest.Source);

    public static string DescribeSource(DownloadSource source) => source.Type switch
    {
        DownloadSourceType.MirrorChyan => Loc.Format("Source_Describe_MirrorChyan", source.ResourceId),
        DownloadSourceType.Local => Loc.Get("Source_Describe_Local"),
        DownloadSourceType.GitCheckout => Loc.Get("Source_Describe_GitCheckout"),
        DownloadSourceType.GitHubRelease => Loc.Format("Source_Describe_GitHub", source.Repo),
        _ => Loc.Format("Source_Describe_DirectUrl", source.DirectUrl)
    };
    public bool RequiresAdmin => Manifest.RequiresAdmin;
    public bool UsesMirrorChyan => Manifest.Source.Type == DownloadSourceType.MirrorChyan;
    public bool IsLocal => Manifest.Source.Type == DownloadSourceType.Local;
    public bool UsesGit => Manifest.Source.Type == DownloadSourceType.GitCheckout;
    /// <summary>A script the user added from their own file: never downloaded, edited from its card.</summary>
    public bool IsCustom => Manifest.Source.Type == DownloadSourceType.Custom;
    public string RemoveButtonText => Loc.Get(IsCustom ? "Custom_Remove" : "Scripts_Uninstall");
    public string RemoveButtonTooltip => Loc.Get(IsCustom ? "Custom_RemoveTooltip" : "Scripts_UninstallTooltip");
    public bool CanDownload => !IsCustom && (!IsLocal || Manifest.GetDownloadSources().Any(s => s.Type is not (DownloadSourceType.Local or DownloadSourceType.GitCheckout or DownloadSourceType.Custom)));
    public bool SupportsDesktop => Manifest.SupportsDesktop;
    public bool SupportsChildSession => Manifest.SupportsDesktop && Manifest.SupportsChildSession && _isChildSessionSupportedBySystem;
    public bool SupportsEmulator => Manifest.SupportsEmulator;
    public bool ShowDesktopOnlySessionPicker => IsInQueue && SupportsDesktop && !SupportsEmulator;
    public bool ShowTargetSelector => IsInQueue && SupportsEmulator;
    public string InstallDirectory => _paths.ResolveInstallDirectory(Manifest);
    public string ExecutablePath => _paths.ResolveExecutablePath(Manifest);

    [ObservableProperty]
    private IReadOnlyList<SessionModeOption> _availableSessionModes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedSessionMode))]
    [NotifyPropertyChangedFor(nameof(IsMainDesktopSelected))]
    [NotifyPropertyChangedFor(nameof(IsChildSessionSelected))]
    [NotifyPropertyChangedFor(nameof(TargetSummaryText))]
    [NotifyPropertyChangedFor(nameof(TargetSequenceText))]
    private SessionModeOption _selectedSessionModeOption;

    partial void OnSelectedSessionModeOptionChanged(SessionModeOption value)
    {
        if (_resolutionOptions is not null)
            RefreshResolutionOptions();
    }

    public ExecutionSessionMode SelectedSessionMode => SelectedSessionModeOption.Mode;

    private bool _desktopTargetEnabled;
    private readonly List<string> _savedEmulatorInstanceKeys;
    private bool _isUpdatingTargets;

    /// <summary>Raised whenever desktop target or emulator instance selection changes due to user action.</summary>
    public event Action? TargetSelectionChanged;

    public bool DesktopTargetEnabled => SupportsDesktop && (!SupportsEmulator || _desktopTargetEnabled);

    public bool IsMainDesktopSelected
    {
        get => DesktopTargetEnabled && SelectedSessionMode == ExecutionSessionMode.MainDesktop;
        set
        {
            if (!SupportsDesktop) return;
            if (value)
            {
                SetDesktopTarget(enabled: true, ExecutionSessionMode.MainDesktop);
            }
            else if (SupportsEmulator && SelectedSessionMode == ExecutionSessionMode.MainDesktop && _desktopTargetEnabled)
            {
                SetDesktopTarget(enabled: false, SelectedSessionMode);
            }
        }
    }

    public bool IsChildSessionSelected
    {
        get => DesktopTargetEnabled && SupportsChildSession && SelectedSessionMode == ExecutionSessionMode.ChildSession;
        set
        {
            if (!SupportsChildSession) return;
            if (value)
            {
                SetDesktopTarget(enabled: true, ExecutionSessionMode.ChildSession);
            }
            else if (SupportsEmulator && SelectedSessionMode == ExecutionSessionMode.ChildSession && _desktopTargetEnabled)
            {
                SetDesktopTarget(enabled: false, SelectedSessionMode);
            }
        }
    }

    private void SetDesktopTarget(bool enabled, ExecutionSessionMode mode)
    {
        var changed = _desktopTargetEnabled != enabled || SelectedSessionMode != mode;
        if (!changed) return;

        _isUpdatingTargets = true;
        try
        {
            _desktopTargetEnabled = enabled;
            SelectedSessionModeOption = mode == ExecutionSessionMode.ChildSession && SupportsChildSession
                ? _childSessionOption
                : _mainDesktopOption;
            NotifyTargetPropertiesChanged();
        }
        finally
        {
            _isUpdatingTargets = false;
        }

        TargetSelectionChanged?.Invoke();
    }

    public ObservableCollection<EmulatorTargetOptionViewModel> EmulatorTargetOptions { get; } = new();

    public bool HasNoEmulatorOptions => EmulatorTargetOptions.Count == 0;

    public Func<Task>? RefreshEmulatorsHandler { get; set; }

    [RelayCommand]
    private async Task RefreshEmulatorsAsync()
    {
        if (RefreshEmulatorsHandler is not null)
        {
            await RefreshEmulatorsHandler();
        }
    }

    public IReadOnlyList<string> SelectedEmulatorInstanceKeys => _savedEmulatorInstanceKeys;

    public string TargetSummaryText
    {
        get
        {
            var targets = ResolveExecutionTargets();
            if (targets.Count == 0)
                return Loc.Get("Scripts_TargetSelect");

            var hasDesktop = targets.Any(t => t.Kind == ExecutionTargetKind.Desktop);
            var emulators = targets.Where(t => t.Kind == ExecutionTargetKind.Emulator).ToList();

            if (hasDesktop && emulators.Count == 0)
                return FormatSessionMode(SelectedSessionMode);

            if (!hasDesktop && emulators.Count == 1)
                return emulators[0].ShortDisplayName;

            if (!hasDesktop)
                return Loc.Format("Scripts_TargetEmulatorsCount", emulators.Count);

            return Loc.Format("Scripts_TargetDesktopAndEmulators", FormatSessionMode(SelectedSessionMode), emulators.Count);
        }
    }

    public string TargetSequenceText
    {
        get
        {
            var targets = ResolveExecutionTargets();
            if (targets.Count == 0)
                return Loc.Get("Scripts_TargetNone");

            return Loc.Format("Scripts_TargetOrder", string.Join(" → ", targets.Select(t => t.ShortDisplayName)));
        }
    }

    public IReadOnlyList<ExecutionTarget> ResolveExecutionTargets()
    {
        var list = new List<ExecutionTarget>();
        if (DesktopTargetEnabled)
        {
            list.Add(ExecutionTarget.Desktop(SelectedSessionMode));
        }

        if (SupportsEmulator)
        {
            foreach (var opt in EmulatorTargetOptions)
            {
                if (opt.IsSelected)
                    list.Add(ExecutionTarget.Emulator(opt.Info));
            }
        }

        return list;
    }

    public void SyncEmulatorInstances(IReadOnlyList<EmulatorInstanceInfo> instances)
    {
        if (!SupportsEmulator) return;

        _isUpdatingTargets = true;
        try
        {
            var selectedSet = new HashSet<string>(_savedEmulatorInstanceKeys, StringComparer.OrdinalIgnoreCase);
            var existingByKey = EmulatorTargetOptions.ToDictionary(o => o.InstanceKey, StringComparer.OrdinalIgnoreCase);
            var incomingKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var info in instances)
            {
                incomingKeys.Add(info.InstanceKey);
                if (existingByKey.TryGetValue(info.InstanceKey, out var existing))
                {
                    existing.UpdateInfo(info);
                    existing.IsSelected = selectedSet.Contains(info.InstanceKey);
                }
                else
                {
                    var option = new EmulatorTargetOptionViewModel(info, selectedSet.Contains(info.InstanceKey));
                    option.PropertyChanged += (_, e) =>
                    {
                        if (e.PropertyName == nameof(EmulatorTargetOptionViewModel.IsSelected) && !_isUpdatingTargets)
                        {
                            OnEmulatorOptionToggled(option);
                        }
                    };
                    EmulatorTargetOptions.Add(option);
                }
            }

            for (var i = EmulatorTargetOptions.Count - 1; i >= 0; i--)
            {
                if (!incomingKeys.Contains(EmulatorTargetOptions[i].InstanceKey))
                {
                    EmulatorTargetOptions.RemoveAt(i);
                }
            }

            OnPropertyChanged(nameof(HasNoEmulatorOptions));
            NotifyTargetPropertiesChanged();
        }
        finally
        {
            _isUpdatingTargets = false;
        }
    }

    private void OnEmulatorOptionToggled(EmulatorTargetOptionViewModel option)
    {
        if (option.IsSelected)
        {
            if (!_savedEmulatorInstanceKeys.Contains(option.InstanceKey, StringComparer.OrdinalIgnoreCase))
                _savedEmulatorInstanceKeys.Add(option.InstanceKey);
        }
        else
        {
            _savedEmulatorInstanceKeys.RemoveAll(k => string.Equals(k, option.InstanceKey, StringComparison.OrdinalIgnoreCase));
        }

        NotifyTargetPropertiesChanged();
        TargetSelectionChanged?.Invoke();
    }

    private void NotifyTargetPropertiesChanged()
    {
        OnPropertyChanged(nameof(DesktopTargetEnabled));
        OnPropertyChanged(nameof(IsMainDesktopSelected));
        OnPropertyChanged(nameof(IsChildSessionSelected));
        OnPropertyChanged(nameof(TargetSummaryText));
        OnPropertyChanged(nameof(TargetSequenceText));
        OnPropertyChanged(nameof(QueueTimeoutTooltip));
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionDisplay))]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    [NotifyPropertyChangedFor(nameof(InstallButtonText))]
    [NotifyPropertyChangedFor(nameof(ShowInstallButton))]
    [NotifyPropertyChangedFor(nameof(TitleVersion))]
    private string? _installedVersion;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(VersionDisplay))]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    [NotifyPropertyChangedFor(nameof(InstallButtonText))]
    [NotifyPropertyChangedFor(nameof(ShowInstallButton))]
    [NotifyPropertyChangedFor(nameof(TitleVersion))]
    private ReleaseInfo? _latestRelease;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(InstallButtonText))]
    [NotifyPropertyChangedFor(nameof(StatusBadgeText))]
    [NotifyPropertyChangedFor(nameof(VersionDisplay))]
    [NotifyPropertyChangedFor(nameof(ShowInstallButton))]
    [NotifyPropertyChangedFor(nameof(ShowStatusBadge))]
    [NotifyPropertyChangedFor(nameof(TitleVersion))]
    private bool _isInstalled;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsBusy))]
    [NotifyPropertyChangedFor(nameof(IsRunning))]
    [NotifyPropertyChangedFor(nameof(IsQueueWaiting))]
    [NotifyPropertyChangedFor(nameof(IsQueueCancelled))]
    [NotifyPropertyChangedFor(nameof(IsQueueCompleted))]
    [NotifyPropertyChangedFor(nameof(IsCardError))]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(CanStop))]
    [NotifyPropertyChangedFor(nameof(CanRemove))]
    [NotifyPropertyChangedFor(nameof(StatusBadgeText))]
    [NotifyPropertyChangedFor(nameof(ShowStatusBadge))]
    private ScriptRunState _runState = ScriptRunState.Idle;

    [ObservableProperty]
    private double _progressPercent;

    /// <summary>report.html of the latest run; null until a run wrote one.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasReport))]
    [NotifyPropertyChangedFor(nameof(ReportTooltip))]
    private string? _lastReportPath;

    public bool HasReport => LastReportPath is not null;

    public string ReportTooltip => Loc.Get(HasReport ? "Scripts_RunReportTooltip" : "Scripts_NoReportYet");

    [ObservableProperty]
    private string _statusMessage;

    public bool IsBusy => RunState is ScriptRunState.CheckingUpdate or ScriptRunState.Installing
        or ScriptRunState.Stopping or ScriptRunState.Uninstalling;
    public bool IsRunning => RunState == ScriptRunState.Running;
    public bool CanStart => IsInstalled && RunState is ScriptRunState.Idle or ScriptRunState.Error;
    public bool CanStop => RunState == ScriptRunState.Running;
    public bool CanRemove => !IsBusy && !IsRunning;

    public bool HasUpdate =>
        LatestRelease is not null &&
        (!IsInstalled || AppUpdateService.IsUpdateAvailable(InstalledVersion, LatestRelease.Version));

    public string VersionDisplay
    {
        get
        {
            var local = IsInstalled ? (InstalledVersion ?? Loc.Get("Scripts_InstalledLocal")) : Loc.Get("Scripts_BadgeNotInstalled");
            return LatestRelease is null
                ? local
                : Loc.Format("Scripts_LatestVersionFmt", local, LatestRelease.TagName);
        }
    }

    public string InstallButtonText => !IsInstalled
        ? Loc.Get("Scripts_InstallBtn")
        : HasUpdate ? Loc.Get("Scripts_UpdateBtn") : Loc.Get("Scripts_ReinstallBtn");

    public string RunAloneTooltip => Loc.Format("Scripts_RunAloneTip", Name);

    /// <summary>The install button only when there is something to do: install or update (not reinstall).</summary>
    public bool ShowInstallButton => CanDownload && (!IsInstalled || HasUpdate);

    /// <summary>The status badge is hidden in the plain installed-and-idle state.</summary>
    public bool ShowStatusBadge => !(IsInstalled && RunState == ScriptRunState.Idle);

    /// <summary>True while the card is being dragged to a new position.</summary>
    [ObservableProperty]
    private bool _isDragging;

    public string StatusBadgeText => RunState switch
    {
        ScriptRunState.Running => Loc.Get("Scripts_BadgeRunning"),
        ScriptRunState.Installing => Loc.Get("Scripts_BadgeInstalling"),
        ScriptRunState.CheckingUpdate => Loc.Get("Scripts_BadgeChecking"),
        ScriptRunState.Stopping => Loc.Get("Scripts_BadgeStopping"),
        ScriptRunState.Uninstalling => Loc.Get("Scripts_BadgeUninstalling"),
        ScriptRunState.Error => Loc.Get("Scripts_BadgeError"),
        _ => IsInstalled ? Loc.Get("Scripts_BadgeInstalled") : Loc.Get("Scripts_BadgeNotInstalled")
    };

    public void RefreshInstallStatus()
    {
        IsInstalled = File.Exists(ExecutablePath);
        RefreshOneTimeTasks();
    }

    /// <summary>One-time tasks from the ok-script project's config.py; empty for other projects.</summary>
    public IReadOnlyList<OkScriptTask> OneTimeTasks { get; private set; } = Array.Empty<OkScriptTask>();

    public bool HasOneTimeTasks => OneTimeTasks.Count > 0;

    // ---- Queue: what the queue runs for this project, chosen in the card's dropdowns ----

    /// <summary>Saved choice (see <see cref="InstalledScriptState.QueueTask"/>), kept while its task is not listed yet.</summary>
    private string? _savedQueueTask;

    /// <summary>Remembers the last chosen one-time task when toggling the project out of the queue.</summary>
    private string? _lastSelectedTaskName;

    /// <summary>True while the dropdown options are rebuilt, so the rebuild is not saved as a user choice.</summary>
    public bool IsRefreshingQueueOptions { get; private set; }

    [ObservableProperty]
    private IReadOnlyList<QueueTaskOption> _queueTaskOptions;

    private QueueTaskOption _selectedQueueTaskOption;

    /// <summary>The queue task choice. Null writes (the ComboBox clearing while its list changes or hides) are ignored.</summary>
    public QueueTaskOption? SelectedQueueTaskOption
    {
        get => _selectedQueueTaskOption;
        set
        {
            if (value is null || Equals(value, _selectedQueueTaskOption)) return;
            // Record the choice before PropertyChanged fires: its handler saves the state.
            if (!IsRefreshingQueueOptions)
            {
                _savedQueueTask = value.StateValue;
                if (value.Task is { } task)
                    _lastSelectedTaskName = task.ClassName;
                if (!IsRunning)
                    QueueStatus = null;
            }
            SetProperty(ref _selectedQueueTaskOption, value);
            OnPropertyChanged(nameof(IsInQueue));
            OnPropertyChanged(nameof(IsNotInQueue));
            OnPropertyChanged(nameof(IsQueueEnabled));
            OnPropertyChanged(nameof(ShowTaskPicker));
            OnPropertyChanged(nameof(ShowResolution));
            OnPropertyChanged(nameof(ShowDesktopOnlySessionPicker));
            OnPropertyChanged(nameof(ShowTargetSelector));
            OnPropertyChanged(nameof(IsQueueWaiting));
            OnPropertyChanged(nameof(IsQueueCancelled));
            OnPropertyChanged(nameof(IsQueueCompleted));
            OnPropertyChanged(nameof(IsCardError));
            OnPropertyChanged(nameof(QueueBadgeText));
        }
    }

    public bool IsQueueEnabled
    {
        get => IsInQueue;
        set
        {
            if (value == IsInQueue) return;
            if (value)
            {
                if (HasOneTimeTasks)
                {
                    var target = QueueTaskOptions.FirstOrDefault(o =>
                                     !string.IsNullOrEmpty(_lastSelectedTaskName) &&
                                     string.Equals(o.Task?.ClassName, _lastSelectedTaskName, StringComparison.OrdinalIgnoreCase))
                                 ?? QueueTaskOptions.FirstOrDefault();
                    if (target is not null)
                        SelectedQueueTaskOption = target;
                }
                else
                {
                    SelectedQueueTaskOption = QueueTaskOption.CreateRunProject();
                }
            }
            else
            {
                if (QueueTask is { } currentTask)
                    _lastSelectedTaskName = currentTask.ClassName;
                SelectedQueueTaskOption = QueueTaskOption.CreateNotQueued();
            }
        }
    }

    public bool ShowTaskPicker => IsInQueue && HasOneTimeTasks;

    // ---- Queue: per-project run timeout, typed as free-form minutes ----

    private int? _queueTimeoutMinutes;

    /// <summary>Raw user input; empty = no limit. Invalid input is shown but never saved or applied.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsQueueTimeoutInvalid))]
    [NotifyPropertyChangedFor(nameof(QueueTimeoutTooltip))]
    private string _queueTimeoutInput = string.Empty;

    partial void OnQueueTimeoutInputChanged(string value)
    {
        if (QueueTimeout.TryParseMinutes(value, out var minutes, out _) && _queueTimeoutMinutes != minutes)
        {
            _queueTimeoutMinutes = minutes;
            OnPropertyChanged(nameof(QueueTimeoutStateValue));
            OnPropertyChanged(nameof(QueueTimeoutMinutes));
        }
    }

    public bool IsQueueTimeoutInvalid => !QueueTimeout.TryParseMinutes(QueueTimeoutInput, out _, out _);

    /// <summary>Shows the reason when invalid; otherwise the field hint.</summary>
    public string QueueTimeoutTooltip
        => IsQueueTimeoutInvalid ? Loc.Get("Scripts_QueueTimeoutInvalid") : Loc.Get("Scripts_QueueTimeoutTooltip");

    /// <summary>Last valid value for <see cref="InstalledScriptState.QueueTimeoutMinutes"/>; null = no limit.</summary>
    public int? QueueTimeoutStateValue => _queueTimeoutMinutes;

    /// <summary>The validated timeout in effect for queue runs; null = no limit.</summary>
    public int? QueueTimeoutMinutes => _queueTimeoutMinutes;

    /// <summary>Initializes the timeout input from persisted state without triggering a save.</summary>
    public void LoadQueueTimeoutFromState(InstalledScriptState? state)
    {
        var wasRefreshing = IsRefreshingQueueOptions;
        IsRefreshingQueueOptions = true;
        try
        {
            var saved = state?.QueueTimeoutMinutes;
            _queueTimeoutMinutes = saved is { } m && QueueTimeout.IsValid(m) ? m : null;
            QueueTimeoutInput = _queueTimeoutMinutes is { } valid
                ? valid.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : string.Empty;
        }
        finally
        {
            IsRefreshingQueueOptions = wasRefreshing;
        }
    }


    [ObservableProperty]
    private IReadOnlyList<ResolutionOption> _resolutionOptions;

    private ResolutionOption _selectedResolutionOption;

    public ResolutionOption? SelectedResolutionOption
    {
        get => _selectedResolutionOption;
        set
        {
            if (value is not null) SetProperty(ref _selectedResolutionOption, value);
        }
    }

    public bool IsInQueue => _selectedQueueTaskOption.InQueue;
    public bool IsNotInQueue => !IsInQueue;
    public OkScriptTask? QueueTask => _selectedQueueTaskOption.Task;
    public GameResolution? QueueResize => QueueTask is null ? null : _selectedResolutionOption.Resolution;
    public bool ShowResolution => QueueTask is not null;

    /// <summary>Value saved in <see cref="InstalledScriptState.QueueTask"/>.</summary>
    public string? QueueTaskStateValue => _savedQueueTask;
    public string? QueueResizeStateValue => _selectedResolutionOption.Resolution?.ToString();

    /// <summary>Result of this project in the current/last queue run; null = not run yet.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(QueueBadgeText))]
    [NotifyPropertyChangedFor(nameof(IsQueueWaiting))]
    [NotifyPropertyChangedFor(nameof(IsQueueCancelled))]
    [NotifyPropertyChangedFor(nameof(IsQueueCompleted))]
    [NotifyPropertyChangedFor(nameof(IsCardError))]
    private QueueItemStatus? _queueStatus;

    /// <summary>Failed in the queue or ended in an error state (and not currently running): red indicator.</summary>
    public bool IsCardError => !IsRunning && (QueueStatus == QueueItemStatus.Failed || RunState == ScriptRunState.Error);

    /// <summary>Completed successfully in the queue (and not currently running/errored): green indicator.</summary>
    public bool IsQueueCompleted => !IsRunning && !IsCardError && QueueStatus == QueueItemStatus.Succeeded;

    /// <summary>In the queue and waiting (not running, completed, or errored): blue indicator.</summary>
    public bool IsQueueWaiting => IsInQueue && !IsRunning && !IsCardError && !IsQueueCompleted;

    /// <summary>Stopped by the user in the queue (and not running again): amber badge, not the blue "queued" one.</summary>
    public bool IsQueueCancelled => !IsRunning && QueueStatus == QueueItemStatus.Cancelled;

    /// <summary>
    /// Header shown above this card when it is the first of its group ("In queue · 2" / "Not in queue · 4");
    /// null for the other cards. Set by <see cref="ScriptsViewModel"/> whenever the list or the groups change.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowGroupHeader))]
    private string? _groupHeaderText;

    public bool ShowGroupHeader => GroupHeaderText is not null;

        public string QueueBadgeText => QueueStatus switch
    {
        QueueItemStatus.Running => Loc.Get("Scripts_QueueBadgeRunning"),
        QueueItemStatus.Succeeded => Loc.Get("Scripts_QueueBadgeSucceeded"),
        QueueItemStatus.Failed => Loc.Get("Scripts_QueueBadgeFailed"),
        QueueItemStatus.Cancelled => Loc.Get("Scripts_QueueBadgeCancelled"),
        _ => Loc.Get("Scripts_QueueBadgeQueued")
    };

    public void RefreshOneTimeTasks()
    {
        OneTimeTasks = IsInstalled ? OkScriptTaskService.LoadTasks(InstallDirectory) : Array.Empty<OkScriptTask>();
        OnPropertyChanged(nameof(OneTimeTasks));
        OnPropertyChanged(nameof(HasOneTimeTasks));

        IsRefreshingQueueOptions = true;
        try
        {
            if (HasOneTimeTasks)
            {
                var options = OneTimeTasks.Select(t => new QueueTaskOption(true, t, t.ClassName)).ToList();
                QueueTaskOptions = options;
                var matched = _savedQueueTask is null
                    ? null
                    : options.FirstOrDefault(o => o.StateValue == _savedQueueTask);
                if (matched?.Task is { } matchedTask)
                    _lastSelectedTaskName = matchedTask.ClassName;
                SelectedQueueTaskOption = matched ?? QueueTaskOption.CreateNotQueued();
            }
            else
            {
                QueueTaskOptions = Array.Empty<QueueTaskOption>();
                SelectedQueueTaskOption = _savedQueueTask is null
                    ? QueueTaskOption.CreateNotQueued()
                    : QueueTaskOption.CreateRunProject();
            }
        }
        finally
        {
            IsRefreshingQueueOptions = false;
        }
        OnPropertyChanged(nameof(ShowTaskPicker));
        OnPropertyChanged(nameof(ShowDesktopOnlySessionPicker));
        OnPropertyChanged(nameof(ShowTargetSelector));
        OnPropertyChanged(nameof(IsQueueEnabled));
    }

    public static string NormalizeVersion(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
            return string.Empty;
        return version.Trim().TrimStart('v', 'V');
    }

    public static string FormatSessionMode(ExecutionSessionMode mode) => mode switch
    {
        ExecutionSessionMode.ChildSession => Loc.Get("Common_ChildSession"),
        _ => Loc.Get("Common_MainDesktop")
    };
}
