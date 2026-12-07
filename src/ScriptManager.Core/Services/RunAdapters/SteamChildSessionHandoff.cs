using System.Diagnostics;
using Microsoft.Win32;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services.RunAdapters;

/// <summary>
/// Abstraction over Steam process discovery and lifecycle so <see cref="SteamChildSessionHandoff"/>
/// can be thoroughly unit-tested without touching a real Steam installation.
/// </summary>
public interface ISteamProcessController
{
    int CurrentSessionId { get; }
    IReadOnlyList<SteamProcessInfo> GetSteamProcesses();
    int GetRunningSteamAppId();
    string? FindSteamExecutablePath();
    void LaunchSteam(string steamExePath, string arguments);
    bool TryCloseProcessGracefully(int pid);
    void KillProcessTree(int pid);
}

public sealed record SteamProcessInfo(int Pid, int SessionId, string? ExecutablePath);

internal sealed class WindowsSteamProcessController : ISteamProcessController
{
    public int CurrentSessionId => Process.GetCurrentProcess().SessionId;

    public IReadOnlyList<SteamProcessInfo> GetSteamProcesses()
    {
        var list = new List<SteamProcessInfo>();
        Process[] procs;
        try
        {
            procs = Process.GetProcessesByName("steam");
        }
        catch
        {
            return list;
        }

        foreach (var proc in procs)
        {
            try
            {
                string? path = null;
                try { path = proc.MainModule?.FileName; } catch { }
                list.Add(new SteamProcessInfo(proc.Id, proc.SessionId, path));
            }
            catch
            {
                // Process may have exited.
            }
            finally
            {
                proc.Dispose();
            }
        }

        return list;
    }

    public int GetRunningSteamAppId()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var raw = key?.GetValue("RunningAppID");
            if (raw is int i)
                return i;
            if (raw is not null && int.TryParse(raw.ToString(), out var parsed))
                return parsed;
        }
        catch
        {
            // Best effort.
        }
        return 0;
    }

    public string? FindSteamExecutablePath()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            var exe = key?.GetValue("SteamExe") as string;
            if (!string.IsNullOrWhiteSpace(exe))
            {
                var normalized = exe.Replace('/', Path.DirectorySeparatorChar);
                if (File.Exists(normalized))
                    return normalized;
            }

            var path = key?.GetValue("SteamPath") as string;
            if (!string.IsNullOrWhiteSpace(path))
            {
                var candidate = Path.Combine(path.Replace('/', Path.DirectorySeparatorChar), "steam.exe");
                if (File.Exists(candidate))
                    return candidate;
            }
        }
        catch
        {
            // Best effort.
        }

        return null;
    }

    public void LaunchSteam(string steamExePath, string arguments)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = steamExePath,
            Arguments = arguments,
            UseShellExecute = true
        });
    }

    public bool TryCloseProcessGracefully(int pid)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            return proc.CloseMainWindow();
        }
        catch
        {
            return false;
        }
    }

    public void KillProcessTree(int pid)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            proc.Kill(entireProcessTree: true);
        }
        catch
        {
            // Already exited or inaccessible.
        }
    }
}

/// <summary>
/// Manages Steam single-instance handoff when a Steam-launched project (such as AALC / Limbus Company)
/// runs inside a Windows Child Session (#13):
/// 1. Before the run: if Steam is running on the main desktop, verifies no Steam game is active
///    (<c>RunningAppID == 0</c>) and requests a graceful <c>steam.exe -shutdown</c> (never force-killing
///    main-desktop Steam).
/// 2. After the run: shuts down any <c>steam.exe</c> left in the Child Session to release the
///    single-instance lock, then restores main-desktop Steam silently (<c>steam.exe -silent</c>) if it
///    was originally running.
/// </summary>
public sealed class SteamChildSessionHandoff
{
    private readonly ISteamProcessController _controller;
    private readonly TimeSpan _shutdownTimeout;
    private readonly TimeSpan _pollInterval;

    public SteamChildSessionHandoff(
        ISteamProcessController? controller = null,
        TimeSpan? shutdownTimeout = null,
        TimeSpan? pollInterval = null)
    {
        _controller = controller ?? new WindowsSteamProcessController();
        _shutdownTimeout = shutdownTimeout ?? TimeSpan.FromSeconds(20);
        _pollInterval = pollInterval ?? TimeSpan.FromMilliseconds(500);
    }

