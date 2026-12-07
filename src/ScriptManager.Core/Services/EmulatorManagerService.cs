using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public interface IEmulatorCliRunner
{
    Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        TimeSpan timeout,
        CancellationToken cancellationToken = default);
}

public sealed class DefaultEmulatorCliRunner : IEmulatorCliRunner
{
    public async Task<ProcessResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        string workingDirectory,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(timeout);

        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            WorkingDirectory = Directory.Exists(workingDirectory) ? workingDirectory : Environment.CurrentDirectory,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var arg in arguments)
            psi.ArgumentList.Add(arg);

        using var process = new Process { StartInfo = psi };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stdout) stdout.AppendLine(e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is null) return;
            lock (stderr) stderr.AppendLine(e.Data);
        };

        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new InvalidOperationException($"无法启动「{fileName}」: {ex.Message}", ex);
        }

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        try
        {
            await process.WaitForExitAsync(timeoutCts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch { }
            if (!cancellationToken.IsCancellationRequested)
                throw new TimeoutException($"执行「{Path.GetFileName(fileName)}」超时（{timeout.TotalSeconds:F0} 秒）。");
            throw;
        }

        process.WaitForExit();
        return new ProcessResult(process.ExitCode, stdout.ToString().TrimEnd(), stderr.ToString().TrimEnd());
    }
}

/// <summary>
/// Manages emulator discovery, instance enumeration, status querying, starting and stopping.
/// Mirrors the MuMuManager.exe and ldconsole.exe control protocols from AUTO-MAS.
/// </summary>
public sealed partial class EmulatorManagerService
{
    public const string LogScriptId = "emulator";
    private const string LogSource = "模拟器";

    private static readonly TimeSpan CommandTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(90);
    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan MuMuCloseSettleDuration = TimeSpan.FromSeconds(2);

    private readonly EmulatorDiscoveryService _discovery;
    private readonly IEmulatorCliRunner _cli;
    private readonly LogHubService? _logHub;
    private readonly TimeSpan _operationTimeout;
    private readonly TimeSpan _pollInterval;
    private readonly TimeSpan _mumuCloseSettle;

    public EmulatorManagerService(
        EmulatorDiscoveryService discovery,
        LogHubService? logHub = null,
        IEmulatorCliRunner? cliRunner = null,
        TimeSpan? operationTimeout = null,
        TimeSpan? pollInterval = null,
        TimeSpan? mumuCloseSettle = null)
    {
        _discovery = discovery;
        _logHub = logHub;
        _cli = cliRunner ?? new DefaultEmulatorCliRunner();
        _operationTimeout = operationTimeout ?? OperationTimeout;
        _pollInterval = pollInterval ?? PollInterval;
        _mumuCloseSettle = mumuCloseSettle ?? MuMuCloseSettleDuration;
    }

    [GeneratedRegex(@"dnplayer\s+v?(\d+(?:\.\d+)*)", RegexOptions.IgnoreCase)]
    private static partial Regex LDPlayerVersionRegex();

    [GeneratedRegex(@"(\d+(?:\.\d+)+)")]
    private static partial Regex LooseVersionRegex();

    public async Task<IReadOnlyList<DetectedEmulator>> DiscoverEmulatorsAsync(CancellationToken ct = default)
    {
        var found = await Task.Run(() => _discovery.DiscoverInstalled(), ct).ConfigureAwait(false);
        var enriched = new List<DetectedEmulator>(found.Count);

        foreach (var emu in found)
        {
            ct.ThrowIfCancellationRequested();
            string? version = null;
            if (emu.SupportsInstanceControl)
            {
                version = await TryReadVersionAsync(emu, ct).ConfigureAwait(false);
            }
            enriched.Add(emu with { Version = version });
        }

        _logHub?.LogInfo(LogScriptId, $"自动识别到 {enriched.Count} 个已安装模拟器。", LogSource);
        return enriched;
    }

    public async Task<(IReadOnlyList<DetectedEmulator> Emulators, IReadOnlyList<EmulatorInstanceInfo> Instances)>
        DiscoverAllAsync(CancellationToken ct = default)
    {
        var emulators = await DiscoverEmulatorsAsync(ct).ConfigureAwait(false);
        var allInstances = new List<EmulatorInstanceInfo>();

        foreach (var emu in emulators)
        {
            if (!emu.SupportsInstanceControl)
                continue;

            try
            {
                var instances = await ListInstancesAsync(emu, ct).ConfigureAwait(false);
                allInstances.AddRange(instances);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logHub?.LogWarning(LogScriptId, $"读取 {emu.BrandName} 实例列表失败: {ex.Message}", LogSource);
            }
        }

        return (emulators, allInstances);
    }

