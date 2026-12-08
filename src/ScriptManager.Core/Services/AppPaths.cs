using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public sealed record ResolvedScriptLaunch(
    string ExecutablePath,
    string Arguments,
    string WorkingDirectory,
    IReadOnlyDictionary<string, string>? EnvironmentVariables = null,
    string? Error = null);

public sealed class AppPaths
{
    public string BaseDirectory { get; }
    public string ScriptsDirectory { get; }
    public string InstalledRootDirectory { get; }
    public string DownloadsDirectory { get; }
    public string LogsDirectory { get; }
    public string StateFilePath { get; }
    public string AgentExecutablePath { get; }

    /// <summary>Icons taken from the programs of the user's custom scripts.</summary>
    public string CustomIconsDirectory { get; }

    public AppPaths(string? baseDirectory = null)
    {
        BaseDirectory = Path.GetFullPath(baseDirectory ?? AppContext.BaseDirectory);
        ScriptsDirectory = Path.Combine(BaseDirectory, "scripts");
        InstalledRootDirectory = Path.Combine(BaseDirectory, "installed");
        DownloadsDirectory = Path.Combine(BaseDirectory, "downloads");
        LogsDirectory = Path.Combine(BaseDirectory, "logs");
        StateFilePath = Path.Combine(BaseDirectory, "state.json");
        CustomIconsDirectory = Path.Combine(BaseDirectory, "custom", "icons");
        // Release builds publish the agent next to the app so both share one self-contained runtime;
        // development builds copy it to agent\. Check for the .dll as well so a stale .exe in the
        // root output folder cannot shadow the valid agent\ copy.
        var publishedAgent = Path.Combine(BaseDirectory, "ScriptManager.Agent.exe");
        var publishedAgentDll = Path.Combine(BaseDirectory, "ScriptManager.Agent.dll");
        AgentExecutablePath = File.Exists(publishedAgent) && File.Exists(publishedAgentDll)
            ? publishedAgent
            : Path.Combine(BaseDirectory, "agent", "ScriptManager.Agent.exe");
    }

    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(ScriptsDirectory);
        Directory.CreateDirectory(InstalledRootDirectory);
        Directory.CreateDirectory(DownloadsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }

    public string ResolveInstallDirectory(ScriptManifest manifest)
    {
        if (string.IsNullOrWhiteSpace(manifest.InstallDirectory))
        {
            return Path.Combine(InstalledRootDirectory, manifest.Id);
        }

        return Path.IsPathRooted(manifest.InstallDirectory)
            ? Path.GetFullPath(manifest.InstallDirectory)
            : Path.GetFullPath(Path.Combine(BaseDirectory, manifest.InstallDirectory));
    }

    public string ResolveExecutablePath(ScriptManifest manifest)
    {
        var installDir = ResolveInstallDirectory(manifest);
        var primary = ResolveRelativeOrRooted(installDir, manifest.Executable);
        if (File.Exists(primary))
            return primary;

        foreach (var alt in manifest.GetExecutableCandidates())
        {
            if (string.IsNullOrWhiteSpace(alt)) continue;
            var candidate = ResolveRelativeOrRooted(installDir, alt);
            if (File.Exists(candidate))
                return candidate;
        }

        return primary;
    }

    private static string ResolveRelativeOrRooted(string baseDir, string path)
        => Path.IsPathRooted(path)
            ? Path.GetFullPath(path)
            : Path.GetFullPath(Path.Combine(baseDir, path));

    public string ResolveWorkingDirectory(ScriptManifest manifest)
    {
        var installDir = ResolveInstallDirectory(manifest);
        if (string.IsNullOrWhiteSpace(manifest.WorkingDirectory))
        {
            var exeDir = Path.GetDirectoryName(ResolveExecutablePath(manifest));
            return !string.IsNullOrWhiteSpace(exeDir) ? exeDir : installDir;
        }

        return Path.IsPathRooted(manifest.WorkingDirectory)
            ? Path.GetFullPath(manifest.WorkingDirectory)
            : Path.GetFullPath(Path.Combine(installDir, manifest.WorkingDirectory));
    }

    /// <summary>
    /// Resolves the executable, arguments, working directory, and optional environment overrides to run
    /// <paramref name="manifest"/>. For pyappify-packaged ok-script projects, launches the bundled
    /// <c>python.exe</c> and <c>main.py</c> directly instead of going through the wrapper <c>.exe</c>/<c>.cmd</c>.
    /// </summary>
    public ResolvedScriptLaunch ResolveLaunch(ScriptManifest manifest, string? argumentsOverride = null)
    {
        var effectiveArgs = argumentsOverride ?? manifest.Arguments ?? string.Empty;
        var launcherPath = ResolveExecutablePath(manifest);

        if (manifest.Source.Type == DownloadSourceType.Custom)
        {
            var custom = CustomScriptService.ResolveLaunch(launcherPath, effectiveArgs, ResolveWorkingDirectory(manifest));
            return custom with { EnvironmentVariables = MergeEnvironment(custom.EnvironmentVariables, manifest.EnvironmentVariables) };
        }

        if (manifest.IsOkScript)
        {
            if (manifest.Source.Type == DownloadSourceType.GitCheckout)
            {
                return new ResolvedScriptLaunch(
                    launcherPath,
                    effectiveArgs,
                    ResolveWorkingDirectory(manifest),
                    MergeEnvironment(PyAppifyUpdateService.DisablePyAppifyEnvironment, manifest.EnvironmentVariables));
            }

            var installDir = ResolveInstallDirectory(manifest);
            var direct = PyAppifyUpdateService.TryResolveDirectLaunch(
                installDir,
                effectiveArgs);
            if (direct is not null)
                return direct with { EnvironmentVariables = MergeEnvironment(direct.EnvironmentVariables, manifest.EnvironmentVariables) };
        }

        return new ResolvedScriptLaunch(
            launcherPath,
            effectiveArgs,
            ResolveWorkingDirectory(manifest),
            MergeEnvironment(null, manifest.EnvironmentVariables));
    }

    /// <summary>The launch's own variables with the manifest's added; the manifest's win on a clash.</summary>
    private static IReadOnlyDictionary<string, string>? MergeEnvironment(
        IReadOnlyDictionary<string, string>? launch, IReadOnlyDictionary<string, string>? manifest)
    {
        if (manifest is not { Count: > 0 })
            return launch;

        var merged = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (launch is not null)
        {
            foreach (var (key, value) in launch)
                merged[key] = value;
        }
        foreach (var (key, value) in manifest)
            merged[key] = value;
        return merged;
    }
}