    public async Task<Action?> PrepareAsync(
        ScriptManifest manifest,
        ExecutionTarget target,
        LogHubService? logs = null,
        CancellationToken cancellationToken = default)
    {
        if (!manifest.UsesSteam ||
            target.Kind != ExecutionTargetKind.Desktop ||
            target.SessionMode != ExecutionSessionMode.ChildSession)
        {
            return null;
        }

        var currentSession = _controller.CurrentSessionId;
        var mainSteam = _controller.GetSteamProcesses()
            .Where(p => p.SessionId == currentSession)
            .ToList();

        var wasMainSteamRunning = mainSteam.Count > 0;
        var steamExePath = mainSteam
            .Select(p => p.ExecutablePath)
            .FirstOrDefault(p => !string.IsNullOrWhiteSpace(p))
            ?? _controller.FindSteamExecutablePath();

        if (wasMainSteamRunning)
        {
            var runningAppId = _controller.GetRunningSteamAppId();
            if (runningAppId != 0)
            {
                var msg = $"主桌面 Steam 当前正在运行游戏（AppID {runningAppId}），为避免打断游戏或损坏云存档，已取消自动关闭主桌面 Steam。请先手动退出游戏和 Steam 后再试。";
                logs?.LogWarning(manifest.Id, msg, "Steam切换");
                throw new InvalidOperationException(msg);
            }

            if (string.IsNullOrWhiteSpace(steamExePath))
            {
                var msg = "检测到主桌面正在运行 Steam，但无法定位 steam.exe 路径以执行优雅退出。请先手动退出主桌面 Steam 后再试。";
                logs?.LogWarning(manifest.Id, msg, "Steam切换");
                throw new InvalidOperationException(msg);
            }

            logs?.LogInfo(manifest.Id, $"检测到主桌面正在运行 Steam，正在执行优雅退出（steam.exe -shutdown）以释放子会话单实例锁...", "Steam切换");
            _controller.LaunchSteam(steamExePath, "-shutdown");

            var exited = await WaitForSessionSteamExitAsync(currentSession, _shutdownTimeout, cancellationToken)
                .ConfigureAwait(false);
            if (!exited)
            {
                var msg = $"主桌面 Steam 在 {(int)_shutdownTimeout.TotalSeconds} 秒内未完成退出（可能正在下载或同步云存档）。为保护数据未强制结束，请手动关闭主桌面 Steam 后再试。";
                logs?.LogWarning(manifest.Id, msg, "Steam切换");
                throw new InvalidOperationException(msg);
            }

            logs?.LogInfo(manifest.Id, "主桌面 Steam 已优雅退出，子会话现在可以独立启动 Steam。", "Steam切换");
        }

        return () => Cleanup(manifest.Id, currentSession, wasMainSteamRunning, steamExePath, logs);
    }

    private void Cleanup(
        string scriptId,
        int mainSessionId,
        bool wasMainSteamRunning,
        string? steamExePath,
        LogHubService? logs)
    {
        try
        {
            var childSteam = _controller.GetSteamProcesses()
                .Where(p => p.SessionId != mainSessionId)
                .ToList();

            if (childSteam.Count > 0)
            {
                logs?.LogInfo(scriptId, "正在关闭子会话中的 Steam 以释放单实例锁...", "Steam切换");
                foreach (var proc in childSteam)
                    _controller.TryCloseProcessGracefully(proc.Pid);

                var deadline = DateTimeOffset.UtcNow + TimeSpan.FromSeconds(Math.Min(10, _shutdownTimeout.TotalSeconds));
                while (DateTimeOffset.UtcNow < deadline)
                {
                    if (!_controller.GetSteamProcesses().Any(p => p.SessionId != mainSessionId))
                        break;
                    Thread.Sleep(_pollInterval);
                }

                // If child-session Steam is still alive after graceful close, terminate only the child-session instance.
                foreach (var remaining in _controller.GetSteamProcesses().Where(p => p.SessionId != mainSessionId))
                    _controller.KillProcessTree(remaining.Pid);
            }

            if (wasMainSteamRunning && !string.IsNullOrWhiteSpace(steamExePath))
            {
                var stillRunningOnMain = _controller.GetSteamProcesses().Any(p => p.SessionId == mainSessionId);
                if (!stillRunningOnMain)
                {
                    logs?.LogInfo(scriptId, "正在静默恢复主桌面 Steam（steam.exe -silent）...", "Steam切换");
                    _controller.LaunchSteam(steamExePath, "-silent");
                }
            }
        }
        catch (Exception ex)
        {
            logs?.LogWarning(scriptId, $"恢复 Steam 状态时出现异常: {ex.Message}", "Steam切换");
        }
    }

    private async Task<bool> WaitForSessionSteamExitAsync(int sessionId, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (!_controller.GetSteamProcesses().Any(p => p.SessionId == sessionId))
                return true;

            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);
        }

        return !_controller.GetSteamProcesses().Any(p => p.SessionId == sessionId);
    }
}