    public async Task<IReadOnlyList<EmulatorInstanceInfo>> ListInstancesAsync(
        DetectedEmulator emulator,
        CancellationToken ct = default)
    {
        return emulator.Type switch
        {
            EmulatorType.MuMu => await ListMuMuInstancesAsync(emulator, ct).ConfigureAwait(false),
            EmulatorType.LDPlayer => await ListLDPlayerInstancesAsync(emulator, ct).ConfigureAwait(false),
            _ => []
        };
    }

    public async Task<EmulatorInstanceInfo?> GetInstanceStatusAsync(
        EmulatorInstanceInfo instance,
        CancellationToken ct = default)
    {
        var emu = new DetectedEmulator(instance.EmulatorId, instance.Type, instance.BrandName, instance.ManagerPath);
        if (instance.Type == EmulatorType.MuMu)
        {
            var result = await RunManagerAsync(emu, ["info", "-v", instance.Index], ct).ConfigureAwait(false);
            if (result.ExitCode != 0)
                return instance with { Status = EmulatorInstanceStatus.Error };

            var parsed = ParseMuMuInstances(emu, result.CombinedOutput);
            var hit = parsed.FirstOrDefault(i => string.Equals(i.Index, instance.Index, StringComparison.Ordinal));
            return hit ?? instance with { Status = EmulatorInstanceStatus.Unknown };
        }

        if (instance.Type == EmulatorType.LDPlayer)
        {
            var all = await ListLDPlayerInstancesAsync(emu, ct).ConfigureAwait(false);
            return all.FirstOrDefault(i => string.Equals(i.Index, instance.Index, StringComparison.Ordinal))
                ?? instance with { Status = EmulatorInstanceStatus.Unknown };
        }

        return instance;
    }

