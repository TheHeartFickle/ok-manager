using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;

namespace ScriptManager.Tests;

public sealed class CustomScriptTests : IDisposable
{
    private readonly string _tempRoot;

    public CustomScriptTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ScriptManagerTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { }
    }

    private string WriteFile(string relativePath, string content = "")
    {
        var path = Path.Combine(_tempRoot, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private sealed class FakeShortcutResolver(ShortcutInfo? info) : IShortcutResolver
    {
        public ShortcutInfo? Resolve(string lnkPath) => info;
    }

    // ---- filling in the form ----

    [Fact]
    public void AutoFill_UsesScriptFolderAsWorkingDirectory_AndFileNameAsName()
    {
        var script = WriteFile(@"tools\daily-farm.bat", "@echo off");

        var fill = CustomScriptService.AutoFill(script, null, out var error);

        Assert.Null(error);
        Assert.NotNull(fill);
        Assert.Equal(script, fill!.ScriptPath);
        Assert.Equal(Path.GetDirectoryName(script), fill.WorkingDirectory);
        Assert.Equal("daily-farm", fill.Name);
        Assert.Equal(string.Empty, fill.Arguments);
    }

    [Fact]
    public void AutoFill_GenericFileName_UsesFolderName()
    {
        var script = WriteFile(@"StarRailHelper\main.py", "print('hi')");

        var fill = CustomScriptService.AutoFill(script, null, out _);

        Assert.Equal("StarRailHelper", fill!.Name);
    }

    [Fact]
    public void AutoFill_Shortcut_TakesTargetArgumentsAndStartInFolder()
    {
        var target = WriteFile(@"app\run.ps1", "Write-Output hi");
        var startIn = Path.Combine(_tempRoot, "data");
        Directory.CreateDirectory(startIn);
        var lnk = WriteFile(@"My Farm.lnk");
        var resolver = new FakeShortcutResolver(new ShortcutInfo(lnk, target, startIn, "--daily --fast"));

        var fill = CustomScriptService.AutoFill(lnk, resolver, out var error);

        Assert.Null(error);
        Assert.Equal(target, fill!.ScriptPath);
        Assert.Equal("--daily --fast", fill.Arguments);
        Assert.Equal(startIn, fill.WorkingDirectory);
        Assert.Equal("My Farm", fill.Name);
    }

    [Fact]
    public void AutoFill_UnsupportedFile_ReturnsError()
    {
        var file = WriteFile("notes.txt", "x");

        Assert.Null(CustomScriptService.AutoFill(file, null, out var error));
        Assert.False(string.IsNullOrEmpty(error));
    }

    [Fact]
    public void GameProcessFromExecutable_IsTheFileName()
    {
        Assert.Equal("StarRail.exe", CustomScriptService.GameProcessFromExecutable(@"D:\Games\Star Rail\Game\StarRail.exe"));
    }

    [Fact]
    public void NewId_HasPrefix_AndAvoidsTakenIds()
    {
        var id = CustomScriptService.NewId(new[] { "okww", "maa" });

        Assert.StartsWith(CustomScriptService.IdPrefix, id);
        Assert.Equal(CustomScriptService.IdPrefix.Length + 8, id.Length);
        Assert.True(CustomScriptService.IsCustomId(id));
        Assert.False(CustomScriptService.IsCustomId("okww"));
    }

    // ---- validation ----

    [Fact]
    public void Validate_RejectsMissingNameFileAndBadPattern()
    {
        var script = WriteFile("a.bat", "@echo off");

        Assert.Null(CustomScriptService.Validate(new CustomProjectDefinition { Id = "custom-1", Name = "A", ScriptPath = script }));
        Assert.NotNull(CustomScriptService.Validate(new CustomProjectDefinition { Id = "custom-1", Name = " ", ScriptPath = script }));
        Assert.NotNull(CustomScriptService.Validate(new CustomProjectDefinition { Id = "custom-1", Name = "A", ScriptPath = script + ".missing" }));
        Assert.NotNull(CustomScriptService.Validate(new CustomProjectDefinition { Id = "custom-1", Name = "A", ScriptPath = script, CompletionPattern = "(unclosed" }));
        Assert.NotNull(CustomScriptService.Validate(new CustomProjectDefinition { Id = "custom-1", Name = "A", ScriptPath = script, WorkingDirectory = Path.Combine(_tempRoot, "nope") }));
    }

    [Fact]
    public void CatalogManifest_CannotUseCustomSource()
    {
        Assert.NotNull(ManifestService.ValidateSource(new DownloadSource { Type = DownloadSourceType.Custom }));
    }

    // ---- manifest and game tracking ----

    [Fact]
    public void CreateManifest_TracksGameLikeBuiltInProjects()
    {
        var script = WriteFile(@"farm\go.cmd", "@echo off");
        var icon = WriteFile(@"icons\farm.png", "png");
        var definition = new CustomProjectDefinition
        {
            Id = "custom-abcd1234",
            Name = "Farm",
            ScriptPath = script,
            Arguments = "--all",
            GameProcess = "StarRail.exe",
            GameTitle = "崩坏：星穹铁道",
            CompletionPattern = "All done",
            IconPath = icon
        };

        var manifest = CustomScriptService.CreateManifest(definition);

        Assert.Equal(DownloadSourceType.Custom, manifest.Source.Type);
        Assert.Equal("StarRail.exe", manifest.GameWindow!.Process);
        Assert.Equal("崩坏：星穹铁道", manifest.GameWindow.Title);
        Assert.Equal("All done", manifest.QueueCompletionPattern);
        Assert.Equal(icon, manifest.IconPath);
        Assert.True(manifest.SupportsChildSession);
        Assert.Null(manifest.WorkingDirectory);

        // A run's game processes are recognized by the same tracker as built-in projects.
        var processes = new List<JobProcessInfo>
        {
            new(10, 1, script),
            new(20, 10, @"D:\Games\Star Rail\Game\StarRail.exe")
        };
        Assert.Equal(new HashSet<int> { 20 }, GameProcessTree.Find(processes, manifest.GameWindow.Process));
    }

    [Fact]
    public void CreateManifest_WithoutGame_HasNoGameWindow()
    {
        var script = WriteFile("x.exe", "MZ");
        var manifest = CustomScriptService.CreateManifest(new CustomProjectDefinition { Id = "custom-1", Name = "X", ScriptPath = script, GameProcess = " " });

        Assert.Null(manifest.GameWindow);
    }

    // ---- launching ----

    [Fact]
    public void ResolveLaunch_Exe_RunsDirectly()
    {
        var launch = CustomScriptService.ResolveLaunch(@"C:\Tools\farm.exe", "--x", @"C:\Tools");

        Assert.Equal(@"C:\Tools\farm.exe", launch.ExecutablePath);
        Assert.Equal("--x", launch.Arguments);
        Assert.Null(launch.Error);
    }

    [Fact]
    public void ResolveLaunch_Batch_RunsThroughCmdWithQuotedPath()
    {
        var launch = CustomScriptService.ResolveLaunch(@"C:\My Tools\farm.bat", "\"a b\" c", @"C:\My Tools");

        Assert.Equal(Path.Combine(Environment.SystemDirectory, "cmd.exe"), launch.ExecutablePath);
        Assert.Equal("/d /s /c \"\"C:\\My Tools\\farm.bat\" \"a b\" c\"", launch.Arguments);
    }

    [Fact]
    public void ResolveLaunch_PowerShell_BypassesExecutionPolicy()
    {
        var launch = CustomScriptService.ResolveLaunch(@"C:\T\farm.ps1", "-Fast", @"C:\T");

        Assert.EndsWith(@"WindowsPowerShell\v1.0\powershell.exe", launch.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"C:\\T\\farm.ps1\" -Fast", launch.Arguments);
    }

    [Fact]
    public void ResolveLaunch_Python_PrefersVirtualEnvironmentAboveScript()
    {
        var venvPython = WriteFile(@"proj\.venv\Scripts\python.exe", "MZ");
        var script = WriteFile(@"proj\src\bot\main.py", "print(1)");

        var launch = CustomScriptService.ResolveLaunch(script, "--once", Path.GetDirectoryName(script)!, pathVariable: string.Empty);

        Assert.Equal(venvPython, launch.ExecutablePath);
        Assert.Equal($"-X utf8 -u \"{script}\" --once", launch.Arguments);
        Assert.Equal("utf-8", launch.EnvironmentVariables!["PYTHONIOENCODING"]);
        Assert.Null(launch.Error);
    }

    [Fact]
    public void ResolveLaunch_Python_UsesPyLauncherOnPath_SkippingStoreStubs()
    {
        var stubDir = Path.Combine(_tempRoot, "WindowsApps");
        WriteFile(@"WindowsApps\py.exe", "stub");
        var realDir = Path.Combine(_tempRoot, "Python");
        var py = WriteFile(@"Python\py.exe", "MZ");
        var script = WriteFile(@"solo\farm.py", "print(1)");

        var launch = CustomScriptService.ResolveLaunch(script, string.Empty, _tempRoot, pathVariable: $"{stubDir};{realDir}");

        Assert.Equal(py, launch.ExecutablePath);
        Assert.StartsWith("-3 -X utf8 -u ", launch.Arguments);
    }

    [Fact]
    public void ResolveLaunch_Python_NotFound_ReportsError()
    {
        var script = WriteFile(@"solo\farm.py", "print(1)");

        var launch = CustomScriptService.ResolveLaunch(script, string.Empty, _tempRoot, pathVariable: string.Empty);

        Assert.False(string.IsNullOrEmpty(launch.Error));
    }

    [Fact]
    public void AppPaths_ResolveLaunch_RoutesCustomScriptsAndUsesScriptFolder()
    {
        var script = WriteFile(@"my tools\farm.ps1", "Write-Output hi");
        var manifest = CustomScriptService.CreateManifest(new CustomProjectDefinition { Id = "custom-1", Name = "Farm", ScriptPath = script });
        var paths = new AppPaths(_tempRoot);

        var launch = paths.ResolveLaunch(manifest);

        Assert.EndsWith("powershell.exe", launch.ExecutablePath, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(Path.GetDirectoryName(script), launch.WorkingDirectory);
        Assert.Equal(script, paths.ResolveExecutablePath(manifest));
    }

    [Theory]
    [InlineData("farm.bat", "@echo off\r\necho custom-bat-ran %1\r\n")]
    [InlineData("farm.ps1", "Write-Output \"custom-ps1-ran $($args[0])\"")]
    public async Task MainDesktopRunner_RunsCustomScript(string fileName, string content)
    {
        var script = WriteFile(Path.Combine("with space", fileName), content);
        var manifest = CustomScriptService.CreateManifest(new CustomProjectDefinition
        {
            Id = "custom-run",
            Name = "Run",
            ScriptPath = script,
            Arguments = "hello"
        });
        var paths = new AppPaths(_tempRoot);
        using var logs = new LogHubService(paths);
        using var runner = new MainDesktopScriptRunner(paths, logs, new Win32ProcessJobFactory());
        var captured = new List<LogEntry>();
        logs.EntryLogged += e => { lock (captured) captured.Add(e); };

        var result = await runner.RunAsync(manifest);

        Assert.Equal(0, result.ExitCode);
        lock (captured)
            Assert.Contains(captured, e => e.Level == LogLevelKind.StdOut && e.Message.Contains("ran hello"));
    }

    // ---- saved state ----

    [Fact]
    public async Task State_SavesAndLoadsCustomProjects()
    {
        var paths = new AppPaths(_tempRoot);
        var store = new StateStoreService(paths);
        var state = new AppState();
        state.CustomProjects.Add(new CustomProjectDefinition
        {
            Id = "custom-1234abcd",
            Name = "Farm",
            ScriptPath = @"C:\Tools\farm.py",
            GameProcess = "YuanShen.exe"
        });
        state.AddedProjectIds.Add("custom-1234abcd");

        await store.SaveAsync(state);
        var loaded = store.Load();

        var custom = Assert.Single(loaded.CustomProjects);
        Assert.Equal("Farm", custom.Name);
        Assert.Equal("YuanShen.exe", custom.GameProcess);

        var copy = new AppState();
        copy.CopyFrom(loaded);
        Assert.Equal("custom-1234abcd", Assert.Single(copy.CustomProjects).Id);
        Assert.NotSame(loaded.CustomProjects[0], copy.CustomProjects[0]);
    }

    [Fact]
    public void IconExtractor_SavesPngForExe_AndSkipsScripts()
    {
        var png = Path.Combine(_tempRoot, "icons", "cmd.png");
        Assert.True(ExecutableIconExtractor.TrySave(Path.Combine(Environment.SystemDirectory, "notepad.exe"), png));
        Assert.True(new FileInfo(png).Length > 0);

        Assert.False(ExecutableIconExtractor.TrySave(WriteFile("a.bat", "@echo off"), Path.Combine(_tempRoot, "icons", "bat.png")));
    }
}
