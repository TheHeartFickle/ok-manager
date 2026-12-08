using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Styling;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ScriptManager.App.Services;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;

namespace ScriptManager.App.ViewModels;

public sealed record ThemeOption(string Key, string Label)
{
    public override string ToString() => Label;
}

public sealed record LanguageOption(string Key, string Label)
{
    public override string ToString() => Label;
}

/// <summary>A logon task the user can keep from starting while a child session logs on.</summary>
public partial class LogonTaskItem : ObservableObject
{
    private readonly Action<LogonTaskItem> _changed;

    public LogonTaskItem(string path, bool isBlocked, Action<LogonTaskItem> changed)
    {
        Path = path;
        _isBlocked = isBlocked;
        _changed = changed;
    }

    public string Path { get; }
    /// <summary>
    /// A short name: the last part of the task path, without a trailing {GUID} or user SID
    /// (the full path is the tooltip).
    /// </summary>
    public string Name => ShortName(Path);

    internal static string ShortName(string path)
    {
        var name = path.TrimEnd('\\');
        name = name[(name.LastIndexOf('\\') + 1)..];
        name = Regex.Replace(name, @"\{[0-9A-Fa-f-]{36}\}$", "");
        name = Regex.Replace(name, @"-S-1-5-[0-9-]+$", "");
        name = name.Trim(' ', '-', '_');
        return name.Length > 0 ? name : path.Trim('\\');
    }

    [ObservableProperty]
    private bool _isBlocked;

    partial void OnIsBlockedChanged(bool value) => _changed(this);
}

/// <summary>Global settings page: language, theme, the MirrorChyan CDK shared by all projects, and app updates.</summary>
public partial class SettingsViewModel : ViewModelBase
{
    private readonly StateStoreService _stateStore;
    private readonly AppState _appState;
    private readonly AppUpdateService _updateService;
    private bool _isRefreshingLocale;

    public SettingsViewModel(StateStoreService stateStore, AppState appState, AppUpdateService updateService)
    {
        _stateStore = stateStore;
        _appState = appState;
        _updateService = updateService;
        _autoCheckAppUpdate = appState.AutoCheckAppUpdate;
        _runReportEnabled = appState.RunReportEnabled;

        _languages = BuildLanguageOptions();
        _themes = BuildThemeOptions();
        _reportIntervals = BuildReportIntervals();
        _stuckMinuteOptions = BuildStuckMinuteOptions();

        _selectedLanguage = FindLanguage(_languages, appState.LanguagePreference);
        _selectedTheme = FindTheme(_themes, appState.ThemePreference);
        _selectedReportInterval = Closest(_reportIntervals, appState.RunReportIntervalSeconds);
        _selectedStuckMinutes = Closest(_stuckMinuteOptions, appState.RunReportStuckMinutes);
        _selectedDailyResetHour = Closest(DailyResetHourOptions, DailyResetSchedule.NormalizeResetHour(appState.DailyResetHour));

        ApplyTheme(_selectedTheme.Key);
        Reload();
    }

    private static IReadOnlyList<LanguageOption> BuildLanguageOptions() => new[]
    {
        new LanguageOption(AppLanguageHelper.SystemPreference, Loc.Get("Settings_LangSystem")),
        new LanguageOption(AppLanguageHelper.ZhHansCode, "简体中文"),
        new LanguageOption(AppLanguageHelper.ZhHantCode, "繁體中文"),
        new LanguageOption(AppLanguageHelper.EnCode, "English")
    };

    private static IReadOnlyList<ThemeOption> BuildThemeOptions() => new[]
    {
        new ThemeOption("Default", Loc.Get("Settings_ThemeSystem")),
        new ThemeOption("Dark", Loc.Get("Settings_ThemeDark")),
        new ThemeOption("Light", Loc.Get("Settings_ThemeLight"))
    };

    private static IReadOnlyList<NumberOption> BuildReportIntervals() => new[] { 5, 10, 15, 30, 60 }
        .Select(s => new NumberOption(s, Loc.Format("Settings_EveryNSeconds", s))).ToArray();

    private static IReadOnlyList<NumberOption> BuildStuckMinuteOptions() => new[] { 2, 3, 5, 10, 15, 30 }
        .Select(m => new NumberOption(m, Loc.Format("Settings_NMinutes", m))).ToArray();

    private static LanguageOption FindLanguage(IReadOnlyList<LanguageOption> options, string? key)
    {
        var normalized = AppLanguageHelper.NormalizePreference(key);
        return options.FirstOrDefault(l => string.Equals(l.Key, normalized, StringComparison.OrdinalIgnoreCase)) ?? options[0];
    }

