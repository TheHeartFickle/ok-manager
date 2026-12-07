using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public sealed class GitHubReleaseService : IDisposable
{
    private readonly HttpClient _http;
    private readonly bool _ownsHttpClient;

    public GitHubReleaseService(HttpClient? httpClient = null)
    {
        if (httpClient is not null)
        {
            _http = httpClient;
            _ownsHttpClient = false;
        }
        else
        {
            _http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            _http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("OK-Manager", "1.0"));
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));

            // Signed-in requests get 5,000 API calls an hour instead of 60 per IP.
            _token = new Lazy<Task<string?>>(ResolveTokenAsync);
            _ownsHttpClient = true;
        }
    }

    /// <summary>The user's GitHub token, resolved on first use; null for an injected client.</summary>
    private readonly Lazy<Task<string?>>? _token;
    private volatile bool _tokenRejected;

    /// <summary>
    /// A GitHub token from GITHUB_TOKEN / GH_TOKEN, or from the GitHub CLI when the user is signed in
    /// with <c>gh auth login</c>. Null when none is available.
    /// </summary>
    private static async Task<string?> ResolveTokenAsync()
    {
        foreach (var name in new[] { "GITHUB_TOKEN", "GH_TOKEN" })
        {
            var value = Environment.GetEnvironmentVariable(name);
            if (!string.IsNullOrWhiteSpace(value))
                return value.Trim();
        }

        foreach (var gh in GhCandidates())
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo(gh, "auth token --hostname github.com")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true
                };
                psi.Environment["GH_PROMPT_DISABLED"] = "1";
                using var process = System.Diagnostics.Process.Start(psi);
                if (process is null) continue;
                process.StandardInput.Close();

                var output = process.StandardOutput.ReadToEndAsync();
                _ = process.StandardError.ReadToEndAsync();
                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                try
                {
                    await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    try { process.Kill(entireProcessTree: true); } catch { /* already gone */ }
                    return null;
                }

                if (process.ExitCode != 0) return null; // installed but not signed in
                var token = (await output.ConfigureAwait(false)).Trim();
                return token.Length > 0 && !token.Contains(' ') ? token : null;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // Not at this location; try the next one.
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    private static IEnumerable<string> GhCandidates()
    {
        yield return "gh"; // on PATH
        foreach (var root in new[]
                 {
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                     Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                     Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs")
                 })
        {
            if (string.IsNullOrEmpty(root)) continue;
            var path = Path.Combine(root, "GitHub CLI", "gh.exe");
            if (File.Exists(path)) yield return path;
        }
    }

    /// <summary>GET a GitHub API URL, signed in when a token is available; retries anonymously if the token is rejected.</summary>
    private async Task<HttpResponseMessage> GetApiAsync(string url, CancellationToken cancellationToken)
    {
        var token = _token is not null && !_tokenRejected ? await _token.Value.ConfigureAwait(false) : null;

        using (var request = new HttpRequestMessage(HttpMethod.Get, url))
        {
            if (token is not null)
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            if (token is null || response.StatusCode != HttpStatusCode.Unauthorized)
                return response;
            response.Dispose();
        }

        // Expired or revoked token: stop using it for this session and fall back to anonymous access.
        _tokenRejected = true;
        return await _http.GetAsync(url, cancellationToken).ConfigureAwait(false);
    }

    public async Task<ReleaseInfo> CheckLatestReleaseAsync(
        ScriptManifest manifest,
        CancellationToken cancellationToken = default)
    {
        var source = manifest.Source;
        if (source.Type == DownloadSourceType.DirectUrl)
        {
            return ResolveDirectUrlRelease(source);
        }

        if (string.IsNullOrWhiteSpace(source.Repo) || !source.Repo.Contains('/'))
        {
            throw new InvalidOperationException($"Invalid GitHub repo '{source.Repo}'. Expected 'owner/repo'.");
        }

        var repo = source.Repo.Trim();
        var release = await FetchReleaseDtoAsync(repo, source.IncludePrereleases, cancellationToken)
            .ConfigureAwait(false);

        var matchedAsset = SelectBestAsset(release.Assets, source.AssetPattern);
        if (matchedAsset is null && source.AssetReleaseLookback > 0)
        {
            // The newest release may only carry backend packages (e.g. a .whl) while the installable
            // frontend stays on an older release; walk back until one carries a matching asset.
            var older = await FindOlderReleaseWithAssetAsync(repo, source, cancellationToken).ConfigureAwait(false);
            if (older is not null)
            {
                release = older;
                matchedAsset = SelectBestAsset(older.Assets, source.AssetPattern);
            }
        }

        if (matchedAsset is null)
        {
            var available = string.Join(", ", release.Assets.Select(a => a.Name));
            throw new InvalidOperationException(
                $"No release asset matched pattern '{source.AssetPattern}' in release '{release.TagName}'. Available assets: {available}");
        }

        return new ReleaseInfo
        {
            TagName = release.TagName,
            Version = NormalizeVersion(release.TagName),
            Name = string.IsNullOrWhiteSpace(release.Name) ? release.TagName : release.Name,
            PublishedAt = release.PublishedAt,
            HtmlUrl = release.HtmlUrl,
            AssetName = matchedAsset.Name,
            AssetDownloadUrl = matchedAsset.BrowserDownloadUrl,
            AssetSizeBytes = matchedAsset.Size,
            IsPrerelease = release.Prerelease
        };
    }

    /// <summary>
    /// The newest of the latest <see cref="DownloadSource.AssetReleaseLookback"/> + 1 published releases
    /// whose assets match the source's pattern; null when none does. Cached like the latest release, so
    /// repeated update checks cost no extra API calls.
    /// </summary>
    private async Task<GitHubReleaseDto?> FindOlderReleaseWithAssetAsync(
        string repo,
        DownloadSource source,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"{repo}|{source.IncludePrereleases}|lookback:{source.AssetReleaseLookback}|{source.AssetPattern}";
        if (_cache.TryGetValue(cacheKey, out var cached) && DateTimeOffset.UtcNow - cached.FetchedAt < CacheTtl)
            return cached.Release;

        // One page of 100 covers any sensible lookback even after drafts and prereleases are skipped.
        using var response = await GetApiAsync($"https://api.github.com/repos/{repo}/releases?per_page=100", cancellationToken)
            .ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            await ThrowApiErrorAsync(response, repo, cancellationToken).ConfigureAwait(false);

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var releases = await JsonSerializer
            .DeserializeAsync<List<GitHubReleaseDto>>(stream, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var found = releases?
            .Where(r => !r.Draft && (source.IncludePrereleases || !r.Prerelease))
            .Take(source.AssetReleaseLookback + 1)
            .FirstOrDefault(r => SelectBestAsset(r.Assets, source.AssetPattern) is not null);

        if (found is not null)
            _cache[cacheKey] = (found, DateTimeOffset.UtcNow);
        return found;
    }

    /// <summary>Latest published release of <paramref name="repo"/> ("owner/name"), including its notes and asset digests.</summary>
    public Task<GitHubReleaseDto> FetchLatestReleaseAsync(
        string repo,
        bool includePrereleases = false,
        CancellationToken cancellationToken = default)
        => FetchReleaseDtoAsync(repo, includePrereleases, cancellationToken);

    /// <summary>How long a fetched release is reused before GitHub is asked again.</summary>
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    private readonly ConcurrentDictionary<string, (GitHubReleaseDto Release, DateTimeOffset FetchedAt)> _cache =
        new(StringComparer.OrdinalIgnoreCase);

    private async Task<GitHubReleaseDto> FetchReleaseDtoAsync(
        string repo,
        bool includePrereleases,
        CancellationToken cancellationToken)
    {
        var cacheKey = $"{repo}|{includePrereleases}";
        if (_cache.TryGetValue(cacheKey, out var cached) && DateTimeOffset.UtcNow - cached.FetchedAt < CacheTtl)
            return cached.Release;

        GitHubReleaseDto release;
        try
        {
            release = await FetchFromApiAsync(repo, includePrereleases, cancellationToken).ConfigureAwait(false);
        }
        catch (GitHubRateLimitException rateLimited)
        {
            // The anonymous API allows only 60 requests an hour per IP (often shared behind a proxy or NAT).
            // The github.com web pages are not counted against it, so read the release from there instead.
            try
            {
                release = await FetchFromWebAsync(repo, includePrereleases, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception webError) when (webError is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
            {
                if (cached.Release is not null)
                    return cached.Release;
                throw new HttpRequestException($"{rateLimited.Message}; github.com fallback failed: {webError.Message}", webError);
            }
        }

        _cache[cacheKey] = (release, DateTimeOffset.UtcNow);
        return release;
    }

    private async Task<GitHubReleaseDto> FetchFromApiAsync(
        string repo,
        bool includePrereleases,
        CancellationToken cancellationToken)
    {
        if (!includePrereleases)
        {
            var latestUrl = $"https://api.github.com/repos/{repo}/releases/latest";
            using var latestResp = await GetApiAsync(latestUrl, cancellationToken).ConfigureAwait(false);
            if (latestResp.IsSuccessStatusCode)
            {
                await using var stream = await latestResp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
                var dto = await JsonSerializer.DeserializeAsync<GitHubReleaseDto>(stream, cancellationToken: cancellationToken)
                    .ConfigureAwait(false);
                if (dto is not null)
                    return dto;
            }
            else if (latestResp.StatusCode != HttpStatusCode.NotFound)
            {
                await ThrowApiErrorAsync(latestResp, repo, cancellationToken).ConfigureAwait(false);
            }
        }

        var listUrl = $"https://api.github.com/repos/{repo}/releases?per_page=10";
        using var listResp = await GetApiAsync(listUrl, cancellationToken).ConfigureAwait(false);
        if (!listResp.IsSuccessStatusCode)
        {
            await ThrowApiErrorAsync(listResp, repo, cancellationToken).ConfigureAwait(false);
        }

        await using var listStream = await listResp.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        var releases = await JsonSerializer.DeserializeAsync<List<GitHubReleaseDto>>(listStream, cancellationToken: cancellationToken)
            .ConfigureAwait(false);

        var selected = releases?
            .Where(r => !r.Draft && (includePrereleases || !r.Prerelease))
            .FirstOrDefault();

        return selected ?? throw new InvalidOperationException($"No published releases found for GitHub repo '{repo}'.");
    }

    private static async Task ThrowApiErrorAsync(HttpResponseMessage response, string repo, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        var status = $"{(int)response.StatusCode} {response.ReasonPhrase}";

        var remaining = response.Headers.TryGetValues("X-RateLimit-Remaining", out var r) ? r.FirstOrDefault() : null;
        var isRateLimited = response.StatusCode == HttpStatusCode.TooManyRequests ||
                            (response.StatusCode == HttpStatusCode.Forbidden &&
                             (remaining == "0" || body.Contains("rate limit", StringComparison.OrdinalIgnoreCase)));
        if (isRateLimited)
        {
            var reset = response.Headers.TryGetValues("X-RateLimit-Reset", out var v) &&
                        long.TryParse(v.FirstOrDefault(), out var epoch)
                ? $", resets at {DateTimeOffset.FromUnixTimeSeconds(epoch).ToLocalTime():HH:mm}"
                : string.Empty;
            throw new GitHubRateLimitException($"GitHub API rate limit exceeded ({status}) for {repo}{reset}");
        }

        throw new HttpRequestException($"GitHub API error ({status}) for {repo}: {Truncate(body, 220)}");
    }

    /// <summary>
    /// Reads a release from the github.com web pages, which do not count against the API rate limit:
    /// the latest tag from the /releases/latest redirect (or the releases feed when prereleases count),
    /// then its assets from the expanded_assets fragment. Release notes are not available this way.
    /// </summary>
    private async Task<GitHubReleaseDto> FetchFromWebAsync(
        string repo,
        bool includePrereleases,
        CancellationToken cancellationToken)
    {
        var tag = includePrereleases
            ? await FetchLatestTagFromFeedAsync(repo, cancellationToken).ConfigureAwait(false)
            : await FetchLatestTagFromRedirectAsync(repo, cancellationToken).ConfigureAwait(false);

        var assetsUrl = $"https://github.com/{repo}/releases/expanded_assets/{Uri.EscapeDataString(tag)}";
        var html = await GetWebTextAsync(assetsUrl, cancellationToken).ConfigureAwait(false);

        return new GitHubReleaseDto
        {
            TagName = tag,
            Name = tag,
            HtmlUrl = $"https://github.com/{repo}/releases/tag/{Uri.EscapeDataString(tag)}",
            Assets = ParseExpandedAssets(html)
        };
    }

    private async Task<string> FetchLatestTagFromRedirectAsync(string repo, CancellationToken cancellationToken)
    {
        using var request = CreateWebRequest($"https://github.com/{repo}/releases/latest");
        using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
            .ConfigureAwait(false);

        // With redirects followed the final URL holds the tag; without, the Location header does.
        var candidates = new[] { response.Headers.Location, response.RequestMessage?.RequestUri };
        foreach (var uri in candidates)
        {
            if (uri is null) continue;
            var match = TagInUrlRegex.Match(uri.OriginalString);
            if (match.Success)
                return Uri.UnescapeDataString(match.Groups[1].Value);
        }

        throw new InvalidOperationException(response.StatusCode == HttpStatusCode.NotFound
            ? $"No published releases found for GitHub repo '{repo}'."
            : $"github.com did not redirect to a release tag for {repo} ({(int)response.StatusCode} {response.ReasonPhrase}).");
    }

    private async Task<string> FetchLatestTagFromFeedAsync(string repo, CancellationToken cancellationToken)
    {
        var atom = await GetWebTextAsync($"https://github.com/{repo}/releases.atom", cancellationToken).ConfigureAwait(false);
        var match = TagInUrlRegex.Match(atom);
        return match.Success
            ? Uri.UnescapeDataString(System.Net.WebUtility.HtmlDecode(match.Groups[1].Value))
            : throw new InvalidOperationException($"No published releases found for GitHub repo '{repo}'.");
    }

    private async Task<string> GetWebTextAsync(string url, CancellationToken cancellationToken)
    {
        using var request = CreateWebRequest(url);
        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{url} returned {(int)response.StatusCode} {response.ReasonPhrase}");
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    private static HttpRequestMessage CreateWebRequest(string url)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Accept.Clear();
        request.Headers.Accept.ParseAdd("text/html,application/atom+xml,*/*");
        return request;
    }

    private static readonly Regex TagInUrlRegex =
        new(@"/releases/tag/([^""'<>\s?#]+)", RegexOptions.CultureInvariant);

    private static readonly Regex AssetLinkRegex =
        new(@"href=""(/[^""]+/releases/download/[^""]+)""", RegexOptions.CultureInvariant);

    private static readonly Regex DigestRegex =
        new(@"sha256:[0-9a-fA-F]{64}", RegexOptions.CultureInvariant);

    private static readonly Regex SizeRegex =
        new(@">\s*(\d+(?:\.\d+)?)\s*(Bytes|KB|MB|GB)\s*<", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

    /// <summary>Asset links of a github.com expanded_assets fragment, each with its digest and approximate size.</summary>
    public static List<GitHubAssetDto> ParseExpandedAssets(string html)
    {
        var assets = new List<GitHubAssetDto>();
        var links = AssetLinkRegex.Matches(html);
        for (var i = 0; i < links.Count; i++)
        {
            var path = System.Net.WebUtility.HtmlDecode(links[i].Groups[1].Value);
            var name = Uri.UnescapeDataString(path[(path.LastIndexOf('/') + 1)..]);
            if (assets.Any(a => a.Name == name)) continue;

            // The digest and size of an asset sit between its link and the next one.
            var start = links[i].Index + links[i].Length;
            var end = i + 1 < links.Count ? links[i + 1].Index : html.Length;
            var segment = html[start..end];

            var digest = DigestRegex.Match(segment);
            var size = SizeRegex.Match(segment);
            assets.Add(new GitHubAssetDto
            {
                Name = name,
                BrowserDownloadUrl = "https://github.com" + path,
                Digest = digest.Success ? digest.Value.ToLowerInvariant() : null,
                Size = size.Success ? ParseApproximateSize(size.Groups[1].Value, size.Groups[2].Value) : 0
            });
        }
        return assets;
    }

    private static long ParseApproximateSize(string number, string unit)
    {
        if (!double.TryParse(number, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var value))
            return 0;
        var multiplier = unit.ToUpperInvariant() switch
        {
            "KB" => 1024d,
            "MB" => 1024d * 1024,
            "GB" => 1024d * 1024 * 1024,
            _ => 1d
        };
        return (long)(value * multiplier);
    }

    private sealed class GitHubRateLimitException(string message) : HttpRequestException(message);

    private static ReleaseInfo ResolveDirectUrlRelease(DownloadSource source)
    {
        if (string.IsNullOrWhiteSpace(source.DirectUrl))
            throw new InvalidOperationException("DirectUrl is empty.");

        var uri = new Uri(source.DirectUrl);
        var fileName = Path.GetFileName(uri.LocalPath);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            fileName = "package.zip";
        }

        return new ReleaseInfo
        {
            TagName = "direct",
            Version = "direct",
            Name = fileName,
            AssetName = fileName,
            AssetDownloadUrl = source.DirectUrl,
            AssetSizeBytes = 0,
            HtmlUrl = source.DirectUrl
        };
    }

    public static GitHubAssetDto? SelectBestAsset(IReadOnlyList<GitHubAssetDto> assets, string patternList)
    {
        if (assets.Count == 0)
            return null;

        var patterns = (string.IsNullOrWhiteSpace(patternList) ? "*" : patternList)
            .Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var pattern in patterns)
        {
            var regex = WildcardToRegex(pattern);
            var match = assets.FirstOrDefault(a => regex.IsMatch(a.Name));
            if (match is not null)
                return match;
        }

        return null;
    }

    public static bool MatchesWildcard(string text, string pattern)
        => WildcardToRegex(pattern).IsMatch(text);

    public static string NormalizeVersion(string? raw)
        => string.IsNullOrWhiteSpace(raw) ? string.Empty : raw.Trim().TrimStart('v', 'V');

    private static Regex WildcardToRegex(string wildcard)
    {
        var escaped = Regex.Escape(wildcard)
            .Replace("\\*", ".*")
            .Replace("\\?", ".");
        return new Regex($"^{escaped}$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    private static string Truncate(string s, int max)
        => s.Length <= max ? s : s[..max] + "...";

    public void Dispose()
    {
        if (_ownsHttpClient)
        {
            _http.Dispose();
        }
    }

    public sealed class GitHubReleaseDto
    {
        [JsonPropertyName("tag_name")]
        public string TagName { get; set; } = string.Empty;

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("html_url")]
        public string? HtmlUrl { get; set; }

        [JsonPropertyName("body")]
        public string? Body { get; set; }

        [JsonPropertyName("draft")]
        public bool Draft { get; set; }

        [JsonPropertyName("prerelease")]
        public bool Prerelease { get; set; }

        [JsonPropertyName("published_at")]
        public DateTimeOffset? PublishedAt { get; set; }

        [JsonPropertyName("assets")]
        public List<GitHubAssetDto> Assets { get; set; } = new();
    }

    public sealed class GitHubAssetDto
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("browser_download_url")]
        public string BrowserDownloadUrl { get; set; } = string.Empty;

        [JsonPropertyName("size")]
        public long Size { get; set; }

        /// <summary>"sha256:&lt;hex&gt;" for assets uploaded after GitHub started recording digests.</summary>
        [JsonPropertyName("digest")]
        public string? Digest { get; set; }
    }
}
