using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

/// <summary>Routes "latest release" lookups to the right backend for each manifest's source type.</summary>
public sealed class ReleaseResolverService
{
    private readonly GitHubReleaseService _gitHub;
    private readonly MirrorChyanService _mirrorChyan;
    private readonly GitCheckoutService _gitCheckout;
    private readonly PyAppifyUpdateService _pyAppify;
    private readonly AppPaths _paths;

    public ReleaseResolverService(
        GitHubReleaseService gitHub,
        MirrorChyanService mirrorChyan,
        GitCheckoutService gitCheckout,
        PyAppifyUpdateService pyAppify,
        AppPaths paths)
    {
        _gitHub = gitHub;
        _mirrorChyan = mirrorChyan;
        _gitCheckout = gitCheckout;
        _pyAppify = pyAppify;
        _paths = paths;
    }

    /// <summary>
    /// The pyappify app of an install downloaded from GitHub or added locally, which then updates
    /// incrementally through git instead of downloading the whole package again. Null for other installs.
    /// </summary>
    public PyAppifyApp? FindIncrementalApp(ScriptManifest manifest)
    {
        if (manifest.Source.Type is not (DownloadSourceType.GitHubRelease or DownloadSourceType.Local)) return null;
        var installDir = _paths.ResolveInstallDirectory(manifest);
        return File.Exists(_paths.ResolveExecutablePath(manifest)) ? PyAppifyUpdateService.FindApp(installDir) : null;
    }

    /// <summary>
    /// The pyappify app to update incrementally with git, or null to download the package instead.
    /// The git update needs Git for Windows; without it the project's normal download source is used
    /// (OK-WW installs from a pyappify package even on PCs without git).
    /// </summary>
    public PyAppifyApp? FindGitUpdatableApp(ScriptManifest manifest)
        => GitCli.IsAvailable() ? FindIncrementalApp(manifest) : null;

