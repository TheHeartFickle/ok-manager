using System.Diagnostics;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public interface IProcessJob : IDisposable
{
    void AssignProcess(Process process);
    void AssignProcessHandle(IntPtr processHandle);
    void Terminate(uint exitCode = 1);

    /// <summary>Number of processes still alive in the job (children included).</summary>
    int ActiveProcessCount { get; }

    /// <summary>Ids of the processes in the job (children included).</summary>
    IReadOnlyList<int> GetProcessIds();

    /// <summary>The processes in the job with their parent id and executable path (null when unreadable).</summary>
    IReadOnlyList<JobProcessInfo> GetProcesses();

    /// <summary>Lets the processes still in the job keep running when the job is closed.</summary>
    void KeepProcessesOnClose();
}

public sealed record JobProcessInfo(int Id, int ParentId, string? ExecutablePath);

public static class ProcessJobExtensions
{
    private static readonly TimeSpan WaitingReportInterval = TimeSpan.FromSeconds(60);

    /// <summary>
    /// Waits until every script process in the job has exited. Launchers such as <c>ok-ww.cmd</c>
    /// start the real program and exit immediately, so the root process exiting does not mean the
    /// script has finished. Processes of the game (see <see cref="GameProcessTracker"/>) and
    /// background services (see <see cref="BackgroundServiceProcesses"/>, e.g. the adb server) are
    /// not waited for: a script may leave them running, and they would otherwise keep the run going
    /// forever.
    /// </summary>
    /// <param name="tracker">
    /// The tracker that watched the job during the run, so a game launcher whose game the script
    /// already closed is still known as part of the game.
    /// </param>
    /// <param name="reportWaiting">
    /// Called with the script processes still running when the wait starts, then once a minute.
    /// </param>
    /// <returns>The game and background service processes still running once the script processes have exited.</returns>
    public static async Task<IReadOnlyList<JobProcessInfo>> WaitForScriptProcessesExitAsync(
        this IProcessJob job,
        GameProcessTracker tracker,
        Action<IReadOnlyList<JobProcessInfo>>? reportWaiting,
        CancellationToken cancellationToken)
    {
        DateTimeOffset? nextReport = DateTimeOffset.UtcNow;
        while (true)
        {
            var processes = job.GetProcesses();
            if (processes.Count == 0)
                return Array.Empty<JobProcessInfo>();

            var game = tracker.Observe(processes);
            var waitingFor = processes
                .Where(p => !game.Contains(p.Id) && !BackgroundServiceProcesses.IsBackgroundService(p.ExecutablePath))
                .ToList();
            if (waitingFor.Count == 0)
                return processes;

            if (reportWaiting is not null && DateTimeOffset.UtcNow >= nextReport)
            {
                reportWaiting(waitingFor);
                nextReport = DateTimeOffset.UtcNow + WaitingReportInterval;
            }

            await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
        }
    }

    public static Task<IReadOnlyList<JobProcessInfo>> WaitForScriptProcessesExitAsync(
        this IProcessJob job,
        string? gameProcess,
        CancellationToken cancellationToken)
        => job.WaitForScriptProcessesExitAsync(new GameProcessTracker(gameProcess), null, cancellationToken);

    /// <summary>"name.exe (PID 123), ..." for log messages.</summary>
    public static string DescribeProcesses(IEnumerable<JobProcessInfo> processes)
        => string.Join(", ", processes.Select(p =>
            $"{(string.IsNullOrEmpty(p.ExecutablePath) ? "?" : Path.GetFileName(p.ExecutablePath))} (PID {p.Id})"));
}

/// <summary>
/// Long-lived background services and IME helpers that scripts (or injected input methods) start on
/// demand and never stop, such as the adb server or SogouCloud.exe. Waiting for them would keep a
/// run going forever after the script itself exited; they are left running instead, since other
/// tools on the PC may be using them.
/// </summary>
public static class BackgroundServiceProcesses
{
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "adb.exe",             // Android platform-tools, adbutils, LDPlayer
        "nox_adb.exe",         // Nox
        "HD-Adb.exe",          // BlueStacks
        "SogouCloud.exe",      // Sogou Pinyin IME cloud helper
        "SGTool.exe",          // Sogou Pinyin IME tool
        "SGPicFaceTip.exe",    // Sogou Pinyin IME tip
        "SogouComMgr.exe",     // Sogou Pinyin IME manager
        "QQPYCloud.exe",       // QQ Pinyin IME cloud helper
        "QQPYUserCenter.exe",  // QQ Pinyin IME user center
        "BaiduPinyin.exe",     // Baidu IME
        "BaiduIME.exe",        // Baidu IME
        "WeType.exe",          // WeChat IME
        "WeTypeRenderer.exe",  // WeChat IME renderer
        "WeTypeUpdate.exe",    // WeChat IME updater
        "iFlyIME.exe",         // iFlytek IME
        "iFlyVoice.exe",       // iFlytek IME voice helper
        "ctfmon.exe",          // Windows Text Services Framework
        "ChsIME.exe",          // Windows Simplified Chinese IME
        "ChtIME.exe",          // Windows Traditional Chinese IME
        "TextInputHost.exe",   // Windows Text Input Host
    };

    public static bool IsBackgroundService(string? executablePath)
        => !string.IsNullOrEmpty(executablePath) && Names.Contains(Path.GetFileName(executablePath));
}

