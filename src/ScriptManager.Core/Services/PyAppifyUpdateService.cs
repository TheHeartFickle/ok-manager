using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

/// <summary>A pyappify app inside an install folder: <c>data/apps/&lt;name&gt;/{app.json, working, python}</c>.</summary>
public sealed record PyAppifyApp(string InstallRoot, string Name, string AppDir)
{
    public string AppJsonPath => Path.Combine(AppDir, "app.json");
    public string WorkingDir => Path.Combine(AppDir, "working");
    public string RepoDir => Path.Combine(AppDir, "repo");
    public string PythonExe => Path.Combine(AppDir, "python", "python.exe");
}

/// <summary>
/// Updates an ok-script app installed from a pyappify package incrementally, the way the pyappify
/// launcher does (pyappify/src-tauri/src/git.rs, app_service.rs) instead of downloading the whole package:
/// <list type="bullet">
/// <item><c>repo</c> is a bare repository whose work tree is <c>working</c>. Packages ship without it,
/// so the first update creates it from the current profile's <c>git_url</c> with a shallow fetch of the
/// installed version's tag (the package's files match that tag);</item>
/// <item>an update fetches only the new tag (objects the repo already has are not downloaded again)
/// and force-checks it out into <c>working</c>; files the app created there are kept;</item>
/// <item><c>pip install</c> runs with the app's bundled Python when the requirements changed;</item>
/// <item>app.json's current_version and the package's launcher .cmd are updated; failures roll back.</item>
/// </list>
/// </summary>
public sealed partial class PyAppifyUpdateService
{
    private readonly LogHubService _logs;

    public PyAppifyUpdateService(LogHubService logs)
    {
        _logs = logs;
    }

    public static PyAppifyApp? FindApp(string installRoot)
    {
        var appsDir = Path.Combine(installRoot, "data", "apps");
        if (!Directory.Exists(appsDir)) return null;

        foreach (var dir in Directory.EnumerateDirectories(appsDir))
        {
            if (File.Exists(Path.Combine(dir, "app.json")) && Directory.Exists(Path.Combine(dir, "working")))
                return new PyAppifyApp(installRoot, Path.GetFileName(dir), dir);
        }
        return null;
    }