    /// <summary>
    /// Reads the installed version from a local pyappify app.json when available.
    /// </summary>
    public string? TryReadLocalInstalledVersion(ScriptManifest manifest)
    {
        if (manifest.AppAdapter == ScriptAppAdapter.Maa)
            return TryReadMaaVersion(_paths.ResolveInstallDirectory(manifest));

        var app = FindIncrementalApp(manifest);
        if (app is null) return null;
        try
        {
            var version = PyAppifyUpdateService.ReadAppJson(app).CurrentVersion;
            return string.IsNullOrWhiteSpace(version) ? null : version.Trim();
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// The version of an MAA install as its own files report it. MAA updates itself, so the version
    /// recorded when OK-Manager installed it goes stale. MAA.dll (the WPF GUI assembly) carries the
    /// full release tag as its product version; MAA.exe is a native stub with only the numeric part.
    /// </summary>
    public static string? TryReadMaaVersion(string installDir)
    {
        foreach (var file in new[] { "MAA.dll", "MAA.exe" })
        {
            var path = Path.Combine(installDir, file);
            if (!File.Exists(path)) continue;
            try
            {
                var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(path).ProductVersion;
                if (string.IsNullOrWhiteSpace(version)) continue;
                var plus = version.IndexOf('+');
                if (plus >= 0) version = version[..plus];
                version = version.Trim();
                // 0.0.1 is the placeholder of a local, untagged build.
                if (version.Length == 0 || version.TrimStart('v', 'V') == "0.0.1") continue;
                return version;
            }
            catch
            {
                // Unreadable version resource: try the next file.
            }
        }

        return null;
    }

    /// <summary>
    /// Returns the manifest to pass to <see cref="InstallerService.InstallAsync"/> for a release.
    /// For <see cref="DownloadSourceType.Local"/> installs, substitutes the resolved download source
    /// while preserving the local <see cref="ScriptManifest.InstallDirectory"/>.
    /// </summary>
    public ScriptManifest CreateInstallManifest(ScriptManifest manifest, ReleaseInfo release)
    {
        if (manifest.Source.Type != DownloadSourceType.Local)
            return manifest;

        var source = release.ResolvedSource
                     ?? SelectLocalDownloadSources(manifest).FirstOrDefault()
                     ?? throw new InvalidOperationException("该项目没有配置可用的在线更新源。");

        return CloneWithSource(manifest, source);
    }

    public Task<ReleaseInfo> CheckLatestReleaseAsync(
        ScriptManifest manifest,
        CancellationToken cancellationToken = default)
        => manifest.Source.Type switch
        {
            DownloadSourceType.MirrorChyan => _mirrorChyan.CheckLatestReleaseAsync(manifest, currentVersion: null, cancellationToken),
            DownloadSourceType.GitCheckout => _gitCheckout.CheckLatestAsync(manifest, cancellationToken),
            DownloadSourceType.GitHubRelease or DownloadSourceType.Local when FindGitUpdatableApp(manifest) is { } app
                => _pyAppify.CheckLatestAsync(manifest, app, cancellationToken),
            DownloadSourceType.Local => CheckLocalLatestReleaseAsync(manifest, cancellationToken),
            _ => _gitHub.CheckLatestReleaseAsync(manifest, cancellationToken)
        };

    /// <summary>
    /// For a project installed from MirrorChyan, asks MirrorChyan for an incremental package from
    /// <paramref name="installedVersion"/> to the latest version. Returns null when MirrorChyan only
    /// has the full package (not every update has an incremental one), the project does not come
    /// from MirrorChyan, or the request fails; the caller then downloads the full package.
    /// </summary>
    public async Task<ReleaseInfo?> TryCheckIncrementalReleaseAsync(
        ScriptManifest manifest,
        string? installedVersion,
        CancellationToken cancellationToken = default,
        ReleaseInfo? knownRelease = null)
    {
        if (string.IsNullOrWhiteSpace(installedVersion))
            return null;

        var effectiveManifest = manifest.Source.Type == DownloadSourceType.Local && knownRelease is not null
            ? CreateInstallManifest(manifest, knownRelease)
            : manifest;

        if (effectiveManifest.Source.Type != DownloadSourceType.MirrorChyan)
            return null;

        try
        {
            var release = await _mirrorChyan.CheckLatestReleaseAsync(effectiveManifest, installedVersion, cancellationToken).ConfigureAwait(false);
            if (!release.IsIncremental)
                return null;

            if (manifest.Source.Type == DownloadSourceType.Local)
                release.ResolvedSource = effectiveManifest.Source;
            return release;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private async Task<ReleaseInfo> CheckLocalLatestReleaseAsync(
        ScriptManifest manifest,
        CancellationToken cancellationToken)
    {
        var candidates = SelectLocalDownloadSources(manifest);
        if (candidates.Count == 0)
            throw new InvalidOperationException("该项目没有配置可用的在线更新源。");

        Exception? lastError = null;
        foreach (var source in candidates)
        {
            var effective = CloneWithSource(manifest, source);
            try
            {
                var release = source.Type == DownloadSourceType.MirrorChyan
                    ? await _mirrorChyan.CheckLatestReleaseAsync(effective, currentVersion: null, cancellationToken).ConfigureAwait(false)
                    : await _gitHub.CheckLatestReleaseAsync(effective, cancellationToken).ConfigureAwait(false);
                release.ResolvedSource = source;
                return release;
            }
            catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                lastError = ex;
            }
        }

        throw lastError ?? new InvalidOperationException("该项目没有配置可用的在线更新源。");
    }

    private IReadOnlyList<DownloadSource> SelectLocalDownloadSources(ScriptManifest manifest)
    {
        var downloadable = manifest.GetDownloadSources()
            .Where(s => s.Type is not (DownloadSourceType.Local or DownloadSourceType.GitCheckout))
            .ToList();

        if (_mirrorChyan.HasCdk)
            return downloadable;

        var nonMirror = downloadable.Where(s => s.Type != DownloadSourceType.MirrorChyan).ToList();
        return nonMirror.Count > 0 ? nonMirror : downloadable;
    }

    private static ScriptManifest CloneWithSource(ScriptManifest manifest, DownloadSource source)
    {
        var copy = System.Text.Json.JsonSerializer.Deserialize<ScriptManifest>(
            System.Text.Json.JsonSerializer.Serialize(manifest, ManifestService.JsonOptions),
            ManifestService.JsonOptions)!;
        copy.ManifestPath = manifest.ManifestPath;
        copy.Source = source;
        return copy;
    }
}