    public async Task<EmulatorInstanceInfo> StartInstanceAsync(
        EmulatorInstanceInfo instance,
        Action<EmulatorInstanceStatus>? onStatusChanged = null,
        CancellationToken ct = default,
        bool hideWindow = false)
    {
        var emu = new DetectedEmulator(instance.EmulatorId, instance.Type, instance.BrandName, instance.ManagerPath);
        if (!emu.SupportsInstanceControl)
            throw new NotSupportedException($"暂不支持直接控制「{instance.BrandName}」实例。");

        var current = await GetInstanceStatusAsync(instance, ct).ConfigureAwait(false) ?? instance;
        if (current.Status == EmulatorInstanceStatus.Online)
        {
            _logHub?.LogInfo(LogScriptId, $"{instance.BrandName} 实例 #{instance.Index}（{instance.Name}）已在运行中。", LogSource);
            return current;
        }

        _logHub?.LogInfo(LogScriptId, $"正在启动 {instance.BrandName} 实例 #{instance.Index}（{instance.Name}）...", LogSource);
        onStatusChanged?.Invoke(EmulatorInstanceStatus.Starting);

        ProcessResult launchResult = instance.Type switch
        {
            EmulatorType.MuMu => await RunManagerAsync(emu, ["control", "-v", instance.Index, "launch"], ct).ConfigureAwait(false),
            EmulatorType.LDPlayer => await RunManagerAsync(emu, ["launch", "--index", instance.Index], ct).ConfigureAwait(false),
            _ => throw new NotSupportedException($"不支持的模拟器类型: {instance.Type}")
        };

        if (launchResult.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(launchResult.CombinedOutput)
                ? $"退出码 {launchResult.ExitCode}"
                : launchResult.CombinedOutput;
            _logHub?.LogError(LogScriptId, $"启动 {instance.BrandName} #{instance.Index} 失败: {detail}", LogSource);
            throw new InvalidOperationException($"启动模拟器失败: {detail}");
        }

        var deadline = DateTimeOffset.UtcNow + _operationTimeout;
        var last = current with { Status = EmulatorInstanceStatus.Starting };
        while (DateTimeOffset.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);

            try
            {
                var polled = await GetInstanceStatusAsync(instance, ct).ConfigureAwait(false);
                if (polled is not null)
                {
                    last = polled;
                    onStatusChanged?.Invoke(polled.Status);
                    if (polled.Status == EmulatorInstanceStatus.Online)
                    {
                        _logHub?.LogInfo(LogScriptId, $"{instance.BrandName} 实例 #{instance.Index}（{polled.Name}）已启动（ADB: {polled.AdbAddress}）。", LogSource);
                        if (hideWindow)
                        {
                            await TryHideInstanceWindowAsync(polled, ct).ConfigureAwait(false);
                        }
                        return polled;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Transient query failure while booting; keep polling until deadline.
                _logHub?.LogWarning(LogScriptId, $"等待 {instance.BrandName} #{instance.Index} 启动时查询状态失败: {ex.Message}", LogSource);
            }
        }

        throw new TimeoutException($"等待 {instance.BrandName} 实例 #{instance.Index} 启动超时（当前状态: {last.Status}）。");
    }

    /// <summary>
    /// Best-effort hides an emulator instance's GUI window without stopping Android or ADB.
    /// Currently supported for MuMu 12 via <c>MuMuManager.exe control -v &lt;index&gt; hide_window</c>.
    /// </summary>
    public async Task<bool> TryHideInstanceWindowAsync(
        EmulatorInstanceInfo instance,
        CancellationToken ct = default)
    {
        if (instance.Type != EmulatorType.MuMu)
            return false;

        var emu = new DetectedEmulator(instance.EmulatorId, instance.Type, instance.BrandName, instance.ManagerPath);
        if (!emu.SupportsInstanceControl)
            return false;

        try
        {
            var result = await RunManagerAsync(emu, ["control", "-v", instance.Index, "hide_window"], ct).ConfigureAwait(false);
            if (result.ExitCode == 0)
            {
                _logHub?.LogInfo(LogScriptId, $"已隐藏 {instance.BrandName} 实例 #{instance.Index}（{instance.Name}）窗口。", LogSource);
                return true;
            }

            var detail = string.IsNullOrWhiteSpace(result.CombinedOutput)
                ? $"退出码 {result.ExitCode}"
                : result.CombinedOutput;
            _logHub?.LogWarning(LogScriptId, $"隐藏 {instance.BrandName} #{instance.Index} 窗口失败: {detail}", LogSource);
            return false;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logHub?.LogWarning(LogScriptId, $"隐藏 {instance.BrandName} #{instance.Index} 窗口失败: {ex.Message}", LogSource);
            return false;
        }
    }

    public async Task<EmulatorInstanceInfo> StopInstanceAsync(
        EmulatorInstanceInfo instance,
        Action<EmulatorInstanceStatus>? onStatusChanged = null,
        CancellationToken ct = default)
    {
        var emu = new DetectedEmulator(instance.EmulatorId, instance.Type, instance.BrandName, instance.ManagerPath);
        if (!emu.SupportsInstanceControl)
            throw new NotSupportedException($"暂不支持直接控制「{instance.BrandName}」实例。");

        var current = await GetInstanceStatusAsync(instance, ct).ConfigureAwait(false) ?? instance;
        if (current.Status == EmulatorInstanceStatus.Offline)
        {
            _logHub?.LogInfo(LogScriptId, $"{instance.BrandName} 实例 #{instance.Index}（{instance.Name}）已处于停止状态。", LogSource);
            return current;
        }

        _logHub?.LogInfo(LogScriptId, $"正在停止 {instance.BrandName} 实例 #{instance.Index}（{instance.Name}）...", LogSource);
        onStatusChanged?.Invoke(EmulatorInstanceStatus.Stopping);

        ProcessResult stopResult = instance.Type switch
        {
            EmulatorType.MuMu => await RunManagerAsync(emu, ["control", "-v", instance.Index, "shutdown"], ct).ConfigureAwait(false),
            EmulatorType.LDPlayer => await RunManagerAsync(emu, ["quit", "--index", instance.Index], ct).ConfigureAwait(false),
            _ => throw new NotSupportedException($"不支持的模拟器类型: {instance.Type}")
        };

        if (stopResult.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(stopResult.CombinedOutput)
                ? $"退出码 {stopResult.ExitCode}"
                : stopResult.CombinedOutput;
            _logHub?.LogError(LogScriptId, $"停止 {instance.BrandName} #{instance.Index} 失败: {detail}", LogSource);
            throw new InvalidOperationException($"停止模拟器失败: {detail}");
        }

        var deadline = DateTimeOffset.UtcNow + _operationTimeout;
        var last = current;
        DateTimeOffset? offlineSince = null;

        while (DateTimeOffset.UtcNow < deadline)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Delay(_pollInterval, ct).ConfigureAwait(false);

            try
            {
                var polled = await GetInstanceStatusAsync(instance, ct).ConfigureAwait(false);
                if (polled is not null)
                {
                    last = polled;
                    if (polled.Status == EmulatorInstanceStatus.Offline)
                    {
                        // MuMu can momentarily report offline then revert to a stale online snapshot;
                        // require consecutive offline readings for MuMuCloseSettleDuration (from AUTO-MAS).
                        if (instance.Type == EmulatorType.MuMu && _mumuCloseSettle > TimeSpan.Zero)
                        {
                            offlineSince ??= DateTimeOffset.UtcNow;
                            if (DateTimeOffset.UtcNow - offlineSince.Value < _mumuCloseSettle)
                                continue;
                        }

                        onStatusChanged?.Invoke(EmulatorInstanceStatus.Offline);
                        _logHub?.LogInfo(LogScriptId, $"{instance.BrandName} 实例 #{instance.Index}（{polled.Name}）已停止。", LogSource);
                        return polled;
                    }
                    else
                    {
                        offlineSince = null;
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logHub?.LogWarning(LogScriptId, $"等待 {instance.BrandName} #{instance.Index} 停止时查询状态失败: {ex.Message}", LogSource);
            }
        }

        if (last.Status == EmulatorInstanceStatus.Offline)
            return last;

        throw new TimeoutException($"等待 {instance.BrandName} 实例 #{instance.Index} 停止超时（当前状态: {last.Status}）。");
    }

    private async Task<string?> TryReadVersionAsync(DetectedEmulator emulator, CancellationToken ct)
    {
        try
        {
            IReadOnlyList<string> args = emulator.Type == EmulatorType.LDPlayer ? [] : ["version"];
            var result = await RunManagerAsync(emulator, args, ct).ConfigureAwait(false);
            var output = result.CombinedOutput;
            return emulator.Type == EmulatorType.LDPlayer
                ? ParseLDPlayerVersion(output)
                : ParseMuMuVersion(output);
        }
        catch
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<EmulatorInstanceInfo>> ListMuMuInstancesAsync(
        DetectedEmulator emulator,
        CancellationToken ct)
    {
        var result = await RunManagerAsync(emulator, ["info", "-v", "all"], ct).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(result.CombinedOutput)
                    ? $"MuMuManager.exe 返回错误码 {result.ExitCode}"
                    : result.CombinedOutput);
        }

        return ParseMuMuInstances(emulator, result.CombinedOutput);
    }

    private async Task<IReadOnlyList<EmulatorInstanceInfo>> ListLDPlayerInstancesAsync(
        DetectedEmulator emulator,
        CancellationToken ct)
    {
        var result = await RunManagerAsync(emulator, ["list2"], ct).ConfigureAwait(false);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(
                string.IsNullOrWhiteSpace(result.CombinedOutput)
                    ? $"ldconsole.exe 返回错误码 {result.ExitCode}"
                    : result.CombinedOutput);
        }

        return ParseLDPlayerList2(emulator, result.StdOut);
    }

