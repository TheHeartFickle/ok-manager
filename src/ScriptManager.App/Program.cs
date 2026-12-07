using Avalonia;
using ScriptManager.App.Services;
using ScriptManager.Core.Services;
using ScriptManager.Win32;
using System;
using System.Diagnostics;
using System.Linq;

namespace ScriptManager.App;

sealed class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length > 0)
        {
            if (string.Equals(args[0], "--repair-child-session", StringComparison.OrdinalIgnoreCase))
            {
                var (success, _) = ChildSessionEnvironmentService.RepairElevated();
                return success ? 0 : 1;
            }

            if (string.Equals(args[0], "--launch-child-agent", StringComparison.OrdinalIgnoreCase) &&
                args.Length >= 3 &&
                uint.TryParse(args[1], out var sessionId))
            {
                return RunLaunchChildAgent(sessionId, args[2]) ? 0 : 1;
            }

            if (string.Equals(args[0], "--launch-child-agent-service", StringComparison.OrdinalIgnoreCase) &&
                args.Length >= 4 &&
                uint.TryParse(args[1], out var svcSessionId))
            {
                var pipeName = args[2];
                var serviceName = args[3];
                return ChildSessionProcessLauncher.RunOneShotServiceEntry(
                    serviceName,
                    () => RunLaunchChildAgent(svcSessionId, pipeName));
            }
        }

        // Started by Windows logon auto-start: never run inside a Windows Child Session,
        // if another instance is already running in another session, or if disabled in config.
        if (args.Any(a => string.Equals(a, WindowsStartupService.AutoStartArgument, StringComparison.OrdinalIgnoreCase)))
        {
            if (ChildSessionEnvironmentService.IsCurrentProcessInChildSession() ||
                IsAnotherInstanceRunningInAnotherSession())
            {
                return 0;
            }

            var state = new StateStoreService(new AppPaths()).Load();
            if (!state.AutoStartWithWindows)
            {
                return 0;
            }
        }

        // Started by the wake task before a scheduled run: OK-Manager, if already running, does the run;
        // otherwise start it (never inside a Windows Child Session).
        if (args.Any(a => string.Equals(a, WakeTaskService.WakeArgument, StringComparison.OrdinalIgnoreCase)))
        {
            if (ChildSessionEnvironmentService.IsCurrentProcessInChildSession() ||
                IsAnotherInstanceRunning())
            {
                return 0;
            }
        }

        // Started by the in-app updater: wait for the previous instance to exit before taking over.
        if (args.Length >= 2 &&
            string.Equals(args[0], AppRestart.WaitPidArgument, StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(args[1], out var previousPid))
        {
            AppRestart.WaitForExit(previousPid, TimeSpan.FromSeconds(60));
            args = args[2..];
        }

        AppUpdateService.CleanupAfterUpdate(AppContext.BaseDirectory);

        return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();

    private static bool IsAnotherInstanceRunning()
    {
        try
        {
            using var current = Process.GetCurrentProcess();
            var others = Process.GetProcessesByName(current.ProcessName);
            try
            {
                return others.Any(p => p.Id != current.Id);
            }
            finally
            {
                foreach (var p in others)
                {
                    p.Dispose();
                }
            }
        }
        catch
        {
            return false;
        }
    }

    private static bool IsAnotherInstanceRunningInAnotherSession()
    {
        try
        {
            using var current = Process.GetCurrentProcess();
            var others = Process.GetProcessesByName(current.ProcessName);
            try
            {
                return others.Any(p => p.Id != current.Id && p.SessionId != current.SessionId);
            }
            finally
            {
                foreach (var p in others)
                {
                    p.Dispose();
                }
            }
        }
        catch
        {
            return false;
        }
    }

    private static bool RunLaunchChildAgent(uint sessionId, string pipeName)
    {
        var paths = new AppPaths();
        (bool Success, int Pid, string Message) result = (false, 0, "尚未尝试启动。");
        var deadline = DateTimeOffset.UtcNow.AddSeconds(12);
        while (DateTimeOffset.UtcNow < deadline)
        {
            result = ChildSessionProcessLauncher.LaunchInSession(
                sessionId,
                paths.AgentExecutablePath,
                $"--pipe \"{pipeName}\"");
            if (result.Success)
                break;
            System.Threading.Thread.Sleep(400);
        }
        try
        {
            paths.EnsureDirectoriesExist();
            using var logs = new LogHubService(paths);
            if (result.Success)
                logs.LogInfo("child-session", $"[SYSTEM启动器] {result.Message}", "子会话");
            else
                logs.LogError("child-session", $"[SYSTEM启动器] 启动失败: {result.Message}", "子会话");
        }
        catch { }
        return result.Success;
    }
}
