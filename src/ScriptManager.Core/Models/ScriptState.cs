using System.Text.Json.Serialization;

namespace ScriptManager.Core.Models;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ScriptRunState
{
    Idle,
    CheckingUpdate,
    Installing,
    Running,
    Stopping,
    Uninstalling,
    Error
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum QueueAutoRunMode
{
    Never,
    ImmediateOnStart,
    After15MinutesOnStart,
    After1HourOnStart,
    After15MinutesIdle
}

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CloseWindowAction
{
    Ask,
    MinimizeToTray,
    Exit
}

public sealed class InstalledScriptState
{
    public string ScriptId { get; set; } = string.Empty;
    public string? InstalledVersion { get; set; }
    public DateTimeOffset? InstalledAtUtc { get; set; }
    public string? InstalledAssetName { get; set; }
    public ExecutionSessionMode? PreferredSessionMode { get; set; }

    /// <summary>
    /// For hybrid projects supporting both PC desktop and emulator targets, whether the desktop
    /// target is selected. Null uses the manifest default (<see cref="ScriptManifest.DesktopTargetEnabledByDefault"/>).
    /// </summary>
    public bool? DesktopTargetEnabled { get; set; }

    /// <summary>
    /// Emulator instance keys (<see cref="EmulatorInstanceInfo.InstanceKey"/>) selected to run
    /// in sequence for projects with <see cref="ScriptManifest.SupportsEmulator"/>.
    /// </summary>
    public List<string> SelectedEmulatorInstanceKeys { get; set; } = new();

    /// <summary>
    /// What the queue runs for this project: null = not in the queue, "" = start the project normally,
    /// otherwise the class name of the ok-script one-time task to run.
    /// </summary>
    public string? QueueTask { get; set; }

    /// <summary>Game resolution (WIDTHxHEIGHT) to resize to before a queued ok-script task; null = do not resize.</summary>
    public string? QueueResize { get; set; }

    /// <summary>
    /// Queue run timeout in minutes for this project; null = no limit. When exceeded the script's
    /// process tree is terminated and the queue moves on to the next project.
    /// </summary>
    public int? QueueTimeoutMinutes { get; set; }

    /// <summary>Source the user chose when adding the project (null = the manifest's first source).</summary>
    public DownloadSourceType? SourceType { get; set; }

    /// <summary>Folder of an existing install when <see cref="SourceType"/> is Local.</summary>
    public string? LocalDirectory { get; set; }

    /// <summary>report.html of the project's latest run.</summary>
    public string? LastReportPath { get; set; }
}

public sealed class AppState
{
    public string ThemePreference { get; set; } = "Default";
    public string LanguagePreference { get; set; } = "System";
    public int ChildSessionWidth { get; set; } = 1920;
    public int ChildSessionHeight { get; set; } = 1080;
    public bool ChildSessionMatchPrimary { get; set; }

    /// <summary>Full paths of the user's logon tasks to keep from starting while a child session logs on.</summary>
    public List<string> ChildSessionBlockedTasks { get; set; } = new();

    /// <summary>Start OK-Manager automatically when the computer starts (never in a child session).</summary>
    public bool AutoStartWithWindows { get; set; } = true;

    /// <summary>Check GitHub for a newer OK-Manager when the app starts.</summary>
    public bool AutoCheckAppUpdate { get; set; } = true;

    /// <summary>When to automatically run all configured queue tasks (at most once per logical day).</summary>
    public QueueAutoRunMode QueueAutoRunMode { get; set; } = QueueAutoRunMode.Never;

    /// <summary>Logical date (yyyy-MM-dd, respecting DailyResetHour) when the queue was last auto-run.</summary>
    public string? LastAutoQueueRunLogicalDate { get; set; }

    /// <summary>Logical date (yyyy-MM-dd, respecting DailyResetHour) when a queue run last completed without cancellation.</summary>
    public string? LastCompletedQueueLogicalDate { get; set; }

    /// <summary>
    /// Logical date (yyyy-MM-dd, respecting DailyResetHour) when the app was exited after a queue
    /// completed that day; causes Windows auto-start on the same logical day to exit immediately.
    /// </summary>
    public string? LastExitedAfterQueueLogicalDate { get; set; }

    /// <summary>Legacy "shut down after the queue" switch; read once and moved into <see cref="Scheduling"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ShutdownAfterQueue { get; set; }

    /// <summary>Timed queue runs, waking the PC for them, and what to do after the queue.</summary>
    public SchedulingSettings Scheduling { get; set; } = new();

    /// <summary>What to do when the user clicks the main window close button.</summary>
    public CloseWindowAction CloseWindowAction { get; set; } = CloseWindowAction.Ask;

    /// <summary>Screenshot every run and write a report focused on stuck screens and errors.</summary>
    public bool RunReportEnabled { get; set; } = true;

    /// <summary>Seconds between run report screenshots.</summary>
    public int RunReportIntervalSeconds { get; set; } = 15;

    /// <summary>Minutes without screen change (or log output) before a run is flagged as stuck.</summary>
    public int RunReportStuckMinutes { get; set; } = 5;

    /// <summary>PC local hour (0-23) at which the logical day refreshes for reports and daily project status. Default 5 (05:00).</summary>
    public int DailyResetHour { get; set; } = 5;

    /// <summary>The run report settings to use now; null when reports are off.</summary>
    public RunMonitorOptions? GetRunMonitorOptions() => RunReportEnabled
        ? new RunMonitorOptions(
            TimeSpan.FromSeconds(Math.Clamp(RunReportIntervalSeconds, 3, 600)),
            TimeSpan.FromMinutes(Math.Clamp(RunReportStuckMinutes, 1, 120)))
        : null;