/// <summary>
/// Remembers which processes of a run belong to the game. <see cref="GameProcessTree"/> only
/// recognizes the game's launcher while the game runs under it; a script that closes the game
/// before it exits (OK-NTE kills <c>HTGame.exe</c> but leaves the NTE launcher open) would
/// otherwise leave a launcher that looks like a script process and keeps the run waiting forever.
/// Call <see cref="Watch"/> while the script runs, then pass the tracker to
/// <see cref="ProcessJobExtensions.WaitForScriptProcessesExitAsync(IProcessJob, GameProcessTracker, Action{IReadOnlyList{JobProcessInfo}}?, CancellationToken)"/>.
/// </summary>
public sealed class GameProcessTracker
{
    private readonly string? _gameProcess;
    private readonly HashSet<int> _known = new();
    private readonly object _lock = new();

    public GameProcessTracker(string? gameProcess)
    {
        _gameProcess = gameProcess;
    }

    /// <summary>
    /// Ids of the game processes among <paramref name="processes"/>: those <see cref="GameProcessTree"/>
    /// finds now, those it found in earlier snapshots and that are still running, and their descendants.
    /// </summary>
    public IReadOnlySet<int> Observe(IReadOnlyList<JobProcessInfo> processes)
    {
        lock (_lock)
        {
            var alive = new HashSet<int>(processes.Select(p => p.Id));
            // Forget exited processes so a reused PID is not taken for the game.
            _known.IntersectWith(alive);
            _known.UnionWith(GameProcessTree.Find(processes, _gameProcess));

            bool added;
            do
            {
                added = false;
                foreach (var p in processes)
                {
                    if (!_known.Contains(p.Id) && p.ParentId != p.Id && _known.Contains(p.ParentId))
                        added |= _known.Add(p.Id);
                }
            } while (added);

            return new HashSet<int>(_known);
        }
    }

    /// <summary>Observes the job's processes every second until <paramref name="cancellationToken"/> is cancelled.</summary>
    public async Task Watch(IProcessJob job, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_gameProcess))
            return;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                Observe(job.GetProcesses());
                await Task.Delay(TimeSpan.FromSeconds(1), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch
            {
                // The job may be closed while the run ends; the final wait observes again anyway.
                return;
            }
        }
    }
}

/// <summary>Picks out the game's processes among the processes of a run.</summary>
public static class GameProcessTree
{
    /// <summary>
    /// Ids of the game processes in <paramref name="processes"/>: those named <paramref name="gameProcess"/>,
    /// the game's own launchers (ancestors whose executable sits in the game's folder or a folder above it,
    /// e.g. <c>Wuthering Waves.exe</c> above <c>Client\Binaries\Win64\Client-Win64-Shipping.exe</c>),
    /// and every descendant of those.
    /// </summary>
    public static IReadOnlySet<int> Find(IReadOnlyList<JobProcessInfo> processes, string? gameProcess)
    {
        var result = new HashSet<int>();
        if (string.IsNullOrWhiteSpace(gameProcess) || processes.Count == 0)
            return result;

        var spec = new GameWindowSpec { Process = gameProcess };
        var byId = new Dictionary<int, JobProcessInfo>();
        foreach (var p in processes)
            byId.TryAdd(p.Id, p);

        foreach (var p in processes)
        {
            if (!spec.Matches(Path.GetFileName(p.ExecutablePath ?? string.Empty), null))
                continue;

            result.Add(p.Id);
            var gameDir = Path.GetDirectoryName(p.ExecutablePath);
            var current = p;
            var seen = new HashSet<int> { p.Id };
            while (byId.TryGetValue(current.ParentId, out var parent)
                   && seen.Add(parent.Id)
                   && IsInOrAbove(parent.ExecutablePath, gameDir))
            {
                result.Add(parent.Id);
                current = parent;
            }
        }

        // Descendants of the game and its launchers (e.g. KRWebClient.exe).
        bool added;
        do
        {
            added = false;
            foreach (var p in processes)
            {
                if (!result.Contains(p.Id) && p.ParentId != p.Id && result.Contains(p.ParentId))
                    added |= result.Add(p.Id);
            }
        } while (added);

        return result;
    }

    private static bool IsInOrAbove(string? executablePath, string? gameDir)
    {
        if (string.IsNullOrEmpty(executablePath) || string.IsNullOrEmpty(gameDir))
            return false;
        var dir = Path.GetDirectoryName(executablePath);
        if (string.IsNullOrEmpty(dir))
            return false;
        dir = dir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var game = gameDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        return game.Equals(dir, StringComparison.OrdinalIgnoreCase)
               || game.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
    }
}

public interface IProcessJobFactory
{
    IProcessJob CreateKillOnCloseJob(string? name = null);
}

public sealed record ScriptRunResult(
    string ScriptId,
    int ExitCode,
    bool WasCancelled,
    string? ErrorMessage = null)
{
    /// <summary>The run report (report.html) written for this run, if any.</summary>
    public string? ReportPath { get; init; }

    /// <summary>Number of issues flagged by <see cref="RunMonitor"/> during this run.</summary>
    public int IssueCount { get; init; }
}

public interface IScriptSessionRunner
{
    ExecutionSessionMode SessionMode { get; }
    bool IsRunning(string scriptId);
    /// <param name="capture">Screenshot the run for its report; null = no screenshots.</param>
    Task<ScriptRunResult> RunAsync(
        ScriptManifest manifest,
        string? argumentsOverride = null,
        CancellationToken cancellationToken = default,
        RunCapture? capture = null);
    Task StopAsync(string scriptId, CancellationToken cancellationToken = default);
    Task StopAllAsync(CancellationToken cancellationToken = default);
}
