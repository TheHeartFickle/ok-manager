using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services.RunAdapters;

/// <summary>
/// Result of preparing a project for a single run against an <see cref="ExecutionTarget"/>.
/// Disposing restores any temporary configuration changes made for unattended execution.
/// </summary>
public sealed class PreparedScriptRun : IDisposable
{
    private Action? _cleanup;

    public PreparedScriptRun(ScriptManifest manifest, string? argumentsOverride = null, Action? cleanup = null)
    {
        Manifest = manifest;
        ArgumentsOverride = argumentsOverride;
        _cleanup = cleanup;
    }

    public ScriptManifest Manifest { get; }
    public string? ArgumentsOverride { get; }

    public void Dispose()
    {
        var cleanup = Interlocked.Exchange(ref _cleanup, null);
        cleanup?.Invoke();
    }
}

/// <summary>
/// App-specific hook that prepares and restores configuration files or command-line arguments
/// when running a project unattended against a desktop session or an emulator instance.
/// </summary>
public interface IScriptRunAdapter
{
    ScriptAppAdapter AdapterKind { get; }

    Task<PreparedScriptRun> PrepareAsync(
        ScriptManifest manifest,
        string installDirectory,
        ExecutionTarget target,
        string? argumentsOverride,
        bool isQueueRun,
        LogHubService? logs = null,
        CancellationToken cancellationToken = default);
}

public sealed class ScriptRunAdapterRegistry
{
    private readonly Dictionary<ScriptAppAdapter, IScriptRunAdapter> _adapters;
    private readonly SteamChildSessionHandoff _steamHandoff;

    public ScriptRunAdapterRegistry(
        IEnumerable<IScriptRunAdapter>? adapters = null,
        SteamChildSessionHandoff? steamHandoff = null)
    {
        var list = adapters ?? new IScriptRunAdapter[]
        {
            new MaaRunAdapter(),
            new MaaFrameworkRunAdapter(),
            new BaahRunAdapter()
        };
        _adapters = list.ToDictionary(a => a.AdapterKind);
        _steamHandoff = steamHandoff ?? new SteamChildSessionHandoff();
    }

    public async Task<PreparedScriptRun> PrepareAsync(
        ScriptManifest manifest,
        string installDirectory,
        ExecutionTarget target,
        string? argumentsOverride,
        bool isQueueRun,
        LogHubService? logs = null,
        CancellationToken cancellationToken = default)
    {
        var steamCleanup = await _steamHandoff.PrepareAsync(manifest, target, logs, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            PreparedScriptRun prepared;
            if (manifest.AppAdapter != ScriptAppAdapter.None &&
                _adapters.TryGetValue(manifest.AppAdapter, out var adapter))
            {
                prepared = await adapter.PrepareAsync(manifest, installDirectory, target, argumentsOverride, isQueueRun, logs, cancellationToken)
                    .ConfigureAwait(false);
            }
            else
            {
                // Even for generic scripts without an explicit adapter, substitute standard placeholders if present.
                var expandedArgs = SubstituteTargetPlaceholders(argumentsOverride ?? manifest.Arguments, target);
                var finalArgs = string.Equals(expandedArgs, manifest.Arguments, StringComparison.Ordinal)
                    ? argumentsOverride
                    : expandedArgs;

                prepared = new PreparedScriptRun(manifest, finalArgs);
            }

            if (steamCleanup is null)
                return prepared;

            return new PreparedScriptRun(
                prepared.Manifest,
                prepared.ArgumentsOverride,
                () =>
                {
                    try { prepared.Dispose(); } finally { steamCleanup(); }
                });
        }
        catch
        {
            steamCleanup?.Invoke();
            throw;
        }
    }