    /// <summary>OK-Manager version of the previous start, to announce an update once. Null on first run.</summary>
    public string? LastRunVersion { get; set; }
    public Dictionary<string, InstalledScriptState> Scripts { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Ids of the catalog projects the user has added, in display order. Empty on first run.</summary>
    public List<string> AddedProjectIds { get; set; } = new();

    /// <summary>The user's own scripts added as projects; their ids are in <see cref="AddedProjectIds"/> too.</summary>
    public List<CustomProjectDefinition> CustomProjects { get; set; } = new();

    /// <summary>
    /// MirrorChyan CDK entered by the user. One key works for every MirrorChyan project.
    /// Stored only in the local, git-ignored state.json.
    /// </summary>
    public string? MirrorChyanCdk { get; set; }

    /// <summary>Hide the emulator window after OK-Manager launches it (currently MuMu 12).</summary>
    public bool AutoHideEmulatorWindow { get; set; }

    /// <summary>Push channels and when to notify after runs.</summary>
    public NotificationSettings Notification { get; set; } = new();

    public void CopyFrom(AppState source)
    {
        ThemePreference = source.ThemePreference;
        LanguagePreference = string.IsNullOrWhiteSpace(source.LanguagePreference) ? "System" : source.LanguagePreference;
        ChildSessionWidth = source.ChildSessionWidth;
        ChildSessionHeight = source.ChildSessionHeight;
        ChildSessionMatchPrimary = source.ChildSessionMatchPrimary;
        ChildSessionBlockedTasks = source.ChildSessionBlockedTasks ?? new();
        AutoStartWithWindows = source.AutoStartWithWindows;
        AutoCheckAppUpdate = source.AutoCheckAppUpdate;
        QueueAutoRunMode = source.QueueAutoRunMode;
        LastAutoQueueRunLogicalDate = source.LastAutoQueueRunLogicalDate;
        LastCompletedQueueLogicalDate = source.LastCompletedQueueLogicalDate;
        LastExitedAfterQueueLogicalDate = source.LastExitedAfterQueueLogicalDate;
        Scheduling = source.Scheduling?.Clone() ?? new SchedulingSettings();
        if (source.ShutdownAfterQueue && Scheduling.PowerAction == PostQueuePowerAction.None)
            Scheduling.PowerAction = PostQueuePowerAction.Shutdown;
        ShutdownAfterQueue = false;
        CloseWindowAction = source.CloseWindowAction;
        RunReportEnabled = source.RunReportEnabled;
        RunReportIntervalSeconds = source.RunReportIntervalSeconds;
        RunReportStuckMinutes = source.RunReportStuckMinutes;
        DailyResetHour = Math.Clamp(source.DailyResetHour, 0, 23);
        LastRunVersion = source.LastRunVersion;
        MirrorChyanCdk = source.MirrorChyanCdk;
        AutoHideEmulatorWindow = source.AutoHideEmulatorWindow;
        Notification = source.Notification?.Clone() ?? new NotificationSettings();

        Scripts.Clear();
        foreach (var kv in source.Scripts)
            Scripts[kv.Key] = kv.Value;

        AddedProjectIds.Clear();
        AddedProjectIds.AddRange(source.AddedProjectIds);

        CustomProjects.Clear();
        if (source.CustomProjects is not null)
            CustomProjects.AddRange(source.CustomProjects.Select(p => p.Clone()));
    }
}

/// <summary>A script the user added from their own file. Saved in state.json, so app updates keep it.</summary>
public sealed class CustomProjectDefinition
{
    /// <summary>"custom-" followed by 8 hex digits, so it never clashes with a catalog id.</summary>
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;

    /// <summary>Full path of the .exe, .bat, .cmd, .ps1 or .py file to run.</summary>
    public string ScriptPath { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;

    /// <summary>Folder to run in; empty uses the script's own folder.</summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>Game process to track, like a built-in project's <c>gameWindow.process</c>, e.g. "StarRail.exe".</summary>
    public string? GameProcess { get; set; }

    /// <summary>Optional game window title substrings separated by '|'.</summary>
    public string? GameTitle { get; set; }

    /// <summary>Regular expression for scripts that never exit: a matching output line ends the queue run.</summary>
    public string? CompletionPattern { get; set; }

    /// <summary>Icon taken from the program, saved as PNG; null shows the first letter of the name.</summary>
    public string? IconPath { get; set; }

    public CustomProjectDefinition Clone() => (CustomProjectDefinition)MemberwiseClone();
}

public sealed class ReleaseInfo
{
    public string TagName { get; init; } = string.Empty;
    public string Version { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public DateTimeOffset? PublishedAt { get; init; }
    public string? HtmlUrl { get; init; }
    public string AssetName { get; init; } = string.Empty;
    public string AssetDownloadUrl { get; init; } = string.Empty;
    public long AssetSizeBytes { get; init; }
    public bool IsPrerelease { get; init; }

    /// <summary>Expected SHA-256 of the package (hex), verified after download when present.</summary>
    public string? Sha256 { get; init; }

    /// <summary>
    /// True for a MirrorChyan incremental package: only the files changed since the installed
    /// version, plus a changes.json listing deletions. It may only be applied over that version.
    /// </summary>
    [JsonIgnore]
    public bool IsIncremental { get; init; }

    /// <summary>
    /// The download source that produced this release when resolved dynamically (e.g. for a Local install).
    /// </summary>
    [JsonIgnore]
    public DownloadSource? ResolvedSource { get; set; }
}

public sealed record InstallProgressReport(
    string Stage,
    double Percentage,
    long BytesTransferred = 0,
    long TotalBytes = 0,
    string? Detail = null);
