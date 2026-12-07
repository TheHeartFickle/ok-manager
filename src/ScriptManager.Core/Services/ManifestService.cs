using System.Text.Json;
using System.Text.Json.Serialization;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public sealed record ManifestLoadResult(
    IReadOnlyList<ScriptManifest> Manifests,
    IReadOnlyList<string> Errors);

public sealed class ManifestService
{
    public static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly AppPaths _paths;

    public ManifestService(AppPaths paths)
    {
        _paths = paths;
    }

    public ManifestLoadResult LoadAll()
    {
        _paths.EnsureDirectoriesExist();

        var manifests = new List<ScriptManifest>();
        var errors = new List<string>();
        var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(_paths.ScriptsDirectory))
        {
            return new ManifestLoadResult(manifests, errors);
        }

        foreach (var file in Directory.EnumerateFiles(_paths.ScriptsDirectory, "*.json", SearchOption.TopDirectoryOnly)
                     .OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
        {
            try
            {
                var json = File.ReadAllText(file);
                var manifest = JsonSerializer.Deserialize<ScriptManifest>(json, JsonOptions);
                if (manifest is null)
                {
                    errors.Add($"{Path.GetFileName(file)}: JSON deserialized to null.");
                    continue;
                }

                if (manifest.Sources.Count > 0)
                {
                    manifest.Source = manifest.Sources[0];
                }

                var validationError = Validate(manifest);
                if (validationError is not null)
                {
                    errors.Add($"{Path.GetFileName(file)}: {validationError}");
                    continue;
                }

                if (!seenIds.Add(manifest.Id))
                {
                    errors.Add($"{Path.GetFileName(file)}: Duplicate manifest id '{manifest.Id}'.");
                    continue;
                }

                if (!manifest.SupportsDesktop)
                {
                    manifest.SupportsChildSession = false;
                }

                if (!manifest.SupportsChildSession && manifest.DefaultSessionMode == ExecutionSessionMode.ChildSession)
                {
                    manifest.DefaultSessionMode = ExecutionSessionMode.MainDesktop;
                }

                manifest.ManifestPath = file;
                manifests.Add(manifest);
            }
            catch (Exception ex)
            {
                errors.Add($"{Path.GetFileName(file)}: {ex.Message}");
            }
        }

        return new ManifestLoadResult(manifests, errors);
    }

    public async Task SaveAsync(ScriptManifest manifest, CancellationToken cancellationToken = default)
    {
        var validationError = Validate(manifest);
        if (validationError is not null)
        {
            throw new InvalidOperationException(validationError);
        }

        _paths.EnsureDirectoriesExist();
        var path = manifest.ManifestPath ?? Path.Combine(_paths.ScriptsDirectory, $"{manifest.Id}.json");
        var json = JsonSerializer.Serialize(manifest, JsonOptions);
        await File.WriteAllTextAsync(path, json, cancellationToken).ConfigureAwait(false);
        manifest.ManifestPath = path;
    }

