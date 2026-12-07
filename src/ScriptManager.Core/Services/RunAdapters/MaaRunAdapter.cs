using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services.RunAdapters;

/// <summary>
/// Run adapter for MaaAssistantArknights (MAA).
/// Mirrors AUTO-MAS's dual-config injection for both <c>config/gui.json</c> and <c>config/gui.new.json</c>:
/// enables <c>RunDirectly</c> and sets <c>PostActions = 8</c> (exit MAA after completion), then restores the
/// touched keys when the run finishes so manual GUI launches remain unaffected.
/// <list type="bullet">
/// <item>Emulator targets: injects the instance's ADB address and disables MAA's own emulator auto-launch.</item>
/// <item>Desktop targets (main desktop or Child Session): switches the connection to MAA's <c>PC</c> mode,
/// which binds the Arknights PC client window, fills in MAA's PC client path when it is missing (kept
/// afterwards, like a path chosen in MAA), lets MAA open the client, and runs MAA as administrator, which
/// PC mode requires.</item>
/// </list>
/// </summary>
public sealed class MaaRunAdapter : IScriptRunAdapter
{
    private const string LogSource = "MAA 适配";
    private const int PostActionExitSoftware = 8;

    /// <summary>MAA's <c>ConnectConfig.PC</c>: bind the PC client window instead of connecting over ADB.</summary>
    internal const string PcConnectConfigName = "PC";
    internal const int PcConnectConfigValue = 8;

    private readonly Func<string?> _locatePcClient;

    /// <param name="locatePcClient">Finds Arknights.exe when MAA has no valid PC client path; defaults to
    /// <see cref="ArknightsPcClientLocator.Locate"/>.</param>
    public MaaRunAdapter(Func<string?>? locatePcClient = null)
    {
        _locatePcClient = locatePcClient ?? ArknightsPcClientLocator.Locate;
    }

    public ScriptAppAdapter AdapterKind => ScriptAppAdapter.Maa;

    public Task<PreparedScriptRun> PrepareAsync(
        ScriptManifest manifest,
        string installDirectory,
        ExecutionTarget target,
        string? argumentsOverride,
        bool isQueueRun,
        LogHubService? logs = null,
        CancellationToken cancellationToken = default)
    {
        // Manual "启动" opens MAA's GUI untouched so the user can configure tasks and settings.
        if (!isQueueRun)
        {
            return Task.FromResult(new PreparedScriptRun(manifest, argumentsOverride));
        }

        if (target.Kind == ExecutionTargetKind.Desktop)
        {
            return Task.FromResult(PreparePcClientRun(manifest, installDirectory, target, argumentsOverride, logs));
        }

        if (target.EmulatorInstance is null)
        {
            return Task.FromResult(new PreparedScriptRun(manifest, argumentsOverride));
        }

        var instance = target.EmulatorInstance;
        var adbAddress = instance.AdbAddress;
        if (string.IsNullOrWhiteSpace(adbAddress) || string.Equals(adbAddress, "未知", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"模拟器「{instance.BrandName} #{instance.Index}」没有有效的 ADB 地址，无法运行 MAA。");
        }

        var configDir = Path.Combine(installDirectory, "config");
        var guiJsonPath = Path.Combine(configDir, "gui.json");
        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");
        var configName = ResolveActiveConfigurationName(guiJsonPath, guiNewJsonPath);
        // A configuration left in PC mode would bind the PC client window instead of the emulator.
        var legacyIsPc = string.Equals(
            ReadString(guiJsonPath, ["Configurations", configName, "Connect.ConnectConfig"]),
            PcConnectConfigName, StringComparison.OrdinalIgnoreCase);
        var guiIsPc = ReadString(guiNewJsonPath, ["Configurations", configName, "Gui", "ConnectSettings", "Config"]) is { } config &&
                      (config == PcConnectConfigValue.ToString() || string.Equals(config, PcConnectConfigName, StringComparison.OrdinalIgnoreCase));

        var activeConfigName = PatchConfigs(
            installDirectory,
            legacy: set =>
            {
                if (legacyIsPc)
                    set("Connect.ConnectConfig", JsonValue.Create("General"));
                set("Connect.Address", JsonValue.Create(adbAddress));
                set("Start.OpenEmulatorAfterLaunch", JsonValue.Create("False"));
            },
            gui: set =>
            {
                if (guiIsPc)
                    set(["ConnectSettings", "Config"], JsonValue.Create(0));
                set(["ConnectSettings", "Address"], JsonValue.Create(adbAddress));
                set(["StartUpSettings", "StartEmulator"], JsonValue.Create(false));
            },
            out var sessions);

        logs?.LogInfo(
            manifest.Id,
            $"已为 MAA 注入模拟器连接配置（方案: {activeConfigName}，ADB: {adbAddress}，完成后自动退出）。",
            LogSource);

        return Task.FromResult(new PreparedScriptRun(manifest, argumentsOverride, CreateCleanup(manifest, sessions, logs)));
    }