    private Task<ProcessResult> RunManagerAsync(
        DetectedEmulator emulator,
        IReadOnlyList<string> args,
        CancellationToken ct)
    {
        var workDir = Path.GetDirectoryName(emulator.ManagerPath) ?? Environment.CurrentDirectory;
        return _cli.RunAsync(emulator.ManagerPath, args, workDir, CommandTimeout, ct);
    }

    public static string? ResolveAdbPath(EmulatorInstanceInfo instance)
    {
        if (string.IsNullOrWhiteSpace(instance.ManagerPath))
            return null;

        var managerDir = Path.GetDirectoryName(instance.ManagerPath);
        if (string.IsNullOrWhiteSpace(managerDir))
            return null;

        var candidates = instance.Type switch
        {
            EmulatorType.MuMu => new[]
            {
                Path.Combine(managerDir, "adb.exe"),
                Path.GetFullPath(Path.Combine(managerDir, "..", "nx_main", "adb.exe")),
                Path.GetFullPath(Path.Combine(managerDir, "..", "vmonitor", "bin", "adb_server.exe")),
                Path.GetFullPath(Path.Combine(managerDir, "..", "shell", "adb.exe"))
            },
            EmulatorType.LDPlayer => new[]
            {
                Path.Combine(managerDir, "adb.exe")
            },
            _ => new[]
            {
                Path.Combine(managerDir, "adb.exe")
            }
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public static string? ParseLDPlayerVersion(string? output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return null;

        var m = LDPlayerVersionRegex().Match(output);
        if (m.Success)
            return m.Groups[1].Value;

        var firstLine = output.Trim().Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
        var loose = LooseVersionRegex().Match(firstLine);
        return loose.Success ? loose.Groups[1].Value : null;
    }

    public static string? ParseMuMuVersion(string? output)
    {
        if (string.IsNullOrWhiteSpace(output))
            return null;

        foreach (var doc in ExtractJsonDocuments(output))
        {
            using (doc)
            {
                if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                    doc.RootElement.TryGetProperty("version", out var vProp) &&
                    vProp.ValueKind == JsonValueKind.String)
                {
                    var v = vProp.GetString()?.Trim();
                    if (!string.IsNullOrEmpty(v))
                        return v;
                }
            }
        }

        var loose = LooseVersionRegex().Match(output);
        return loose.Success ? loose.Groups[1].Value : null;
    }

    public static IReadOnlyList<EmulatorInstanceInfo> ParseMuMuInstances(
        DetectedEmulator emulator,
        string rawOutput)
    {
        var docs = ExtractJsonDocuments(rawOutput);
        try
        {
            foreach (var doc in docs)
            {
                var entries = ExtractMuMuDeviceEntries(doc.RootElement);
                if (entries.Count == 0)
                    continue;

                var list = new List<EmulatorInstanceInfo>(entries.Count);
                foreach (var entry in entries)
                {
                    var index = GetStringOrNumberProperty(entry, "index") ?? "0";
                    var name = GetStringOrNumberProperty(entry, "name") ?? $"MuMu #{index}";
                    var status = GetMuMuStatus(entry);
                    var adb = ResolveMuMuAdbAddress(entry, index);
                    list.Add(new EmulatorInstanceInfo(
                        EmulatorId: emulator.Id,
                        Type: EmulatorType.MuMu,
                        BrandName: emulator.BrandName,
                        ManagerPath: emulator.ManagerPath,
                        Index: index,
                        Name: name,
                        Status: status,
                        AdbAddress: adb));
                }

                return list
                    .OrderBy(i => int.TryParse(i.Index, out var n) ? n : int.MaxValue)
                    .ThenBy(i => i.Index, StringComparer.Ordinal)
                    .ToList();
            }

            return [];
        }
        finally
        {
            foreach (var doc in docs)
                doc.Dispose();
        }
    }

    public static IReadOnlyList<EmulatorInstanceInfo> ParseLDPlayerList2(
        DetectedEmulator emulator,
        string rawOutput)
    {
        if (string.IsNullOrWhiteSpace(rawOutput))
            return [];

        var list = new List<EmulatorInstanceInfo>();
        foreach (var rawLine in rawOutput.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line))
                continue;

            var parts = line.Split(',');
            if (parts.Length < 10)
                continue;

            if (!int.TryParse(parts[0].Trim(), out var idx))
                continue;

            var title = parts[1].Trim();
            int.TryParse(parts[4].Trim(), out var inAndroid);
            int.TryParse(parts[7].Trim(), out var width);
            int.TryParse(parts[8].Trim(), out var height);

            var status = inAndroid switch
            {
                1 => EmulatorInstanceStatus.Online,
                2 => EmulatorInstanceStatus.Starting,
                0 => EmulatorInstanceStatus.Offline,
                _ => EmulatorInstanceStatus.Unknown
            };

            list.Add(new EmulatorInstanceInfo(
                EmulatorId: emulator.Id,
                Type: EmulatorType.LDPlayer,
                BrandName: emulator.BrandName,
                ManagerPath: emulator.ManagerPath,
                Index: idx.ToString(),
                Name: string.IsNullOrEmpty(title) ? $"雷电模拟器 #{idx}" : title,
                Status: status,
                AdbAddress: $"emulator-{5554 + idx * 2}",
                Width: width > 0 ? width : null,
                Height: height > 0 ? height : null));
        }

