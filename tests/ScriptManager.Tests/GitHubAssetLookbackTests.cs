using System.Net;
using System.Text;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.Tests;

public sealed class GitHubAssetLookbackTests
{
    // Mirrors nikkigallery/Whimbox: the newest release ships only the backend wheel, the installer stays on 3.2.2.
    private const string Latest = """
        {"tag_name":"3.2.3","prerelease":false,"draft":false,
         "assets":[{"name":"whimbox-3.2.3-py3-none-any.whl","browser_download_url":"https://dl/3.2.3.whl","size":1}]}
        """;

    private const string List = """
        [
          {"tag_name":"3.3.0-beta","prerelease":true,"draft":false,
           "assets":[{"name":"whimbox_app-setup-3.3.0-beta.exe","browser_download_url":"https://dl/beta.exe","size":1}]},
          {"tag_name":"3.2.3","prerelease":false,"draft":false,
           "assets":[{"name":"whimbox-3.2.3-py3-none-any.whl","browser_download_url":"https://dl/3.2.3.whl","size":1}]},
          {"tag_name":"3.2.2","prerelease":false,"draft":false,
           "assets":[{"name":"whimbox-3.2.2-py3-none-any.whl","browser_download_url":"https://dl/3.2.2.whl","size":1},
                     {"name":"whimbox_app-setup-3.2.2.exe","browser_download_url":"https://dl/3.2.2.exe","size":42}]},
          {"tag_name":"3.2.1","prerelease":false,"draft":false,
           "assets":[{"name":"whimbox_app-setup-3.2.1.exe","browser_download_url":"https://dl/3.2.1.exe","size":1}]}
        ]
        """;

    private static ScriptManifest Manifest(int lookback) => new()
    {
        Source = new DownloadSource
        {
            Type = DownloadSourceType.GitHubRelease,
            Repo = "nikkigallery/Whimbox",
            AssetPattern = "whimbox_app-setup-*.exe",
            AssetReleaseLookback = lookback
        }
    };

    private static (HttpClient Http, Func<int> ListCalls) Server()
    {
        var listCalls = 0;
        var http = new HttpClient(new FuncHandler(req =>
        {
            var path = req.RequestUri!.AbsolutePath;
            if (path.EndsWith("/releases/latest"))
                return Json(Latest);
            if (path.EndsWith("/releases"))
            {
                listCalls++;
                return Json(List);
            }
            return new HttpResponseMessage(HttpStatusCode.NotFound);
        }));
        return (http, () => listCalls);
    }

    [Fact]
    public async Task LooksBackToTheNewestStableReleaseWithAMatchingAsset()
    {
        var (http, listCalls) = Server();
        using var _ = http;
        using var service = new GitHubReleaseService(http);

        var release = await service.CheckLatestReleaseAsync(Manifest(lookback: 5));

        Assert.Equal("3.2.2", release.TagName);
        Assert.Equal("whimbox_app-setup-3.2.2.exe", release.AssetName);
        Assert.Equal("https://dl/3.2.2.exe", release.AssetDownloadUrl);
        Assert.False(release.IsPrerelease);

        // A second check within the cache window does not list releases again.
        await service.CheckLatestReleaseAsync(Manifest(lookback: 5));
        Assert.Equal(1, listCalls());
    }

    [Fact]
    public async Task LookbackCountsOnlyStableReleases()
    {
        // 3.2.3 is release 0 and 3.2.2 release 1: a lookback of 1 reaches it even though a prerelease is listed first.
        var (http, _) = Server();
        using var __ = http;
        using var service = new GitHubReleaseService(http);

        var release = await service.CheckLatestReleaseAsync(Manifest(lookback: 1));

        Assert.Equal("3.2.2", release.TagName);
    }

    [Fact]
    public async Task WithoutLookbackAMissingAssetStillFails()
    {
        var (http, listCalls) = Server();
        using var _ = http;
        using var service = new GitHubReleaseService(http);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.CheckLatestReleaseAsync(Manifest(lookback: 0)));

        Assert.Contains("3.2.3", ex.Message);
        Assert.Equal(0, listCalls());
    }

    private static HttpResponseMessage Json(string body)
        => new(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FuncHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var response = handler(request);
            response.RequestMessage ??= request;
            return Task.FromResult(response);
        }
    }
}