    private PreparedScriptRun PreparePcClientRun(
        ScriptManifest manifest,
        string installDirectory,
        ExecutionTarget target,
        string? argumentsOverride,
        LogHubService? logs)
    {
        var configDir = Path.Combine(installDirectory, "config");
        var guiJsonPath = Path.Combine(configDir, "gui.json");
        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");
        var activeConfigName = ResolveActiveConfigurationName(guiJsonPath, guiNewJsonPath);
        var pcClientPath = EnsurePcClientPath(manifest, guiNewJsonPath, activeConfigName, logs);
        var canStartPcClient = pcClientPath is not null;

        PatchConfigs(
            installDirectory,
            legacy: set =>
            {
                set("Connect.ConnectConfig", JsonValue.Create(PcConnectConfigName));
                set("Start.OpenEmulatorAfterLaunch", JsonValue.Create("False"));
            },
            gui: set =>
            {
                set(["ConnectSettings", "Config"], JsonValue.Create(PcConnectConfigValue));
                set(["StartUpSettings", "StartEmulator"], JsonValue.Create(false));
                if (canStartPcClient)
                    set(["StartUpSettings", "StartPcClient"], JsonValue.Create(true));
            },
            out var sessions);

        logs?.LogInfo(
            manifest.Id,
            $"已为 MAA 切换到 PC 端连接（{target.ShortDisplayName}，方案: {activeConfigName}，完成后自动退出）。",
            LogSource);
        if (!canStartPcClient)
        {
            logs?.LogWarning(
                manifest.Id,
                "未找到明日方舟 PC 端（Arknights.exe），MAA 不会自动打开游戏；请在 MAA 的「启动设置」中选择 PC 客户端路径，或确保游戏已在"
                + (target.SessionMode == ExecutionSessionMode.ChildSession ? "子会话" : "主桌面") + "中运行。",
                LogSource);
        }

        // PC mode binds the game window through Win32 input, which MAA only allows when elevated
        // (otherwise it asks to restart itself as administrator and the unattended run is lost).
        var runManifest = ManifestService.Clone(manifest);
        runManifest.RequiresAdmin = true;
        runManifest.GameWindow ??= new GameWindowSpec { Process = ArknightsPcClientLocator.GameExecutableName };

        return new PreparedScriptRun(runManifest, argumentsOverride, CreateCleanup(manifest, sessions, logs));
    }

