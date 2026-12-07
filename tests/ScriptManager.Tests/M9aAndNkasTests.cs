using System.Diagnostics;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;

namespace ScriptManager.Tests;

public sealed class M9aAndNkasTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly AppPaths _paths;
    private readonly LogHubService _logs;

    public M9aAndNkasTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ScriptManagerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
        _paths = new AppPaths(_tempRoot);
        _paths.EnsureDirectoriesExist();
        _logs = new LogHubService(_paths);
    }

    private IReadOnlyList<ScriptManifest> LoadCatalog()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        foreach (var file in Directory.EnumerateFiles(Path.Combine(repoRoot, "scripts"), "*.json"))
            File.Copy(file, Path.Combine(_paths.ScriptsDirectory, Path.GetFileName(file)), overwrite: true);

        var result = new ManifestService(_paths).LoadAll();
        Assert.Empty(result.Errors);
        return result.Manifests;
    }

    [Fact]
    public void M9a_DownloadsMfaaPackage_AndQueueAutoStartsThenQuits()
    {
        var m9a = LoadCatalog().Single(m => m.Id == "m9a");

        var sources = m9a.GetDownloadSources();
        Assert.Equal(new[] { DownloadSourceType.MirrorChyan, DownloadSourceType.GitHubRelease }, sources.Select(s => s.Type));
        Assert.Equal("M9A", sources[0].ResourceId);
        Assert.Equal("win", sources[0].Os);
        Assert.Equal("x86_64", sources[0].Arch);

        // The release ships MFAA and MXU GUIs for several platforms plus Android apks: pick Windows x64 MFAA,
        // whose m9a.exe (MFAAvalonia) understands --autostart / --quit-after-run.
        var assets = new List<GitHubReleaseService.GitHubAssetDto>
        {
            new() { Name = "M9A-android-universal-v4.15.1.apk" },
            new() { Name = "M9A-win-aarch64-v4.15.1-MFAA.zip" },
            new() { Name = "M9A-win-x86_64-v4.15.1-MXU.zip" },
            new() { Name = "M9A-win-x86_64-v4.15.1-MFAA.zip" },
            new() { Name = "M9A-linux-x86_64-v4.15.1-MFAA.tar.gz" }
        };
        Assert.Equal("M9A-win-x86_64-v4.15.1-MFAA.zip", GitHubReleaseService.SelectBestAsset(assets, sources[1].AssetPattern)!.Name);

        Assert.Equal("m9a.exe", m9a.Executable);
        var queued = ManifestService.CreateQueueRunManifest(m9a);
        Assert.Equal("m9a.exe", queued.Executable);
        Assert.Equal("--autostart --quit-after-run", queued.Arguments);
        Assert.Null(queued.CompletionLogPattern);
    }

    [Fact]
    public void Nkas_DownloadsFullPackage_AndQueueRunsSchedulerUntilIdle()
    {
        var nkas = LoadCatalog().Single(m => m.Id == "nkas");

        var sources = nkas.GetDownloadSources();
        Assert.Equal(new[] { DownloadSourceType.MirrorChyan, DownloadSourceType.GitHubRelease }, sources.Select(s => s.Type));
        Assert.Equal("NIKKEAutoScript", sources[0].ResourceId);
        Assert.Equal(".7z", sources[0].PackageExtension);

        var assets = new List<GitHubReleaseService.GitHubAssetDto>
        {
            new() { Name = "nkas-desktop.json" },
            new() { Name = "nkas-win-x64.exe" },
            new() { Name = "NKAS_v1.2.0.7z" },
            new() { Name = "NKAS_v1.2.0_full-cn.7z" }
        };
        Assert.Equal("NKAS_v1.2.0_full-cn.7z", GitHubReleaseService.SelectBestAsset(assets, sources[1].AssetPattern)!.Name);

        // Start opens the desktop app; the button run never stops on the idle log line.
        Assert.Equal("nkas.exe", nkas.Executable);
        Assert.Null(nkas.CompletionLogPattern);

        var queued = ManifestService.CreateQueueRunManifest(nkas);
        Assert.Equal("toolkit/python.exe", queued.Executable);
        Assert.Equal("-u main.py", queued.Arguments);
        Assert.NotNull(queued.CompletionLogPattern);

        // main.py runs from the install root, not from toolkit\.
        var installDir = _paths.ResolveInstallDirectory(queued);
        Assert.Equal(installDir, _paths.ResolveWorkingDirectory(queued));

        var pattern = new System.Text.RegularExpressions.Regex(queued.CompletionLogPattern!);
        Assert.Matches(pattern, "2026-12-06 13:00:00.123 │ Wait until 2026-12-07 04:00:00 for task `Daily`");
        Assert.DoesNotMatch(pattern, "2026-12-06 13:00:00.123 │ Scheduler: Start task `Daily`");
    }

    [Fact]
    public void Alas_DownloadsCnFullPackage_AndQueueRunsSchedulerUntilIdle()
    {
        var alas = LoadCatalog().Single(m => m.Id == "alas");

        var sources = alas.GetDownloadSources();
        Assert.Equal(new[] { DownloadSourceType.GitHubRelease }, sources.Select(s => s.Type));
        Assert.Equal("LmeSzinc/AzurLaneAutoScript", sources[0].Repo);

        var assets = new List<GitHubReleaseService.GitHubAssetDto>
        {
            new() { Name = "AlasApp_0.4.13_full.7z" },
            new() { Name = "AlasApp_0.4.13_fullcn.7z" }
        };
        Assert.Equal("AlasApp_0.4.13_fullcn.7z", GitHubReleaseService.SelectBestAsset(assets, sources[0].AssetPattern)!.Name);
        Assert.Equal("AlasApp_0.4.13_full.7z", GitHubReleaseService.SelectBestAsset(assets.Take(1).ToList(), sources[0].AssetPattern)!.Name);

        // Start opens the Alas GUI; the button run never stops on the idle log line.
        Assert.Equal("Alas.exe", alas.Executable);
        Assert.Null(alas.CompletionLogPattern);
        Assert.False(alas.SupportsChildSession);

        var queued = ManifestService.CreateQueueRunManifest(alas);
        Assert.Equal("toolkit/python.exe", queued.Executable);
        Assert.Equal("-u alas.py", queued.Arguments);
        Assert.NotNull(queued.CompletionLogPattern);

        // alas.py runs from the install root, not from toolkit\.
        var installDir = _paths.ResolveInstallDirectory(queued);
        Assert.Equal(installDir, _paths.ResolveWorkingDirectory(queued));

        var pattern = new System.Text.RegularExpressions.Regex(queued.CompletionLogPattern!);
        Assert.Matches(pattern, "2026-12-06 13:00:00.123 | INFO | Wait until 2026-12-07 00:00:00 for task `Commission`");
        Assert.DoesNotMatch(pattern, "2026-12-06 13:00:00.123 | INFO | Scheduler: Start task `Commission`");
    }

    [Fact]
    public void Aalc_Downloads7zPackage_AndQueueStartsTasksThenExitsGameAndAalc()
    {
        var aalc = LoadCatalog().Single(m => m.Id == "aalc");

        var sources = aalc.GetDownloadSources();
        Assert.Equal(new[] { DownloadSourceType.MirrorChyan, DownloadSourceType.GitHubRelease }, sources.Select(s => s.Type));
        Assert.Equal("AALC", sources[0].ResourceId);
        Assert.Equal(".7z", sources[0].PackageExtension);
        Assert.Equal("KIYI671/AhabAssistantLimbusCompany", sources[1].Repo);

        var assets = new List<GitHubReleaseService.GitHubAssetDto>
        {
            new() { Name = "Source code.zip" },
            new() { Name = "AALC_V1.6.2.7z" }
        };
        Assert.Equal("AALC_V1.6.2.7z", GitHubReleaseService.SelectBestAsset(assets, sources[1].AssetPattern)!.Name);

        // AALC.exe asks for elevation itself and relaunches when it lacks it, which would end the queued
        // process at once; the game is started through Steam, so Child Session uses SteamChildSessionHandoff (#13).
        Assert.True(aalc.RequiresAdmin);
        Assert.True(aalc.SupportsChildSession);
        Assert.True(aalc.UsesSteam);
        Assert.Equal(ExecutionSessionMode.MainDesktop, aalc.DefaultSessionMode);
        Assert.Equal("LimbusCompany.exe", aalc.GameWindow!.Process);

        // "start" runs the selected tasks; "--exit 6" closes the game and AALC once they finish.
        Assert.Equal("AALC.exe", aalc.Executable);
        var queued = ManifestService.CreateQueueRunManifest(aalc);
        Assert.Equal("AALC.exe", queued.Executable);
        Assert.Equal("start --exit 6", queued.Arguments);
        Assert.Null(queued.CompletionLogPattern);
    }

    [Fact]
    public async Task Coordinator_StopsRunOnCompletionLine_AndCountsItAsSuccess()
    {
        using var runner = new MainDesktopScriptRunner(_paths, _logs, new Win32ProcessJobFactory());
        var coordinator = new ScriptExecutionCoordinator(new IScriptSessionRunner[] { runner }, _logs);
        var manifest = new ScriptManifest
        {
            Id = "idle-demo",
            Name = "Idle demo",
            InstallDirectory = Environment.SystemDirectory,
            Executable = "cmd.exe",
            QueueArguments = "/c echo working & echo Wait until 2026-12-07 04:00:00 for task Daily & ping -n 60 127.0.0.1 >nul & exit /b 3",
            QueueCompletionPattern = @"Wait until \d{4}-\d{2}-\d{2}"
        };

        var watch = Stopwatch.StartNew();
        var result = await coordinator.RunAsync(ManifestService.CreateQueueRunManifest(manifest), ExecutionSessionMode.MainDesktop);

        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), $"took {watch.Elapsed}");
        Assert.False(result.WasCancelled);
        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public async Task Coordinator_StopWithoutCompletionLine_StaysCancelled()
    {
        using var runner = new MainDesktopScriptRunner(_paths, _logs, new Win32ProcessJobFactory());
        var coordinator = new ScriptExecutionCoordinator(new IScriptSessionRunner[] { runner }, _logs);
        var manifest = new ScriptManifest
        {
            Id = "busy-demo",
            Name = "Busy demo",
            InstallDirectory = Environment.SystemDirectory,
            Executable = "cmd.exe",
            QueueArguments = "/c echo still working & ping -n 60 127.0.0.1 >nul",
            QueueCompletionPattern = @"Wait until \d{4}-\d{2}-\d{2}"
        };

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        var result = await coordinator.RunAsync(ManifestService.CreateQueueRunManifest(manifest), ExecutionSessionMode.MainDesktop, cancellationToken: cts.Token);

        Assert.True(result.WasCancelled);
    }

    public void Dispose()
    {
        _logs.Dispose();
        try { Directory.Delete(_tempRoot, recursive: true); } catch { }
    }
}