    /// <summary>
    /// Environment variables that disable PyAppify update checks and launcher interactions when
    /// launching an ok-script app directly with Python:
    /// <list type="bullet">
    /// <item><c>OK_DISABLE_PYAPPIFY=1</c>: cleanly disables PyAppify updates, launcher settings, and shortcut creation in newer ok-script versions;</item>
    /// <item><c>PYAPPIFY_VERSION=0</c>: fallback for older ok-script versions so <c>pyappify.updates.uses_launcher()</c> is true while <c>is_supported_pyappify_version("0")</c> is false, preventing both launcher API calls and standalone Dulwich update checks.</item>
    /// </list>
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> DisablePyAppifyEnvironment =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["OK_DISABLE_PYAPPIFY"] = "1",
            ["PYAPPIFY_VERSION"] = "0"
        };

    /// <summary>
    /// Resolves a direct Python launch (<c>data/apps/&lt;name&gt;/python/python.exe -X utf8 -u "&lt;main_script&gt;"</c>)
    /// for a pyappify-installed ok-script project so it runs without invoking the wrapper <c>.exe</c> or <c>.cmd</c>.
    /// Sets <see cref="DisablePyAppifyEnvironment"/> and omits all other <c>PYAPPIFY_*</c> variables so the app
    /// does not run update checks or re-launch the pyappify executable.
    /// Returns null when the bundled Python interpreter or main script is not present.
    /// </summary>
    public static ResolvedScriptLaunch? TryResolveDirectLaunch(
        string installRoot,
        string? extraArguments = null)
    {
        if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
            return null;

        var app = FindApp(installRoot);
        if (app is null || !File.Exists(app.PythonExe))
            return null;

        string? mainScript = null;

        try
        {
            var root = JsonNode.Parse(File.ReadAllText(app.AppJsonPath));
            var profiles = root?["profiles"]?.AsArray().OfType<JsonObject>().ToList();
            if (profiles is { Count: > 0 })
            {
                var currentName = (string?)root?["current_profile"];
                var current = profiles.FirstOrDefault(p => (string?)p["name"] == currentName) ?? profiles[0];
                var ownMain = (string?)current["main_script"];
                mainScript = !string.IsNullOrWhiteSpace(ownMain) ? ownMain : (string?)profiles[0]["main_script"];
            }
        }
        catch
        {
            // Fall back to pyappify.yml / default main.py below.
        }

        if (string.IsNullOrWhiteSpace(mainScript))
            mainScript = GitCheckoutService.ReadProfile(app.WorkingDir).MainScript;

        var scriptPath = Path.IsPathRooted(mainScript)
            ? mainScript
            : Path.Combine(app.WorkingDir, mainScript);
        if (!File.Exists(scriptPath))
            return null;

        var baseArgs = $"-X utf8 -u \"{mainScript}\"";
        var fullArgs = string.IsNullOrWhiteSpace(extraArguments)
            ? baseArgs
            : $"{baseArgs} {extraArguments.Trim()}";

        var env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["PYTHONHOME"] = "",
            ["PYTHONPATH"] = "",
            ["PYTHONNOUSERSITE"] = "1",
            ["VIRTUAL_ENV"] = "",
            ["PYTHONUTF8"] = "1",
            ["PYTHONIOENCODING"] = "utf-8"
        };
        foreach (var (key, value) in DisablePyAppifyEnvironment)
            env[key] = value;

        return new ResolvedScriptLaunch(app.PythonExe, fullArgs, app.WorkingDir, env);
    }

    public sealed record ProfileInfo(string Name, string GitUrl, string Requirements, string PipArgs);

    public sealed record AppInfo(string? CurrentVersion, ProfileInfo Profile);

    /// <summary>Reads app.json; the current profile inherits unset keys from the first, as in the launcher.</summary>
    public static AppInfo ReadAppJson(PyAppifyApp app)
    {
        var root = JsonNode.Parse(File.ReadAllText(app.AppJsonPath))
                   ?? throw new InvalidOperationException("app.json 为空。");
        var profiles = root["profiles"]?.AsArray().OfType<JsonObject>().ToList() ?? new List<JsonObject>();
        if (profiles.Count == 0)
            throw new InvalidOperationException("app.json 中没有 profiles，无法增量更新。");

        var currentName = (string?)root["current_profile"];
        var current = profiles.FirstOrDefault(p => (string?)p["name"] == currentName) ?? profiles[0];

        string Get(string key)
        {
            var own = (string?)current[key];
            return !string.IsNullOrWhiteSpace(own) ? own : (string?)profiles[0][key] ?? string.Empty;
        }

        var gitUrl = Get("git_url");
        if (string.IsNullOrWhiteSpace(gitUrl))
            throw new InvalidOperationException("app.json 中没有 git_url，无法增量更新。");

        return new AppInfo(
            (string?)root["current_version"],
            new ProfileInfo((string?)current["name"] ?? "default", gitUrl, Get("requirements"), Get("pip_args")));
    }

    /// <summary>Newest release tag on the profile's update repository (no local repo needed).</summary>
    public async Task<ReleaseInfo> CheckLatestAsync(ScriptManifest manifest, PyAppifyApp app, CancellationToken ct = default)
    {
        var info = ReadAppJson(app);
        var output = await GitCli.CheckedAsync(app.AppDir, new[] { "ls-remote", "--tags", "--refs", info.Profile.GitUrl }, ct)
            .ConfigureAwait(false);
        var tags = GitCli.SplitLines(output)
            .Select(line => line.Split('\t').LastOrDefault() ?? string.Empty)
            .Where(r => r.StartsWith("refs/tags/"))
            .Select(r => r["refs/tags/".Length..]);
        var newest = GitCheckoutService.NewestReleaseTag(tags)
                     ?? throw new InvalidOperationException($"更新仓库 {info.Profile.GitUrl} 中没有版本标签。");

        return new ReleaseInfo
        {
            TagName = newest,
            Version = GitHubReleaseService.NormalizeVersion(newest),
            Name = newest,
            AssetName = "pyappify",
            AssetDownloadUrl = string.Empty,
            HtmlUrl = manifest.HomepageUrl
        };
    }

    public async Task UpdateAsync(
        ScriptManifest manifest,
        PyAppifyApp app,
        string targetTag,
        IProgress<InstallProgressReport>? progress,
        CancellationToken ct)
    {
        var info = ReadAppJson(app);
        var id = manifest.Id;

        progress?.Report(new InstallProgressReport("准备增量更新", 5, Detail: info.Profile.GitUrl));
        await EnsureRepoAsync(id, app, info, progress, ct).ConfigureAwait(false);

        progress?.Report(new InstallProgressReport("正在获取更新", 30, Detail: targetTag));
        _logs.LogInfo(id, $"git fetch {targetTag}（增量）", "pyappify");
        await FetchTagAsync(app, targetTag, ct).ConfigureAwait(false);

        var oldCommit = (await Git(app, new[] { "rev-parse", "HEAD" }, ct).ConfigureAwait(false)).Trim();
        var oldRequirements = await ShowFileAsync(app, oldCommit, info.Profile.Requirements, ct).ConfigureAwait(false);

        try
        {
            progress?.Report(new InstallProgressReport("正在更新文件", 50, Detail: targetTag));
            _logs.LogInfo(id, $"git checkout -f {targetTag}", "pyappify");
            await Git(app, new[] { "checkout", "--quiet", "--force", "refs/tags/" + targetTag }, ct).ConfigureAwait(false);

            var newRequirements = ReadWorkingFile(app, info.Profile.Requirements);
            if (string.IsNullOrWhiteSpace(info.Profile.Requirements))
            {
                _logs.LogInfo(id, "没有配置依赖，跳过 pip。", "pyappify");
            }
            else if (newRequirements != oldRequirements)
            {
                await PipInstallAsync(id, app, info.Profile, progress, ct).ConfigureAwait(false);
            }
            else
            {
                _logs.LogInfo(id, "依赖未变化，跳过 pip。", "pyappify");
            }

            progress?.Report(new InstallProgressReport("正在写入版本信息", 95, Detail: targetTag));
            WriteVersion(app, targetTag);
        }
        catch (Exception ex)
        {
            try
            {
                await Git(app, new[] { "checkout", "--quiet", "--force", oldCommit }, CancellationToken.None).ConfigureAwait(false);
                _logs.LogWarning(id, $"已回滚到更新前的版本（{info.CurrentVersion}）。", "pyappify");
            }
            catch (Exception rollbackError)
            {
                _logs.LogError(id, $"回滚失败: {rollbackError.Message}", "pyappify");
            }

            if (ex is OperationCanceledException) throw;
            throw new InvalidOperationException($"{ex.Message}（已回滚到更新前的版本）", ex);
        }

        progress?.Report(new InstallProgressReport("完成", 100, Detail: $"已更新到 {targetTag}"));
    }

    /// <summary>
    /// Creates <c>repo</c> when the package shipped without it: a bare repository, its HEAD and index set
    /// to the installed version's tag so the next checkout only changes the files that differ.
    /// </summary>
    private async Task EnsureRepoAsync(string id, PyAppifyApp app, AppInfo info, IProgress<InstallProgressReport>? progress, CancellationToken ct)
    {
        if (Directory.Exists(app.RepoDir) && File.Exists(Path.Combine(app.RepoDir, "HEAD")))
        {
            // Follow profile changes (e.g. China ↔ Global update repository).
            await Git(app, new[] { "remote", "set-url", "origin", info.Profile.GitUrl }, ct).ConfigureAwait(false);
            return;
        }

        var version = info.CurrentVersion;
        if (string.IsNullOrWhiteSpace(version))
            throw new InvalidOperationException("app.json 中没有 current_version，无法建立增量更新仓库。");

        progress?.Report(new InstallProgressReport("首次建立更新仓库", 10, Detail: $"{version}（仅需一次）"));
        _logs.LogInfo(id, $"首次增量更新：从 {info.Profile.GitUrl} 建立 {version} 的仓库...", "pyappify");

        var tempRepo = app.RepoDir + ".creating";
        if (Directory.Exists(tempRepo))
            await UninstallService.DeleteDirectoryAsync(tempRepo, ct).ConfigureAwait(false);

        try
        {
            await GitCli.CheckedAsync(app.AppDir, new[] { "init", "--quiet", "--bare", tempRepo }, ct).ConfigureAwait(false);
            await GitIn(tempRepo, app, new[] { "remote", "add", "origin", info.Profile.GitUrl }, ct).ConfigureAwait(false);
            await GitIn(tempRepo, app, new[] { "fetch", "--quiet", "--depth", "1", "--no-tags", "origin", TagRefspec(version) }, ct)
                .ConfigureAwait(false);
            var commit = (await GitIn(tempRepo, app, new[] { "rev-parse", $"refs/tags/{version}^{{commit}}" }, ct).ConfigureAwait(false)).Trim();
            await GitIn(tempRepo, app, new[] { "update-ref", "--no-deref", "HEAD", commit }, ct).ConfigureAwait(false);
            // Index = installed version; working files are left as they are.
            await GitIn(tempRepo, app, new[] { "reset", "--quiet", "--mixed" }, ct).ConfigureAwait(false);

            // Replace any incomplete/empty repo directory or stray file left behind at app.RepoDir.
            if (Directory.Exists(app.RepoDir))
                await UninstallService.DeleteDirectoryAsync(app.RepoDir, ct).ConfigureAwait(false);
            else if (File.Exists(app.RepoDir))
                File.Delete(app.RepoDir);

            Directory.Move(tempRepo, app.RepoDir);
        }
        catch
        {
            try { await UninstallService.DeleteDirectoryAsync(tempRepo, CancellationToken.None).ConfigureAwait(false); } catch { }
            throw;
        }
    }

    private Task FetchTagAsync(PyAppifyApp app, string tag, CancellationToken ct)
        => Git(app, new[] { "fetch", "--quiet", "--depth", "1", "--no-tags", "origin", TagRefspec(tag) }, ct);

    private static string TagRefspec(string tag) => $"+refs/tags/{tag}:refs/tags/{tag}";

    private async Task PipInstallAsync(string id, PyAppifyApp app, ProfileInfo profile, IProgress<InstallProgressReport>? progress, CancellationToken ct)
    {
        if (!File.Exists(app.PythonExe))
            throw new InvalidOperationException($"找不到应用自带的 Python: {app.PythonExe}");

        var args = new List<string> { "-m", "pip", "install", "--no-warn-script-location", "--disable-pip-version-check" };
        args.AddRange(profile.PipArgs.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        if (profile.Requirements.EndsWith(".txt", StringComparison.OrdinalIgnoreCase))
        {
            args.Add("-r");
            args.Add(Path.Combine(app.WorkingDir, profile.Requirements));
        }
        else
        {
            args.AddRange(profile.Requirements.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        progress?.Report(new InstallProgressReport("正在安装依赖（pip）", 70, Detail: profile.Requirements));
        _logs.LogInfo(id, $"pip install {string.Join(' ', args.Skip(3))}", "pip");

        var result = await ProcessRunner.RunAsync(
            app.PythonExe, args, app.WorkingDir,
            onLine: line =>
            {
                _logs.LogInfo(id, line, "pip");
                if (line.StartsWith("Collecting") || line.StartsWith("Downloading") || line.StartsWith("Installing")
                    || line.StartsWith("Successfully"))
                {
                    progress?.Report(new InstallProgressReport("正在安装依赖（pip）", 70, Detail: line.Trim()));
                }
            },
            // Same isolation as the package's launcher .cmd.
            environment: new Dictionary<string, string>
            {
                ["PYTHONHOME"] = "",
                ["PYTHONPATH"] = "",
                ["PYTHONNOUSERSITE"] = "1",
                ["VIRTUAL_ENV"] = ""
            },
            cancellationToken: ct).ConfigureAwait(false);

        if (result.ExitCode != 0)
            throw new InvalidOperationException($"pip install 失败（退出码 {result.ExitCode}）: {GitCli.LastLines(result.StdErr)}");
    }

    private async Task<string?> ShowFileAsync(PyAppifyApp app, string commit, string requirements, CancellationToken ct)
    {
        var file = RequirementsFile(requirements);
        if (file is null) return null;
        var result = await GitCli.RunAsync(app.AppDir, GitDirArgs(app.RepoDir, app).Concat(new[] { "show", $"{commit}:{file}" }), ct)
            .ConfigureAwait(false);
        return result.ExitCode == 0 ? Normalize(result.StdOut) : null;
    }

    private static string? ReadWorkingFile(PyAppifyApp app, string requirements)
    {
        var file = RequirementsFile(requirements);
        if (file is null) return null;
        var path = Path.Combine(app.WorkingDir, file);
        return File.Exists(path) ? Normalize(File.ReadAllText(path)) : null;
    }

    private static string? RequirementsFile(string requirements)
        => string.IsNullOrWhiteSpace(requirements)
            ? null
            : requirements.EndsWith(".txt", StringComparison.OrdinalIgnoreCase) ? requirements : "pyproject.toml";

    private static string Normalize(string text) => text.Replace("\r\n", "\n").TrimEnd();

    [GeneratedRegex(@"^(\s*set\s+""PYAPPIFY_APP_(?:STARTING_)?VERSION=)[^""]*("".*)$", RegexOptions.IgnoreCase | RegexOptions.Multiline)]
    private static partial Regex LauncherVersionLine();

    /// <summary>Records the new version in app.json and in the package's launcher .cmd files.</summary>
    private static void WriteVersion(PyAppifyApp app, string version)
    {
        var root = JsonNode.Parse(File.ReadAllText(app.AppJsonPath))!;
        root["current_version"] = version;
        File.WriteAllText(app.AppJsonPath, root.ToJsonString(new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        }));

        foreach (var cmd in Directory.EnumerateFiles(app.InstallRoot, "*.cmd", SearchOption.TopDirectoryOnly))
        {
            var text = File.ReadAllText(cmd);
            var updated = LauncherVersionLine().Replace(text, m => m.Groups[1].Value + version + m.Groups[2].Value);
            if (!ReferenceEquals(updated, text) && updated != text)
                File.WriteAllText(cmd, updated);
        }
    }

    private static string[] GitDirArgs(string gitDir, PyAppifyApp app)
        => new[] { "--git-dir=" + gitDir, "--work-tree=" + app.WorkingDir };

    private static Task<string> Git(PyAppifyApp app, string[] args, CancellationToken ct)
        => GitIn(app.RepoDir, app, args, ct);

    private static Task<string> GitIn(string gitDir, PyAppifyApp app, string[] args, CancellationToken ct)
        => GitCli.CheckedAsync(app.AppDir, GitDirArgs(gitDir, app).Concat(args), ct);
}