        return list
            .OrderBy(i => int.TryParse(i.Index, out var n) ? n : int.MaxValue)
            .ToList();
    }

    private static List<JsonElement> ExtractMuMuDeviceEntries(JsonElement root)
    {
        var entries = new List<JsonElement>();
        if (root.ValueKind != JsonValueKind.Object)
            return entries;

        if (root.TryGetProperty("index", out _) && root.TryGetProperty("name", out _))
        {
            entries.Add(root);
            return entries;
        }

        foreach (var prop in root.EnumerateObject())
        {
            if (prop.Value.ValueKind == JsonValueKind.Object &&
                prop.Value.TryGetProperty("index", out _) &&
                prop.Value.TryGetProperty("name", out _))
            {
                entries.Add(prop.Value);
            }
        }

        return entries;
    }

    private static EmulatorInstanceStatus GetMuMuStatus(JsonElement entry)
    {
        var hasAndroid = entry.TryGetProperty("is_android_started", out var androidProp);
        var hasProcess = entry.TryGetProperty("is_process_started", out var processProp);

        if (hasAndroid && IsTruthyJson(androidProp))
            return EmulatorInstanceStatus.Online;
        if (hasProcess && IsTruthyJson(processProp))
            return EmulatorInstanceStatus.Starting;
        if (hasAndroid || hasProcess)
            return EmulatorInstanceStatus.Offline;

        return EmulatorInstanceStatus.Unknown;
    }

    private static bool IsTruthyJson(JsonElement el) => el.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.Number => el.TryGetInt32(out var n) && n != 0,
        JsonValueKind.String => string.Equals(el.GetString(), "true", StringComparison.OrdinalIgnoreCase) || el.GetString() == "1",
        _ => false
    };

    private static string ResolveMuMuAdbAddress(JsonElement entry, string index)
    {
        var host = GetStringOrNumberProperty(entry, "adb_host_ip")
                   ?? GetStringOrNumberProperty(entry, "adb_host");
        var port = GetStringOrNumberProperty(entry, "adb_port");

        if (!string.IsNullOrWhiteSpace(host) && !string.IsNullOrWhiteSpace(port) && port != "0")
            return $"{host}:{port}";

        return int.TryParse(index, out var idx)
            ? $"127.0.0.1:{5555 + idx * 2}"
            : "未知";
    }

    private static string? GetStringOrNumberProperty(JsonElement obj, string name)
    {
        if (!obj.TryGetProperty(name, out var prop))
            return null;

        return prop.ValueKind switch
        {
            JsonValueKind.String => prop.GetString(),
            JsonValueKind.Number => prop.GetRawText(),
            _ => null
        };
    }

    /// <summary>
    /// Extracts all valid top-level JSON objects/arrays from stdout that may be polluted with
    /// non-JSON log lines (e.g. MuMu telemetry "add record:{...}" or C++ error messages).
    /// </summary>
    internal static List<JsonDocument> ExtractJsonDocuments(string text)
    {
        var docs = new List<JsonDocument>();
        if (string.IsNullOrEmpty(text))
            return docs;

        var i = 0;
        while (i < text.Length)
        {
            var ch = text[i];
            if (ch is not ('{' or '['))
            {
                i++;
                continue;
            }

            var end = FindBalancedJsonEnd(text, i);
            if (end > i)
            {
                var slice = text[i..end];
                try
                {
                    docs.Add(JsonDocument.Parse(slice));
                    i = end;
                    continue;
                }
                catch (JsonException)
                {
                    // Not valid JSON (e.g. "{bad_weak_ptr}"); advance by 1 and keep scanning.
                }
            }

            i++;
        }

        return docs;
    }

    private static int FindBalancedJsonEnd(string text, int start)
    {
        var open = text[start];
        var close = open == '{' ? '}' : ']';
        var depth = 0;
        var inString = false;
        var escaped = false;

        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];
            if (inString)
            {
                if (escaped)
                {
                    escaped = false;
                }
                else if (c == '\\')
                {
                    escaped = true;
                }
                else if (c == '"')
                {
                    inString = false;
                }
                continue;
            }

            if (c == '"')
            {
                inString = true;
            }
            else if (c == open)
            {
                depth++;
            }
            else if (c == close)
            {
                depth--;
                if (depth == 0)
                    return i + 1;
            }
        }

        return -1;
    }
}