    private static ThemeOption FindTheme(IReadOnlyList<ThemeOption> options, string? key)
        => options.FirstOrDefault(t => string.Equals(t.Key, key, StringComparison.OrdinalIgnoreCase)) ?? options[0];

    [ObservableProperty]
    private IReadOnlyList<LanguageOption> _languages;

    [ObservableProperty]
    private LanguageOption _selectedLanguage;

    [ObservableProperty]
    private IReadOnlyList<ThemeOption> _themes;

    [ObservableProperty]
    private ThemeOption _selectedTheme;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCdkCommand))]
    private string _cdkInput = string.Empty;

    partial void OnCdkInputChanged(string value) => CdkError = string.Empty;

    [ObservableProperty]
    private string _cdkStatus = string.Empty;

    [ObservableProperty]
    private string _cdkError = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCdkCommand))]
    [NotifyCanExecuteChangedFor(nameof(ClearCdkCommand))]
    private bool _isValidatingCdk;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ClearCdkCommand))]
    private bool _hasCdk;

    /// <summary>Shows a modal error alert (title, message). Set by the view.</summary>
    public Func<string, string, Task>? AlertHandler { get; set; }

    /// <summary>Re-reads saved values (the CDK can also be entered while adding a project).</summary>
    public void Reload()
    {
        CdkInput = _appState.MirrorChyanCdk ?? string.Empty;
        HasCdk = !string.IsNullOrWhiteSpace(_appState.MirrorChyanCdk);
        CdkError = string.Empty;
        CdkStatus = HasCdk ? Loc.Get("Settings_CdkSet") : Loc.Get("Settings_CdkNotSet");
    }

    /// <summary>Refreshes localized dropdown labels and computed strings when the active language changes.</summary>
    public void RefreshLocalization()
    {
        _isRefreshingLocale = true;
        try
        {
            var langKey = _appState.LanguagePreference;
            var themeKey = _appState.ThemePreference;
            var intervalVal = _appState.RunReportIntervalSeconds;
            var stuckVal = _appState.RunReportStuckMinutes;

            Languages = BuildLanguageOptions();
            SelectedLanguage = FindLanguage(Languages, langKey);

            Themes = BuildThemeOptions();
            SelectedTheme = FindTheme(Themes, themeKey);

            ReportIntervals = BuildReportIntervals();
            SelectedReportInterval = Closest(ReportIntervals, intervalVal);

            StuckMinuteOptions = BuildStuckMinuteOptions();
            SelectedStuckMinutes = Closest(StuckMinuteOptions, stuckVal);

            CdkStatus = HasCdk ? Loc.Get("Settings_CdkSet") : Loc.Get("Settings_CdkNotSet");
            OnPropertyChanged(nameof(CurrentVersionText));
            OnPropertyChanged(nameof(UpdateTitle));
            OnPropertyChanged(nameof(UpdateNotes));
        }
        finally
        {
            _isRefreshingLocale = false;
        }
    }

    /// <summary>Syncs all settings from <see cref="AppState"/> after async startup load.</summary>
    public void ApplyLoadedState()
    {
        _isRefreshingLocale = true;
        try
        {
            AutoCheckAppUpdate = _appState.AutoCheckAppUpdate;
            RunReportEnabled = _appState.RunReportEnabled;
            SelectedDailyResetHour = Closest(DailyResetHourOptions, DailyResetSchedule.NormalizeResetHour(_appState.DailyResetHour));
            Loc.SetLanguage(_appState.LanguagePreference);
            ApplyTheme(_appState.ThemePreference);
        }
        finally
        {
            _isRefreshingLocale = false;
        }

        RefreshLocalization();
        Reload();
    }

    async partial void OnSelectedLanguageChanged(LanguageOption value)
    {
        if (value is null || _isRefreshingLocale) return;
        var changed = !string.Equals(_appState.LanguagePreference, value.Key, StringComparison.OrdinalIgnoreCase);
        _appState.LanguagePreference = value.Key;
        Loc.SetLanguage(value.Key);
        if (changed)
        {
            await _stateStore.SaveAsync(_appState);
        }
    }

    async partial void OnSelectedThemeChanged(ThemeOption value)
    {
        if (value is null || _isRefreshingLocale) return;
        ApplyTheme(value.Key);
        if (_appState.ThemePreference == value.Key) return;
        _appState.ThemePreference = value.Key;
        await _stateStore.SaveAsync(_appState);
    }

    private bool CanSaveCdk() => !IsValidatingCdk && !string.IsNullOrWhiteSpace(CdkInput);

    [RelayCommand(CanExecute = nameof(CanSaveCdk))]
    private async Task SaveCdkAsync()
    {
        var cdk = CdkInput.Trim();
        if (string.IsNullOrWhiteSpace(cdk)) return;

        IsValidatingCdk = true;
        CdkError = string.Empty;
        CdkStatus = Loc.Get("Settings_CdkValidating");
        try
        {
            var update = await _updateService.ValidateMirrorChyanCdkAsync(cdk);
            _appState.MirrorChyanCdk = cdk;
            await _stateStore.SaveAsync(_appState);
            HasCdk = true;
            CdkStatus = Loc.Get("Settings_CdkSaved");
            if (update is not null)
            {
                ApplyDiscoveredUpdate(update);
            }
        }
        catch (Exception ex)
        {
            CdkStatus = HasCdk ? Loc.Get("Settings_CdkSet") : Loc.Get("Settings_CdkNotSet");
            CdkError = ex.Message;
            if (AlertHandler is not null)
            {
                await AlertHandler(Loc.Get("Cdk_InvalidAlertTitle"), ex.Message);
            }
        }
        finally
        {
            IsValidatingCdk = false;
        }
    }

    private bool CanClearCdk() => HasCdk && !IsValidatingCdk;

    [RelayCommand(CanExecute = nameof(CanClearCdk))]
    private async Task ClearCdkAsync()
    {
        _appState.MirrorChyanCdk = null;
        await _stateStore.SaveAsync(_appState);
        CdkInput = string.Empty;
        CdkError = string.Empty;
        HasCdk = false;
        CdkStatus = Loc.Get("Settings_CdkCleared");
    }

    [RelayCommand]
    private void OpenMirrorChyanSite()
    {
        Process.Start(new ProcessStartInfo("https://mirrorchyan.com/?source=ok-manager_settings") { UseShellExecute = true });
    }

    // ---------------------------------------------------------------- App updates

    /// <summary>Asks the user to confirm (title, message, confirm button). Set by the view.</summary>
    public Func<string, string, string, Task<bool>>? ConfirmHandler { get; set; }

    /// <summary>True while a project is installing or running, or the queue runs. Set by the main view model.</summary>
    public Func<bool>? IsWorkInProgress { get; set; }

    /// <summary>Raised when a newer version is found (also by the startup check).</summary>
    public event Action<AppUpdateInfo>? UpdateFound;

    public string CurrentVersionText => Loc.Format("Settings_CurrentVersion", AppUpdateService.CurrentVersion);

    [ObservableProperty]
    private bool _autoCheckAppUpdate;

    [ObservableProperty]
    private string _updateStatus = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUpdate))]
    [NotifyPropertyChangedFor(nameof(UpdateTitle))]
    [NotifyPropertyChangedFor(nameof(UpdateNotes))]
    [NotifyCanExecuteChangedFor(nameof(InstallAppUpdateCommand))]
    [NotifyCanExecuteChangedFor(nameof(OpenReleasePageCommand))]
    private AppUpdateInfo? _availableUpdate;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckAppUpdateCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallAppUpdateCommand))]
    private bool _isCheckingUpdate;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CheckAppUpdateCommand))]
    [NotifyCanExecuteChangedFor(nameof(InstallAppUpdateCommand))]
    private bool _isUpdating;

    [ObservableProperty]
    private double _updateProgress;

    public bool HasUpdate => AvailableUpdate is not null;

    public string UpdateTitle => AvailableUpdate is { } u
        ? Loc.Format("Settings_NewVersionFmt", u.TagName) + (u.PublishedAt is { } d ? $" ({d.ToLocalTime():yyyy-MM-dd})" : string.Empty)
        : string.Empty;

    /// <summary>The changelog sections of the new versions, as plain text.</summary>
    public string UpdateNotes => AvailableUpdate is { } u ? FormatNotes(u.Notes) : string.Empty;

    // ---- 子会话登录计划任务 ----

    public ObservableCollection<LogonTaskItem> LogonTasks { get; } = new();

    [ObservableProperty]
    private string _logonTasksStatus = string.Empty;

    /// <summary>Lists the user's logon tasks. Selected tasks stay listed even while disabled or missing.</summary>
    public async Task LoadLogonTasksAsync()
    {
        try
        {
            var tasks = await Task.Run(() => new LogonTaskService().ListUserLogonTasks());
            var blocked = _appState.ChildSessionBlockedTasks;
            var paths = tasks.Where(t => t.Enabled).Select(t => t.Path)
                .Union(blocked, StringComparer.OrdinalIgnoreCase)
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .ToList();

            LogonTasks.Clear();
            foreach (var path in paths)
                LogonTasks.Add(new LogonTaskItem(path, blocked.Contains(path, StringComparer.OrdinalIgnoreCase), OnLogonTaskChanged));
            LogonTasksStatus = paths.Count == 0 ? Loc.Get("Settings_LogonTasksEmpty") : string.Empty;
        }
        catch (Exception ex)
        {
            LogonTasksStatus = Loc.Format("Settings_LogonTasksFailed", ex.Message);
        }
    }

    private async void OnLogonTaskChanged(LogonTaskItem item)
    {
        var blocked = _appState.ChildSessionBlockedTasks
            .Where(p => !string.Equals(p, item.Path, StringComparison.OrdinalIgnoreCase)).ToList();
        if (item.IsBlocked) blocked.Add(item.Path);
        _appState.ChildSessionBlockedTasks = blocked;
        await _stateStore.SaveAsync(_appState);
    }

    // ---- 运行报告 ----

    public sealed record NumberOption(int Value, string Label)
    {
        public override string ToString() => Label;
    }

    [ObservableProperty]
    private IReadOnlyList<NumberOption> _reportIntervals;

    [ObservableProperty]
    private IReadOnlyList<NumberOption> _stuckMinuteOptions;

    public IReadOnlyList<NumberOption> DailyResetHourOptions { get; } = Enumerable.Range(0, 24)
        .Select(h => new NumberOption(h, $"{h:D2}:00")).ToArray();

    /// <summary>Raised when the user changes the daily refresh hour.</summary>
    public event Action<int>? DailyResetHourChanged;

    private static NumberOption Closest(IReadOnlyList<NumberOption> options, int value)
        => options.OrderBy(o => Math.Abs(o.Value - value)).First();

    [ObservableProperty]
    private bool _runReportEnabled;

    [ObservableProperty]
    private NumberOption _selectedReportInterval;

    [ObservableProperty]
    private NumberOption _selectedStuckMinutes;

    [ObservableProperty]
    private NumberOption _selectedDailyResetHour;

    async partial void OnRunReportEnabledChanged(bool value)
    {
        if (_isRefreshingLocale || _appState.RunReportEnabled == value) return;
        _appState.RunReportEnabled = value;
        await _stateStore.SaveAsync(_appState);
    }

    async partial void OnSelectedReportIntervalChanged(NumberOption value)
    {
        if (value is null || _isRefreshingLocale || _appState.RunReportIntervalSeconds == value.Value) return;
        _appState.RunReportIntervalSeconds = value.Value;
        await _stateStore.SaveAsync(_appState);
    }

    async partial void OnSelectedStuckMinutesChanged(NumberOption value)
    {
        if (value is null || _isRefreshingLocale || _appState.RunReportStuckMinutes == value.Value) return;
        _appState.RunReportStuckMinutes = value.Value;
        await _stateStore.SaveAsync(_appState);
    }

    async partial void OnSelectedDailyResetHourChanged(NumberOption value)
    {
        if (value is null || _isRefreshingLocale || _appState.DailyResetHour == value.Value) return;
        _appState.DailyResetHour = value.Value;
        await _stateStore.SaveAsync(_appState);
        DailyResetHourChanged?.Invoke(value.Value);
    }

    async partial void OnAutoCheckAppUpdateChanged(bool value)
    {
        if (_isRefreshingLocale || _appState.AutoCheckAppUpdate == value) return;
        _appState.AutoCheckAppUpdate = value;
        await _stateStore.SaveAsync(_appState);
    }

    /// <summary>Startup check: silent on errors and when up to date.</summary>
    public async Task CheckOnStartupAsync()
    {
        if (!_appState.AutoCheckAppUpdate) return;
        await CheckAsync(silent: true);
    }

    private bool CanCheckAppUpdate() => !IsCheckingUpdate && !IsUpdating;

    [RelayCommand(CanExecute = nameof(CanCheckAppUpdate))]
    private Task CheckAppUpdateAsync() => CheckAsync(silent: false);

    private async Task CheckAsync(bool silent)
    {
        IsCheckingUpdate = true;
        if (!silent) UpdateStatus = Loc.Get("Settings_CheckingUpdate");
        try
        {
            var update = await _updateService.CheckForUpdateAsync();
            if (update is null)
            {
                AvailableUpdate = null;
                if (!silent) UpdateStatus = Loc.Get("Settings_UpToDate");
            }
            else
            {
                ApplyDiscoveredUpdate(update);
            }
        }
        catch (Exception ex)
        {
            if (!silent) UpdateStatus = Loc.Format("Settings_CheckUpdateFailed", ex.Message);
        }
        finally
        {
            IsCheckingUpdate = false;
        }
    }

    /// <summary>Surfaces an update found during a check (including CDK validation).</summary>
    public void ApplyDiscoveredUpdate(AppUpdateInfo update)
    {
        AvailableUpdate = update;
        var sourcePart = string.IsNullOrWhiteSpace(update.SourceLabel) ? string.Empty : $"{update.SourceLabel}, ";
        UpdateStatus = !update.CanApply
            ? Loc.Get("Settings_NoUpdatePackage")
            : Loc.Format("Settings_UpdateFoundFmt", update.TagName, sourcePart, FormatSize(update.DownloadSize));
        UpdateFound?.Invoke(update);
    }

    private bool CanInstallAppUpdate() => AvailableUpdate?.CanApply == true && !IsCheckingUpdate && !IsUpdating;

    private static string FormatSize(long bytes)
        => bytes >= 1024 * 1024 ? $"{bytes / 1048576.0:F1} MB" : $"{Math.Max(1, bytes / 1024)} KB";

    [RelayCommand(CanExecute = nameof(CanInstallAppUpdate))]
    private async Task InstallAppUpdateAsync()
    {
        if (AvailableUpdate is not { } update) return;

        var message = IsWorkInProgress?.Invoke() == true
            ? Loc.Format("Settings_ConfirmUpdateBusy", update.TagName)
            : Loc.Format("Settings_ConfirmUpdateIdle", update.TagName);
        if (ConfirmHandler is not null && !await ConfirmHandler(Loc.Get("Settings_ConfirmUpdateTitle"), message, Loc.Get("Settings_UpdateAndRestart")))
            return;

        IsUpdating = true;
        UpdateProgress = 0;
        try
        {
            var progress = new Progress<InstallProgressReport>(r =>
            {
                UpdateProgress = r.Percentage;
                UpdateStatus = r.TotalBytes > 0
                    ? $"{r.Stage} {FormatSize(r.BytesTransferred)} / {FormatSize(r.TotalBytes)}"
                    : r.Detail ?? r.Stage;
            });
            var payload = await _updateService.DownloadAsync(update, AppContext.BaseDirectory, progress);

            UpdateStatus = Loc.Get("Settings_ReplacingFiles");
            UpdateProgress = 96;
            await Task.Run(() => AppUpdateService.ApplyUpdate(payload, AppContext.BaseDirectory));

            UpdateProgress = 100;
            UpdateStatus = Loc.Get("Settings_UpdateRestarting");
            await Dispatcher.UIThread.InvokeAsync(AppRestart.RestartApp);
        }
        catch (Exception ex)
        {
            UpdateStatus = Loc.Format("Settings_UpdateFailed", ex.Message);
            IsUpdating = false;
        }
    }

    [RelayCommand(CanExecute = nameof(HasUpdate))]
    private void OpenReleasePage()
    {
        var url = AvailableUpdate?.ReleaseUrl ?? $"https://github.com/{AppUpdateService.DefaultRepo}/releases/latest";
        Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
    }

    /// <summary>Changelog markdown to plain text: "## v1.2.3 (date)" headings and "- " bullets.</summary>
    public static string FormatNotes(string markdown)
    {
        if (string.IsNullOrWhiteSpace(markdown)) return Loc.Get("Settings_NoReleaseNotes");
        var lines = markdown.Replace("\r\n", "\n").Split('\n').Select(line =>
        {
            var t = line.TrimEnd();
            if (t.StartsWith("### ")) return t[4..];
            if (t.StartsWith("## ")) return t[3..];
            if (t.StartsWith("- ") || t.StartsWith("* ")) return "• " + t[2..];
            return t;
        });
        return string.Join("\n", lines).Replace("**", string.Empty).Replace("`", string.Empty).Trim();
    }

    public static void ApplyTheme(string preference)
    {
        if (Application.Current is null) return;
        Application.Current.RequestedThemeVariant = preference switch
        {
            "Dark" => ThemeVariant.Dark,
            "Light" => ThemeVariant.Light,
            _ => ThemeVariant.Default
        };
    }
}