    public static string? Validate(ScriptManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.Id))
            return "Missing required field 'id'.";
        if (string.IsNullOrWhiteSpace(manifest.Name))
            return "Missing required field 'name'.";
        if (string.IsNullOrWhiteSpace(manifest.Executable))
            return "Missing required field 'executable'.";
        if (manifest.Source is null)
            return "Missing required field 'source'.";
        if (!manifest.SupportsDesktop && !manifest.SupportsEmulator)
            return "At least one of 'supportsDesktop' or 'supportsEmulator' must be true.";

        foreach (var source in manifest.GetDownloadSources())
        {
            var sourceError = ValidateSource(source);
            if (sourceError is not null)
                return sourceError;
        }

        return null;
    }

    public static string? ValidateSource(DownloadSource source)
    {
        if (source.Type == DownloadSourceType.GitHubRelease && string.IsNullOrWhiteSpace(source.Repo))
            return "GitHubRelease source requires 'source.repo' (owner/repo).";

        if (source.Type == DownloadSourceType.DirectUrl && string.IsNullOrWhiteSpace(source.DirectUrl))
            return "DirectUrl source requires 'source.directUrl'.";

        if (source.Type == DownloadSourceType.MirrorChyan && string.IsNullOrWhiteSpace(source.ResourceId))
            return "MirrorChyan source requires 'source.resourceId'.";

        if (source.Type is DownloadSourceType.Local or DownloadSourceType.GitCheckout or DownloadSourceType.Custom)
            return $"'{source.Type}' is chosen by the user when adding a project and cannot be listed in a manifest.";

        return null;
    }

    /// <summary>
    /// Builds the manifest a project actually runs with: the catalog manifest with the download source
    /// the user chose, or pointed at an existing install folder for a local project.
    /// </summary>
    public static ScriptManifest CreateEffectiveManifest(ScriptManifest catalogManifest, DownloadSourceType? sourceType, string? localDirectory)
    {
        var copy = JsonSerializer.Deserialize<ScriptManifest>(
            JsonSerializer.Serialize(catalogManifest, JsonOptions), JsonOptions)!;
        copy.ManifestPath = catalogManifest.ManifestPath;

        if (sourceType == DownloadSourceType.GitCheckout && !string.IsNullOrWhiteSpace(localDirectory))
        {
            // Run the clone's main script with its own virtual environment.
            var checkout = Path.GetFullPath(localDirectory);
            var profile = GitCheckoutService.ReadProfile(checkout);
            copy.Source = new DownloadSource { Type = DownloadSourceType.GitCheckout };
            copy.InstallDirectory = checkout;
            copy.Executable = GitCheckoutService.ResolvePythonPath(checkout);
            copy.AlternateExecutables.Clear();
            copy.Arguments = $"-X utf8 -u \"{profile.MainScript}\"";
            copy.WorkingDirectory = checkout;
            copy.OutputEncoding ??= "utf-8";
            return copy;
        }

        if (sourceType == DownloadSourceType.Local && !string.IsNullOrWhiteSpace(localDirectory))
        {
            copy.Source = new DownloadSource { Type = DownloadSourceType.Local };
            copy.InstallDirectory = Path.GetFullPath(localDirectory);
            return copy;
        }

        var chosen = sourceType is { } type
            ? copy.GetDownloadSources().FirstOrDefault(s => s.Type == type)
            : null;
        copy.Source = chosen ?? copy.GetDownloadSources()[0];
        return copy;
    }

    /// <summary>A deep copy of a manifest, for changing it for a single run.</summary>
    public static ScriptManifest Clone(ScriptManifest manifest)
    {
        var copy = JsonSerializer.Deserialize<ScriptManifest>(
            JsonSerializer.Serialize(manifest, JsonOptions), JsonOptions)!;
        copy.ManifestPath = manifest.ManifestPath;
        copy.CompletionLogPattern = manifest.CompletionLogPattern;
        return copy;
    }

    /// <summary>
    /// The manifest the queue runs when no ok-script task is chosen: <paramref name="manifest"/> with its
    /// <see cref="ScriptManifest.QueueExecutable"/> / <see cref="ScriptManifest.QueueArguments"/> applied,
    /// and <see cref="ScriptManifest.QueueCompletionPattern"/> in effect, or <paramref name="manifest"/>
    /// itself when it sets none of them.
    /// </summary>
    public static ScriptManifest CreateQueueRunManifest(ScriptManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.QueueExecutable) && manifest.QueueArguments is null &&
            string.IsNullOrWhiteSpace(manifest.QueueCompletionPattern))
            return manifest;

        var copy = Clone(manifest);
        if (!string.IsNullOrWhiteSpace(manifest.QueueCompletionPattern))
            copy.CompletionLogPattern = manifest.QueueCompletionPattern;
        if (!string.IsNullOrWhiteSpace(manifest.QueueExecutable))
        {
            copy.Executable = manifest.QueueExecutable;
            copy.AlternateExecutables.Clear();
        }
        if (manifest.QueueArguments is not null)
            copy.Arguments = manifest.QueueArguments;
        return copy;
    }

    /// <summary>
    /// Validates a folder picked for "使用本地 Git Clone": a git checkout containing the profile's
    /// main script. Returns an error message, or null when it is usable.
    /// </summary>
    public static string? ValidateGitCheckout(string folder)
    {
        if (!GitCheckoutService.IsGitCheckout(folder))
            return $"「{folder}」不是 git 仓库（没有 .git）。请选择 git clone 下来的源码文件夹。";

        var profile = GitCheckoutService.ReadProfile(folder);
        if (!File.Exists(Path.Combine(folder, profile.MainScript)))
            return $"「{folder}」中没有找到 {profile.MainScript}。";

        return null;
    }

    /// <summary>
    /// Finds the folder holding the manifest's executable: the selected folder itself, or one of its
    /// direct subfolders (users often pick the parent of the extracted folder).
    /// </summary>
    public static string? FindLocalInstallDirectory(ScriptManifest manifest, string selectedFolder)
    {
        if (string.IsNullOrWhiteSpace(selectedFolder) || !Directory.Exists(selectedFolder))
            return null;

        var candidates = manifest.GetExecutableCandidates();
        if (candidates.Count == 0)
            return null;

        if (ContainsAnyExecutable(selectedFolder, candidates))
            return Path.GetFullPath(selectedFolder);

        foreach (var sub in Directory.EnumerateDirectories(selectedFolder))
        {
            if (ContainsAnyExecutable(sub, candidates))
                return Path.GetFullPath(sub);
        }

        return null;
    }

    private static bool ContainsAnyExecutable(string folder, IReadOnlyList<string> candidates)
    {
        foreach (var candidate in candidates)
        {
            if (File.Exists(Path.Combine(folder, candidate)))
                return true;
        }
        return false;
    }
}
