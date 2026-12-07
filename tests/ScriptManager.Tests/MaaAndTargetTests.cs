using System.Text.Json.Nodes;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Core.Services.RunAdapters;

namespace ScriptManager.Tests;

public sealed class MaaAndTargetTests : IDisposable
{
    private readonly string _tempDir;

    public MaaAndTargetTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"okm-maa-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
                Directory.Delete(_tempDir, recursive: true);
        }
        catch { }
    }

    [Fact]
    public void TryReadMaaVersion_ReadsProductVersionOfMaaDll_WithoutBuildMetadata()
    {
        Assert.Null(ReleaseResolverService.TryReadMaaVersion(_tempDir));

        // Any assembly stamped with a product version stands in for MAA.dll.
        var source = typeof(ReleaseResolverService).Assembly.Location;
        File.Copy(source, Path.Combine(_tempDir, "MAA.dll"));
        var expected = System.Diagnostics.FileVersionInfo.GetVersionInfo(source).ProductVersion!.Split('+')[0].Trim();

        Assert.Equal(expected, ReleaseResolverService.TryReadMaaVersion(_tempDir));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "ScriptManager.sln")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not locate ScriptManager.sln");
    }

    [Fact]
    public void MaaManifest_LoadsWithEmulatorAndMaaAdapter()
    {
        var paths = new AppPaths(FindRepoRoot());
        var service = new ManifestService(paths);
        var result = service.LoadAll();

        Assert.Empty(result.Errors);
        var maa = Assert.Single(result.Manifests, m => m.Id == "maa");
        Assert.Equal(ScriptAppAdapter.Maa, maa.AppAdapter);
        Assert.True(maa.SupportsDesktop);
        Assert.True(maa.SupportsChildSession);
        Assert.True(maa.SupportsEmulator);
        // Existing emulator queues must not gain a PC client run.
        Assert.False(maa.DesktopTargetEnabledByDefault);

        var sources = maa.GetDownloadSources();
        Assert.Contains(sources, s => s.Type == DownloadSourceType.MirrorChyan && s.ResourceId == "MAA");
        Assert.Contains(sources, s => s.Type == DownloadSourceType.GitHubRelease && s.Repo == "MaaAssistantArknights/MaaAssistantArknights");
    }

    [Fact]
    public void ManifestValidation_RejectsNeitherDesktopNorEmulator()
    {
        var manifest = new ScriptManifest
        {
            Id = "invalid",
            Name = "Invalid",
            Executable = "app.exe",
            Source = new DownloadSource { Type = DownloadSourceType.GitHubRelease, Repo = "a/b" },
            SupportsDesktop = false,
            SupportsEmulator = false
        };

        var err = ManifestService.Validate(manifest);
        Assert.NotNull(err);
        Assert.Contains("supportsDesktop", err);
    }

    [Fact]
    public async Task MaaRunAdapter_PatchesDualConfigsAndRestoresOnlyTouchedKeys()
    {
        var installDir = Path.Combine(_tempDir, "maa");
        var configDir = Path.Combine(installDir, "config");
        Directory.CreateDirectory(configDir);

        var guiJsonPath = Path.Combine(configDir, "gui.json");
        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");

        await File.WriteAllTextAsync(guiJsonPath, """
        {
          "Global": {
            "Current": "MainAcc",
            "Theme": "Dark"
          },
          "Configurations": {
            "MainAcc": {
              "Connect.Address": "127.0.0.1:5555",
              "Start.RunDirectly": "False",
              "MainFunction.PostActions": "0",
              "CustomUserKey": "keep-me"
            }
          }
        }
        """);

        await File.WriteAllTextAsync(guiNewJsonPath, """
        {
          "Current": "MainAcc",
          "Configurations": {
            "MainAcc": {
              "Gui": {
                "ConnectSettings": {
                  "Address": "127.0.0.1:5555"
                },
                "StartUpSettings": {
                  "RunDirectly": false,
                  "StartEmulator": true
                },
                "PostActions": 0
              }
            }
          }
        }
        """);

        var manifest = new ScriptManifest
        {
            Id = "maa",
            Name = "MAA",
            Executable = "MAA.exe",
            AppAdapter = ScriptAppAdapter.Maa,
            SupportsDesktop = false,
            SupportsEmulator = true
        };

        var emu = new EmulatorInstanceInfo(
            "mumu:test", EmulatorType.MuMu, "MuMu模拟器", @"C:\MuMu\shell\MuMuManager.exe",
            "2", "明日方舟小号", EmulatorInstanceStatus.Online, "127.0.0.1:16448");

        var adapter = new MaaRunAdapter();
        using (var prepared = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Emulator(emu), null, isQueueRun: true))
        {
            var patchedGui = JsonNode.Parse(await File.ReadAllTextAsync(guiJsonPath))!.AsObject();
            var cfg = patchedGui["Configurations"]!["MainAcc"]!.AsObject();
            Assert.Equal("127.0.0.1:16448", cfg["Connect.Address"]!.GetValue<string>());
            Assert.Equal("True", cfg["Start.RunDirectly"]!.GetValue<string>());
            Assert.Equal("False", cfg["Start.OpenEmulatorAfterLaunch"]!.GetValue<string>());
            Assert.Equal("8", cfg["MainFunction.PostActions"]!.GetValue<string>());
            Assert.Equal("keep-me", cfg["CustomUserKey"]!.GetValue<string>());

            var patchedNew = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!.AsObject();
            var newGui = patchedNew["Configurations"]!["MainAcc"]!["Gui"]!.AsObject();
            Assert.Equal("127.0.0.1:16448", newGui["ConnectSettings"]!["Address"]!.GetValue<string>());
            Assert.True(newGui["StartUpSettings"]!["RunDirectly"]!.GetValue<bool>());
            Assert.False(newGui["StartUpSettings"]!["StartEmulator"]!.GetValue<bool>());
            Assert.Equal(8, newGui["PostActions"]!.GetValue<int>());

            // Simulate MAA writing runtime progress into gui.json while running.
            cfg["LastRunTimestamp"] = "2026-12-02T00:00:00Z";
            await File.WriteAllTextAsync(guiJsonPath, patchedGui.ToJsonString());
        }

        // After Dispose: injected keys are restored, but MAA's runtime write is preserved!
        var restoredGui = JsonNode.Parse(await File.ReadAllTextAsync(guiJsonPath))!.AsObject();
        var restoredCfg = restoredGui["Configurations"]!["MainAcc"]!.AsObject();
        Assert.Equal("127.0.0.1:5555", restoredCfg["Connect.Address"]!.GetValue<string>());
        Assert.Equal("False", restoredCfg["Start.RunDirectly"]!.GetValue<string>());
        Assert.Equal("0", restoredCfg["MainFunction.PostActions"]!.GetValue<string>());
        Assert.Null(restoredCfg["Start.OpenEmulatorAfterLaunch"]);
        Assert.Equal("2026-12-02T00:00:00Z", restoredCfg["LastRunTimestamp"]!.GetValue<string>());

        var restoredNew = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!.AsObject();
        var restoredNewGui = restoredNew["Configurations"]!["MainAcc"]!["Gui"]!.AsObject();
        Assert.Equal("127.0.0.1:5555", restoredNewGui["ConnectSettings"]!["Address"]!.GetValue<string>());
        Assert.False(restoredNewGui["StartUpSettings"]!["RunDirectly"]!.GetValue<bool>());
        Assert.True(restoredNewGui["StartUpSettings"]!["StartEmulator"]!.GetValue<bool>());
        Assert.Equal(0, restoredNewGui["PostActions"]!.GetValue<int>());
    }

    [Theory]
    [InlineData(ExecutionSessionMode.ChildSession)]
    [InlineData(ExecutionSessionMode.MainDesktop)]
    public async Task MaaRunAdapter_DesktopTargetSwitchesToPcClientAndRunsElevated(ExecutionSessionMode mode)
    {
        var installDir = Path.Combine(_tempDir, $"maa-pc-{mode}");
        var configDir = Path.Combine(installDir, "config");
        Directory.CreateDirectory(configDir);
        var clientPath = Path.Combine(_tempDir, "Arknights.exe");
        await File.WriteAllTextAsync(clientPath, "");

        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");
        var original = JsonNode.Parse($$"""
        {
          "Current": "Default",
          "Configurations": {
            "Default": {
              "Gui": {
                "ConnectSettings": { "Config": 2, "Address": "127.0.0.1:16384" },
                "StartUpSettings": { "RunDirectly": false, "StartEmulator": true, "StartPcClient": false, "PcClientPath": {{System.Text.Json.JsonSerializer.Serialize(clientPath)}} },
                "PostActions": 0
              }
            }
          }
        }
        """)!.ToJsonString();
        await File.WriteAllTextAsync(guiNewJsonPath, original);

        var manifest = new ScriptManifest
        {
            Id = "maa",
            Name = "MAA",
            Executable = "MAA.exe",
            AppAdapter = ScriptAppAdapter.Maa,
            SupportsDesktop = true,
            SupportsChildSession = true,
            SupportsEmulator = true
        };

        var adapter = new MaaRunAdapter(() => null);
        using (var prepared = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Desktop(mode), null, isQueueRun: true))
        {
            var gui = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!;
            Assert.Equal(8, gui["ConnectSettings"]!["Config"]!.GetValue<int>());
            Assert.Equal("127.0.0.1:16384", gui["ConnectSettings"]!["Address"]!.GetValue<string>());
            Assert.True(gui["StartUpSettings"]!["RunDirectly"]!.GetValue<bool>());
            Assert.False(gui["StartUpSettings"]!["StartEmulator"]!.GetValue<bool>());
            Assert.True(gui["StartUpSettings"]!["StartPcClient"]!.GetValue<bool>());
            Assert.Equal(8, gui["PostActions"]!.GetValue<int>());

            Assert.True(prepared.Manifest.RequiresAdmin);
            Assert.Equal("Arknights.exe", prepared.Manifest.GameWindow!.Process);
            Assert.False(manifest.RequiresAdmin);
            Assert.Null(manifest.GameWindow);
        }

        var restored = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!;
        Assert.Equal(2, restored["ConnectSettings"]!["Config"]!.GetValue<int>());
        Assert.False(restored["StartUpSettings"]!["RunDirectly"]!.GetValue<bool>());
        Assert.True(restored["StartUpSettings"]!["StartEmulator"]!.GetValue<bool>());
        Assert.False(restored["StartUpSettings"]!["StartPcClient"]!.GetValue<bool>());
        Assert.Equal(0, restored["PostActions"]!.GetValue<int>());
    }

    [Fact]
    public async Task MaaRunAdapter_FillsMissingPcClientPathAndKeepsIt()
    {
        var installDir = Path.Combine(_tempDir, "maa-pc-detect");
        var configDir = Path.Combine(installDir, "config");
        Directory.CreateDirectory(configDir);
        var gameDir = Path.Combine(_tempDir, "Hypergryph Launcher", "games", "Arknights");
        Directory.CreateDirectory(gameDir);
        var clientPath = Path.Combine(gameDir, "Arknights.exe");
        await File.WriteAllTextAsync(clientPath, "");

        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");
        await File.WriteAllTextAsync(guiNewJsonPath, """
        { "Current": "Default", "Configurations": { "Default": { "Gui": { "StartUpSettings": { "PcClientPath": "D:/gone/Arknights.exe", "StartPcClient": false } } } } }
        """);

        var manifest = new ScriptManifest
        {
            Id = "maa",
            Name = "MAA",
            Executable = "MAA.exe",
            AppAdapter = ScriptAppAdapter.Maa,
            SupportsDesktop = true,
            SupportsChildSession = true,
            SupportsEmulator = true
        };

        var adapter = new MaaRunAdapter(() => clientPath);
        using (await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Desktop(ExecutionSessionMode.ChildSession), null, isQueueRun: true))
        {
            var startUp = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!["StartUpSettings"]!;
            Assert.Equal(clientPath, startUp["PcClientPath"]!.GetValue<string>());
            Assert.True(startUp["StartPcClient"]!.GetValue<bool>());
        }

        // The found path stays, like one chosen in MAA; the run-only switch is restored.
        var restored = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!["StartUpSettings"]!;
        Assert.Equal(clientPath, restored["PcClientPath"]!.GetValue<string>());
        Assert.False(restored["StartPcClient"]!.GetValue<bool>());

        // The launcher folder (registry InstallLocation) and an uninstaller value both lead to the client.
        var launcherDir = Path.Combine(_tempDir, "Hypergryph Launcher");
        Assert.Equal(clientPath, ArknightsPcClientLocator.FromCandidates([Path.Combine(_tempDir, "nothing"), launcherDir]));
        Assert.Equal(launcherDir, ArknightsPcClientLocator.DirectoryOfExecutable($"\"{Path.Combine(launcherDir, "uninst.exe")}\",0"));
    }

    [Fact]
    public async Task MaaRunAdapter_EmulatorTargetLeavesPcMode()
    {
        var installDir = Path.Combine(_tempDir, "maa-emu-from-pc");
        var configDir = Path.Combine(installDir, "config");
        Directory.CreateDirectory(configDir);
        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");
        await File.WriteAllTextAsync(guiNewJsonPath, """
        { "Current": "Default", "Configurations": { "Default": { "Gui": { "ConnectSettings": { "Config": 8 } } } } }
        """);

        var manifest = new ScriptManifest
        {
            Id = "maa",
            Name = "MAA",
            Executable = "MAA.exe",
            AppAdapter = ScriptAppAdapter.Maa,
            SupportsEmulator = true
        };
        var emu = new EmulatorInstanceInfo(
            "mumu:test", EmulatorType.MuMu, "MuMu模拟器", @"C:\MuMu\shell\MuMuManager.exe",
            "0", "明日方舟", EmulatorInstanceStatus.Online, "127.0.0.1:16384");

        var adapter = new MaaRunAdapter();
        using (var prepared = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Emulator(emu), null, isQueueRun: true))
        {
            var gui = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!;
            Assert.Equal(0, gui["ConnectSettings"]!["Config"]!.GetValue<int>());
            Assert.False(prepared.Manifest.RequiresAdmin);
        }

        var restored = JsonNode.Parse(await File.ReadAllTextAsync(guiNewJsonPath))!["Configurations"]!["Default"]!["Gui"]!;
        Assert.Equal(8, restored["ConnectSettings"]!["Config"]!.GetValue<int>());
    }

    [Fact]
    public async Task MaaRunAdapter_ManualLaunchDoesNotTouchConfig()
    {
        var installDir = Path.Combine(_tempDir, "maa-manual");
        var configDir = Path.Combine(installDir, "config");
        Directory.CreateDirectory(configDir);

        var guiJsonPath = Path.Combine(configDir, "gui.json");
        var original = """{"Global":{"Current":"Default"},"Configurations":{"Default":{"Start.RunDirectly":"False"}}}""";
        await File.WriteAllTextAsync(guiJsonPath, original);

        var manifest = new ScriptManifest
        {
            Id = "maa",
            Name = "MAA",
            Executable = "MAA.exe",
            AppAdapter = ScriptAppAdapter.Maa,
            SupportsDesktop = false,
            SupportsEmulator = true
        };

        var adapter = new MaaRunAdapter();
        using var prepared = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Desktop(ExecutionSessionMode.MainDesktop), null, isQueueRun: false);

        Assert.Equal(original, await File.ReadAllTextAsync(guiJsonPath));
    }

    [Fact]
    public async Task MaaFrameworkAdapter_ReadsInterfaceAndPatchesPiConfigForHybridTargets()
    {
        var installDir = Path.Combine(_tempDir, "maafw-app");
        var configDir = Path.Combine(installDir, "config");
        var emuDir = Path.Combine(_tempDir, "mumu", "shell");
        Directory.CreateDirectory(configDir);
        Directory.CreateDirectory(emuDir);

        var fakeAdb = Path.Combine(emuDir, "adb.exe");
        await File.WriteAllTextAsync(fakeAdb, "");

        await File.WriteAllTextAsync(Path.Combine(installDir, "interface.json"), """
        {
          "name": "MaaSample",
          "version": "1.2.3",
          "controller": [
            { "name": "安卓端", "type": "Adb" },
            { "name": "PC 端", "type": "Win32" }
          ],
          "resource": [
            { "name": "官服" }
          ],
          "task": [
            { "name": "日常", "entry": "Daily" }
          ]
        }
        """);

        var piConfigPath = Path.Combine(configDir, "maa_pi_config.json");
        await File.WriteAllTextAsync(piConfigPath, """
        {
          "controller": { "name": "PC 端", "type": "Win32" },
          "adb": { "adb_path": "old-adb.exe", "address": "127.0.0.1:5555" },
          "resource": "官服"
        }
        """);

        var iface = MaaFrameworkInterfaceReader.TryRead(installDir);
        Assert.NotNull(iface);
        Assert.True(iface!.SupportsAdb);
        Assert.True(iface.SupportsWin32);
        Assert.Equal("安卓端", iface.FindControllerName("Adb"));
        Assert.Equal("PC 端", iface.FindControllerName("Win32"));

        var manifest = new ScriptManifest
        {
            Id = "maafw-sample",
            Name = "MaaSample",
            Executable = "MaaPiCli.exe",
            Arguments = "-d --addr {adbAddress} --ctrl {controllerType}",
            AppAdapter = ScriptAppAdapter.MaaFramework,
            SupportsDesktop = true,
            SupportsChildSession = true,
            SupportsEmulator = true
        };

        var emu = new EmulatorInstanceInfo(
            "mumu:1", EmulatorType.MuMu, "MuMu模拟器", Path.Combine(emuDir, "MuMuManager.exe"),
            "1", "MuMu #1", EmulatorInstanceStatus.Online, "127.0.0.1:16416");

        var adapter = new MaaFrameworkRunAdapter();

        // 1. Emulator target
        using (var prepared = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Emulator(emu), null, isQueueRun: true))
        {
            Assert.Equal("-d --addr 127.0.0.1:16416 --ctrl Adb", prepared.ArgumentsOverride);

            var patched = JsonNode.Parse(await File.ReadAllTextAsync(piConfigPath))!.AsObject();
            Assert.Equal("Adb", patched["controller"]!["type"]!.GetValue<string>());
            Assert.Equal("安卓端", patched["controller"]!["name"]!.GetValue<string>());
            Assert.Equal("127.0.0.1:16416", patched["adb"]!["address"]!.GetValue<string>());
            Assert.Equal(fakeAdb, patched["adb"]!["adb_path"]!.GetValue<string>());
        }

        // Restored after dispose
        var restored = JsonNode.Parse(await File.ReadAllTextAsync(piConfigPath))!.AsObject();
        Assert.Equal("Win32", restored["controller"]!["type"]!.GetValue<string>());
        Assert.Equal("127.0.0.1:5555", restored["adb"]!["address"]!.GetValue<string>());
        Assert.Equal("old-adb.exe", restored["adb"]!["adb_path"]!.GetValue<string>());

        // 2. Desktop target
        using (var preparedDesktop = await adapter.PrepareAsync(
            manifest, installDir, ExecutionTarget.Desktop(ExecutionSessionMode.MainDesktop), null, isQueueRun: true))
        {
            Assert.Equal("-d --addr  --ctrl Win32", preparedDesktop.ArgumentsOverride);
            var patched = JsonNode.Parse(await File.ReadAllTextAsync(piConfigPath))!.AsObject();
            Assert.Equal("Win32", patched["controller"]!["type"]!.GetValue<string>());
            Assert.Equal("PC 端", patched["controller"]!["name"]!.GetValue<string>());
        }
    }

    [Fact]
    public async Task StateStore_PersistsDesktopToggleAndSelectedEmulatorKeys()
    {
        var paths = new AppPaths(_tempDir);
        var store = new StateStoreService(paths);

        var state = new AppState();
        state.Scripts["hybrid-app"] = new InstalledScriptState
        {
            ScriptId = "hybrid-app",
            PreferredSessionMode = ExecutionSessionMode.MainDesktop,
            DesktopTargetEnabled = true,
            SelectedEmulatorInstanceKeys = ["mumu:path::0", "mumu:path::1"]
        };

        await store.SaveAsync(state);
        var loaded = store.Load();

        Assert.True(loaded.Scripts.TryGetValue("hybrid-app", out var saved));
        Assert.Equal(ExecutionSessionMode.MainDesktop, saved!.PreferredSessionMode);
        Assert.True(saved.DesktopTargetEnabled);
        Assert.Equal(["mumu:path::0", "mumu:path::1"], saved.SelectedEmulatorInstanceKeys);
    }
}