    /// <summary>
    /// MAA's PC client path when it points at Arknights.exe; otherwise the detected client, saved to MAA's
    /// 启动设置 so MAA can open the game (and the user sees it there). Null when there is no client to open.
    /// </summary>
    private string? EnsurePcClientPath(ScriptManifest manifest, string guiNewJsonPath, string configName, LogHubService? logs)
    {
        string[] keyPath = ["Configurations", configName, "Gui", "StartUpSettings", "PcClientPath"];
        var configured = ReadString(guiNewJsonPath, keyPath);
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured.Trim()))
            return configured.Trim();

        var detected = _locatePcClient();
        if (string.IsNullOrWhiteSpace(detected) || !File.Exists(detected))
            return null;

        // Older MAA (gui.json only) has no PC client setting; a fresh install writes gui.new.json on first launch.
        if (!File.Exists(guiNewJsonPath))
        {
            logs?.LogWarning(manifest.Id, $"已找到明日方舟 PC 端（{detected}），但 MAA 尚未生成 gui.new.json，无法写入 PC 客户端路径；请先手动打开一次 MAA。", LogSource);
            return null;
        }

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(guiNewJsonPath, Encoding.UTF8), documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            }) as JsonObject ?? new JsonObject();
            var node = root;
            foreach (var key in keyPath[..^1])
            {
                if (node[key] is not JsonObject child)
                {
                    child = new JsonObject();
                    node[key] = child;
                }
                node = child;
            }
            node[keyPath[^1]] = detected;
            JsonKeyPatchSession.WriteJson(guiNewJsonPath, root);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            logs?.LogWarning(manifest.Id, $"写入 MAA 的 PC 客户端路径失败：{ex.Message}", LogSource);
            return null;
        }

        logs?.LogInfo(manifest.Id, $"已自动找到明日方舟 PC 端并写入 MAA 启动设置：{detected}", LogSource);
        return detected;
    }

    /// <summary>
    /// Applies the common unattended keys plus the target-specific ones to whichever of MAA's config files
    /// exist (creating gui.json when neither does). Returns the active configuration name.
    /// </summary>
    private static string PatchConfigs(
        string installDirectory,
        Action<Action<string, JsonNode?>> legacy,
        Action<Action<string[], JsonNode?>> gui,
        out List<IDisposable> sessions)
    {
        var configDir = Path.Combine(installDirectory, "config");
        var guiJsonPath = Path.Combine(configDir, "gui.json");
        var guiNewJsonPath = Path.Combine(configDir, "gui.new.json");

        var hasGuiJson = File.Exists(guiJsonPath);
        var hasGuiNewJson = File.Exists(guiNewJsonPath);
        var activeConfigName = ResolveActiveConfigurationName(guiJsonPath, guiNewJsonPath);

        sessions = new List<IDisposable>();
        try
        {
            if (hasGuiJson || !hasGuiNewJson)
            {
                var session = JsonKeyPatchSession.Apply(
                    guiJsonPath,
                    (root, set) =>
                    {
                        if (!hasGuiJson)
                        {
                            set(["Global", "Current"], JsonValue.Create(activeConfigName));
                        }

                        void SetConfig(string key, JsonNode? value) => set(["Configurations", activeConfigName, key], value);
                        legacy(SetConfig);
                        SetConfig("Start.RunDirectly", JsonValue.Create("True"));
                        SetConfig("Start.StartGame", JsonValue.Create("True"));
                        SetConfig("MainFunction.PostActions", JsonValue.Create(PostActionExitSoftware.ToString()));
                        set(["Global", "Announcement.DoNotShowAnnouncement"], JsonValue.Create("True"));
                        set(["Global", "VersionUpdate.doNotShowUpdate"], JsonValue.Create("True"));
                    },
                    createIfMissing: !hasGuiNewJson);

                if (session is not null)
                    sessions.Add(session);
            }

            if (hasGuiNewJson)
            {
                var session = JsonKeyPatchSession.Apply(
                    guiNewJsonPath,
                    (root, set) =>
                    {
                        void SetGui(string[] path, JsonNode? value) => set(["Configurations", activeConfigName, "Gui", .. path], value);
                        gui(SetGui);
                        SetGui(["StartUpSettings", "RunDirectly"], JsonValue.Create(true));
                        SetGui(["RuntimeSettings", "StartGame"], JsonValue.Create(true));
                        SetGui(["PostActions"], JsonValue.Create(PostActionExitSoftware));
                        set(["AnnouncementInfo", "DoNotShow"], JsonValue.Create(true));
                        set(["Update", "DoNotShowUpdate"], JsonValue.Create(true));
                    });

                if (session is not null)
                    sessions.Add(session);
            }
        }
        catch
        {
            foreach (var s in sessions) s.Dispose();
            throw;
        }

        return activeConfigName;
    }

    private static Action CreateCleanup(ScriptManifest manifest, List<IDisposable> sessions, LogHubService? logs) => () =>
    {
        foreach (var s in sessions)
            s.Dispose();
        logs?.LogInfo(manifest.Id, "已还原 MAA 临时运行配置。", LogSource);
    };

    /// <summary>Reads a string or number at <paramref name="path"/> as text; null when missing or unreadable.</summary>
    private static string? ReadString(string jsonPath, string[] path)
    {
        if (!File.Exists(jsonPath))
            return null;

        try
        {
            JsonNode? node = JsonNode.Parse(File.ReadAllText(jsonPath, Encoding.UTF8), documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            });
            foreach (var key in path)
                node = node?[key];
            return node is JsonValue value ? value.ToString() : null;
        }
        catch
        {
            return null;
        }
    }

    internal static string ResolveActiveConfigurationName(string guiJsonPath, string guiNewJsonPath)
    {
        // Prefer gui.new.json's "Current" if present, then gui.json's "Global.Current", else "Default".
        if (File.Exists(guiNewJsonPath))
        {
            try
            {
                var root = JsonNode.Parse(File.ReadAllText(guiNewJsonPath, Encoding.UTF8)) as JsonObject;
                var current = root?["Current"]?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(current))
                    return current;
            }
            catch
            {
                // Fall back to gui.json / Default.
            }
        }

        if (File.Exists(guiJsonPath))
        {
            try
            {
                var root = JsonNode.Parse(File.ReadAllText(guiJsonPath, Encoding.UTF8)) as JsonObject;
                var current = root?["Global"]?["Current"]?.GetValue<string>();
                if (!string.IsNullOrWhiteSpace(current))
                    return current;
            }
            catch
            {
                // Fall back to Default.
            }
        }

        return "Default";
    }
}
