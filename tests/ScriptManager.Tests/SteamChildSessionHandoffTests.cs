using ScriptManager.Core.Models;
using ScriptManager.Core.Services.RunAdapters;

namespace ScriptManager.Tests;

public class SteamChildSessionHandoffTests
{
    private const string SteamExe = @"C:\Program Files (x86)\Steam\steam.exe";

    private static ScriptManifest AalcManifest(bool usesSteam = true) => new()
    {
        Id = "aalc",
        Name = "AALC",
        Executable = "AALC.exe",
        SupportsChildSession = true,
        UsesSteam = usesSteam
    };

    [Fact]
    public async Task No_op_when_manifest_does_not_use_steam_or_runs_on_main_desktop()
    {
        var fake = new FakeSteamController { RunningSteam = { new(100, 1, SteamExe) } };
        var handoff = new SteamChildSessionHandoff(fake, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(10));

        Assert.Null(await handoff.PrepareAsync(AalcManifest(usesSteam: false), ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession)));
        Assert.Null(await handoff.PrepareAsync(AalcManifest(usesSteam: true), ExecutionTarget.Desktop(ExecutionSessionMode.MainDesktop)));
        Assert.Empty(fake.Launches);
    }

    [Fact]
    public async Task Shuts_down_main_desktop_steam_gracefully_closes_child_steam_and_restores_silently()
    {
        var fake = new FakeSteamController { RunningSteam = { new(100, 1, SteamExe) } };
        fake.OnLaunch = (_, args) =>
        {
            if (args == "-shutdown")
                fake.RunningSteam.RemoveAll(p => p.SessionId == 1);
        };
        fake.OnGracefulClose = pid =>
        {
            fake.RunningSteam.RemoveAll(p => p.Pid == pid);
            return true;
        };

        var handoff = new SteamChildSessionHandoff(fake, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(10));
        var cleanup = await handoff.PrepareAsync(AalcManifest(), ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession));

        Assert.NotNull(cleanup);
        Assert.Single(fake.Launches);
        Assert.Equal((SteamExe, "-shutdown"), fake.Launches[0]);

        // Simulate AALC launching Steam inside Child Session #5.
        fake.RunningSteam.Add(new(200, 5, SteamExe));

        cleanup!();

        Assert.Equal(new[] { 200 }, fake.GracefulCloses);
        Assert.Empty(fake.KilledPids);
        Assert.Equal(2, fake.Launches.Count);
        Assert.Equal((SteamExe, "-silent"), fake.Launches[1]);
    }

    [Fact]
    public async Task Does_not_restore_main_desktop_steam_when_it_was_not_running_before()
    {
        var fake = new FakeSteamController();
        fake.OnGracefulClose = pid =>
        {
            fake.RunningSteam.RemoveAll(p => p.Pid == pid);
            return true;
        };

        var handoff = new SteamChildSessionHandoff(fake, TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(10));
        var cleanup = await handoff.PrepareAsync(AalcManifest(), ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession));

        Assert.NotNull(cleanup);
        Assert.Empty(fake.Launches);

        fake.RunningSteam.Add(new(200, 5, SteamExe));
        cleanup!();

        Assert.Equal(new[] { 200 }, fake.GracefulCloses);
        Assert.Empty(fake.Launches);
    }

    [Fact]
    public async Task Refuses_to_shutdown_main_desktop_steam_when_a_game_is_running()
    {
        var fake = new FakeSteamController
        {
            RunningSteam = { new(100, 1, SteamExe) },
            RunningAppId = 1973530
        };

        var handoff = new SteamChildSessionHandoff(fake, TimeSpan.FromMilliseconds(200), TimeSpan.FromMilliseconds(10));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handoff.PrepareAsync(AalcManifest(), ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession)));

        Assert.Contains("1973530", ex.Message);
        Assert.Empty(fake.Launches);
        Assert.Empty(fake.KilledPids);
    }

    [Fact]
    public async Task Never_force_kills_main_desktop_steam_when_graceful_shutdown_times_out()
    {
        var fake = new FakeSteamController
        {
            RunningSteam = { new(100, 1, SteamExe) }
            // OnLaunch does NOT remove PID 100 -> simulates Steam busy syncing cloud saves.
        };

        var handoff = new SteamChildSessionHandoff(fake, TimeSpan.FromMilliseconds(60), TimeSpan.FromMilliseconds(10));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            handoff.PrepareAsync(AalcManifest(), ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession)));

        Assert.Single(fake.Launches);
        Assert.Equal((SteamExe, "-shutdown"), fake.Launches[0]);
        Assert.Empty(fake.KilledPids);
    }

    private sealed class FakeSteamController : ISteamProcessController
    {
        public int CurrentSessionId { get; set; } = 1;
        public List<SteamProcessInfo> RunningSteam { get; } = new();
        public int RunningAppId { get; set; }
        public string? RegistrySteamExe { get; set; } = SteamExe;
        public List<(string Exe, string Args)> Launches { get; } = new();
        public List<int> GracefulCloses { get; } = new();
        public List<int> KilledPids { get; } = new();
        public Action<string, string>? OnLaunch { get; set; }
        public Func<int, bool>? OnGracefulClose { get; set; }

        public IReadOnlyList<SteamProcessInfo> GetSteamProcesses() => RunningSteam.ToList();
        public int GetRunningSteamAppId() => RunningAppId;
        public string? FindSteamExecutablePath() => RegistrySteamExe;

        public void LaunchSteam(string steamExePath, string arguments)
        {
            Launches.Add((steamExePath, arguments));
            OnLaunch?.Invoke(steamExePath, arguments);
        }

        public bool TryCloseProcessGracefully(int pid)
        {
            GracefulCloses.Add(pid);
            return OnGracefulClose?.Invoke(pid) ?? false;
        }

        public void KillProcessTree(int pid)
        {
            KilledPids.Add(pid);
            RunningSteam.RemoveAll(p => p.Pid == pid);
        }
    }
}