    public static string SubstituteTargetPlaceholders(string? template, ExecutionTarget target)
    {
        if (string.IsNullOrEmpty(template) || !template.Contains('{'))
            return template ?? string.Empty;

        var adbAddress = target.EmulatorInstance?.AdbAddress ?? string.Empty;
        var adbPath = target.EmulatorInstance is { } inst
            ? EmulatorManagerService.ResolveAdbPath(inst) ?? string.Empty
            : string.Empty;
        var emulatorIndex = target.EmulatorInstance?.Index ?? string.Empty;
        var emulatorType = target.EmulatorInstance?.Type.ToString() ?? string.Empty;
        var controllerType = target.Kind == ExecutionTargetKind.Emulator ? "Adb" : "Win32";
        var targetKind = target.Kind.ToString();

        return template
            .Replace("{adbAddress}", adbAddress, StringComparison.OrdinalIgnoreCase)
            .Replace("{adbPath}", adbPath, StringComparison.OrdinalIgnoreCase)
            .Replace("{emulatorIndex}", emulatorIndex, StringComparison.OrdinalIgnoreCase)
            .Replace("{emulatorType}", emulatorType, StringComparison.OrdinalIgnoreCase)
            .Replace("{controllerType}", controllerType, StringComparison.OrdinalIgnoreCase)
            .Replace("{targetKind}", targetKind, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Surgically patches specific nested keys in a JSON file and restores ONLY those keys on dispose,
/// preserving any other runtime changes the application writes while running.
/// </summary>
internal sealed class JsonKeyPatchSession : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _filePath;
    private readonly bool _existedBefore;
    private readonly List<PatchedEntry> _entries = new();
    private bool _disposed;

    private JsonKeyPatchSession(string filePath, bool existedBefore)
    {
        _filePath = filePath;
        _existedBefore = existedBefore;
    }

    public static JsonKeyPatchSession? Apply(
        string filePath,
        Action<JsonObject, Action<string[], JsonNode?>> patchAction,
        bool createIfMissing = false)
    {
        var existed = File.Exists(filePath);
        if (!existed && !createIfMissing)
            return null;

        JsonObject root;
        if (existed)
        {
            var raw = File.ReadAllText(filePath, Encoding.UTF8);
            root = JsonNode.Parse(raw, documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            }) as JsonObject ?? new JsonObject();
        }
        else
        {
            root = new JsonObject();
        }

        var session = new JsonKeyPatchSession(filePath, existed);
        patchAction(root, (path, newValue) => session.SetKey(root, path, newValue));

        if (session._entries.Count == 0 && existed)
            return null;

        var dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        WriteJson(filePath, root);
        return session;
    }

    /// <summary>Writes <paramref name="root"/> in the same format the patch sessions use.</summary>
    internal static void WriteJson(string filePath, JsonNode root)
        => File.WriteAllText(filePath, root.ToJsonString(WriteOptions), Utf8NoBom);

    private void SetKey(JsonObject root, string[] path, JsonNode? newValue)
    {
        if (path.Length == 0)
            return;

        var current = root;
        for (var i = 0; i < path.Length - 1; i++)
        {
            if (current[path[i]] is not JsonObject child)
            {
                child = new JsonObject();
                current[path[i]] = child;
            }
            current = child;
        }

        var leafKey = path[^1];
        var hadKey = current.ContainsKey(leafKey);
        var originalClone = hadKey ? current[leafKey]?.DeepClone() : null;

        // Only record the first original value if the same path is patched more than once.
        if (!_entries.Any(e => e.Path.SequenceEqual(path)))
        {
            _entries.Add(new PatchedEntry(path, hadKey, originalClone));
        }

        current[leafKey] = newValue?.DeepClone();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        try
        {
            if (!File.Exists(_filePath))
                return;

            var raw = File.ReadAllText(_filePath, Encoding.UTF8);
            var root = JsonNode.Parse(raw, documentOptions: new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true
            }) as JsonObject;

            if (root is null)
                return;

            foreach (var entry in _entries)
            {
                RestoreKey(root, entry);
            }

            File.WriteAllText(_filePath, root.ToJsonString(WriteOptions), Utf8NoBom);
        }
        catch
        {
            // Best-effort restore; do not crash the caller during cleanup.
        }
    }

    private static void RestoreKey(JsonObject root, PatchedEntry entry)
    {
        var current = root;
        for (var i = 0; i < entry.Path.Length - 1; i++)
        {
            if (current[entry.Path[i]] is not JsonObject child)
                return;
            current = child;
        }

        var leafKey = entry.Path[^1];
        if (entry.HadKey)
        {
            current[leafKey] = entry.OriginalValue?.DeepClone();
        }
        else
        {
            current.Remove(leafKey);
        }
    }

    private sealed record PatchedEntry(string[] Path, bool HadKey, JsonNode? OriginalValue);
}
