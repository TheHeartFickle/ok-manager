using System.Net;
using System.Text;
using System.Text.Json;
using ScriptManager.Core.Services;

namespace ScriptManager.Tests;

public sealed class AppUpdateTests : IDisposable
{
    private readonly string _root;
    private readonly string _app;
    private readonly string _payload;

    public AppUpdateTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ScriptManagerTests_" + Guid.NewGuid().ToString("N"));
        _app = Path.Combine(_root, "app");
        _payload = Path.Combine(_root, "payload");
        Directory.CreateDirectory(_app);
        Directory.CreateDirectory(_payload);
    }

    private static void Write(string dir, string rel, string content)
    {
        var path = Path.Combine(dir, rel);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
    }

    private static void WriteManifest(string dir, params string[] files)
    {
        var manifest = new AppFileManifest
        {
            Version = "1.0.0",
            Files = files.Select(f => new AppFileEntry { Path = f }).ToList()
        };
        File.WriteAllText(Path.Combine(dir, AppUpdateService.FileManifestName), JsonSerializer.Serialize(manifest));
    }

    [Theory]
    [InlineData("1.2.4", "1.2.3", 1)]
    [InlineData("v1.10.0", "1.9.9", 1)]
    [InlineData("1.2.3", "v1.2.3", 0)]
    [InlineData("1.2.3", "1.2.3-beta.1", 1)]
    [InlineData("1.2.3-beta.2", "1.2.3-beta.1", 1)]
    [InlineData("1.2.3+abc", "1.2.3", 0)]
    [InlineData("garbage", "0.0.1", -1)]
    public void CompareVersions_OrdersSemanticVersions(string a, string b, int expected)
    {
        Assert.Equal(expected, Math.Sign(AppUpdateService.CompareVersions(a, b)));
    }

    [Theory]
    [InlineData("2.6.2", "2.3.3", false)]
    [InlineData("v2.6.2", "2.3.3", false)]
    [InlineData("2.3.3", "2.6.2", true)]
    [InlineData("2.6.2", "v2.6.2", false)]
    [InlineData("1.2.3-beta.1", "1.2.3", true)]
    [InlineData("1.2.3", "1.2.3-beta.1", false)]
    [InlineData(null, "1.0.0", true)]
    [InlineData("", "1.0.0", true)]
    [InlineData("1.0.0", null, false)]
    [InlineData("abc1234", "def5678", true)]
    [InlineData("abc1234", "abc1234", false)]
    public void IsUpdateAvailable_DoesNotOfferDowngrades(string? installed, string? latest, bool expected)
    {
        Assert.Equal(expected, AppUpdateService.IsUpdateAvailable(installed, latest));
    }

    [Fact]
    public void ApplyUpdate_ReplacesAddsAndRemovesFiles_AndKeepsUserData()
    {
        Write(_app, "ScriptManager.App.exe", "old exe");
        Write(_app, "Old.dll", "dropped in new version");
        Write(_app, "scripts/okww.json", "old manifest");
        Write(_app, "state.json", "user state");
        Write(_app, "installed/okww/ok-ww.exe", "user project");
        Write(_app, "NotInManifest.txt", "unknown file, left alone");
        WriteManifest(_app, "ScriptManager.App.exe", "Old.dll", "scripts/okww.json", "state.json", "installed/okww/ok-ww.exe");

        Write(_payload, "ScriptManager.App.exe", "new exe");
        Write(_payload, "New.dll", "new");
        Write(_payload, "scripts/okww.json", "new manifest");
        Write(_payload, "state.json", "must not overwrite");
        WriteManifest(_payload, "ScriptManager.App.exe", "New.dll", "scripts/okww.json");

        // Simulate a loaded file: rename must still work while it is open with delete sharing.
        using (new FileStream(Path.Combine(_app, "ScriptManager.App.exe"), FileMode.Open, FileAccess.Read,
                   FileShare.Read | FileShare.Delete))
        {
            AppUpdateService.ApplyUpdate(_payload, _app);
        }

        Assert.Equal("new exe", File.ReadAllText(Path.Combine(_app, "ScriptManager.App.exe")));
        Assert.Equal("new", File.ReadAllText(Path.Combine(_app, "New.dll")));
        Assert.Equal("new manifest", File.ReadAllText(Path.Combine(_app, "scripts/okww.json")));
        Assert.False(File.Exists(Path.Combine(_app, "Old.dll")));
        Assert.Equal("user state", File.ReadAllText(Path.Combine(_app, "state.json")));
        Assert.Equal("user project", File.ReadAllText(Path.Combine(_app, "installed/okww/ok-ww.exe")));
        Assert.True(File.Exists(Path.Combine(_app, "NotInManifest.txt")));
        Assert.Contains("New.dll", File.ReadAllText(Path.Combine(_app, AppUpdateService.FileManifestName)));

        Assert.True(File.Exists(Path.Combine(_app, "ScriptManager.App.exe.old")));
        AppUpdateService.CleanupAfterUpdate(_app);
        Assert.False(File.Exists(Path.Combine(_app, "ScriptManager.App.exe.old")));
        Assert.False(File.Exists(Path.Combine(_app, "Old.dll.old")));
        Assert.False(File.Exists(Path.Combine(_app, AppUpdateService.CleanupListName)));
    }

    private static string Sha256(string text)
        => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    private static void WriteHashedManifest(string dir, params (string Path, string Content)[] files)
    {
        var manifest = new AppFileManifest
        {
            Version = "1.1.0",
            Files = files.Select(f => new AppFileEntry { Path = f.Path, Sha256 = Sha256(f.Content) }).ToList()
        };
        File.WriteAllText(Path.Combine(dir, AppUpdateService.FileManifestName), JsonSerializer.Serialize(manifest));
    }

    [Fact]
    public void UpdatePackage_WithOnlyChangedFiles_KeepsUnchangedAndRemovesDropped()
    {
        // Installed 1.0.0: runtime (unchanged in 1.1.0), app exe (changed), Dropped.dll (gone in 1.1.0).
        Write(_app, "coreclr.dll", "runtime");
        Write(_app, "ScriptManager.App.exe", "exe 1.0");
        Write(_app, "Dropped.dll", "old");
        WriteManifest(_app, "coreclr.dll", "ScriptManager.App.exe", "Dropped.dll");

        // Update package for 1.1.0: only the changed exe and the full file list.
        Write(_payload, "ScriptManager.App.exe", "exe 1.1");
        WriteHashedManifest(_payload, ("coreclr.dll", "runtime"), ("ScriptManager.App.exe", "exe 1.1"));

        Assert.Empty(AppUpdateService.FindMissingFiles(_payload, _app));
        AppUpdateService.ApplyUpdate(_payload, _app);

        Assert.Equal("runtime", File.ReadAllText(Path.Combine(_app, "coreclr.dll")));
        Assert.Equal("exe 1.1", File.ReadAllText(Path.Combine(_app, "ScriptManager.App.exe")));
        Assert.False(File.Exists(Path.Combine(_app, "Dropped.dll")));
    }

    [Fact]
    public void FindMissingFiles_ReportsFilesTheInstalledCopyLacksOrHasInAnotherVersion()
    {
        // The user skipped a release that upgraded Avalonia: the update package does not carry it.
        Write(_app, "Avalonia.Base.dll", "avalonia 11");
        Write(_app, "ScriptManager.App.exe", "exe 1.0");
        Write(_payload, "ScriptManager.App.exe", "exe 1.2");
        WriteHashedManifest(_payload,
            ("Avalonia.Base.dll", "avalonia 12"),
            ("NewLib.dll", "new"),
            ("ScriptManager.App.exe", "exe 1.2"));

        var missing = AppUpdateService.FindMissingFiles(_payload, _app);

        Assert.Equal(new[] { "Avalonia.Base.dll", "NewLib.dll" }, missing.OrderBy(m => m));
    }

    [Fact]
    public void FindMissingFiles_RejectsPayloadWithoutFileList()
    {
        Write(_payload, "ScriptManager.App.exe", "exe");
        Assert.Equal(new[] { AppUpdateService.FileManifestName }, AppUpdateService.FindMissingFiles(_payload, _app));
    }

    [Fact]
    public void ApplyUpdate_RollsBackEverything_WhenAFileCannotBeReplaced()
    {
        Write(_app, "A.dll", "old a");
        Write(_app, "B.dll", "old b");
        Write(_payload, "A.dll", "new a");
        Write(_payload, "B.dll", "new b");
        Write(_payload, "C.dll", "new c");

        // Opened without delete sharing: it cannot be renamed, so the update must fail.
        var locked = new[] { "A.dll", "B.dll" }
            .Select(n => Path.Combine(_app, n))
            .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
            .Last();
        using (new FileStream(locked, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.ThrowsAny<IOException>(() => AppUpdateService.ApplyUpdate(_payload, _app));
        }

        Assert.Equal("old a", File.ReadAllText(Path.Combine(_app, "A.dll")));
        Assert.Equal("old b", File.ReadAllText(Path.Combine(_app, "B.dll")));
        Assert.False(File.Exists(Path.Combine(_app, "A.dll.old")));
        Assert.False(File.Exists(Path.Combine(_app, AppUpdateService.CleanupListName)));
    }

    [Fact]
    public void ExtractChangelogNotes_ReturnsSectionsNewerThanCurrent()
    {
        const string changelog = """
            # 更新日志

            说明文字

            ## v1.3.0 (2026-12-10)
            - 新功能 C

            ## v1.2.0 (2026-12-01)
            - 新功能 B

            ## v1.1.0 (2026-11-28)
            - 新功能 A
            """;

        var notes = AppUpdateService.ExtractChangelogNotes(changelog, "1.1.0", "1.3.0");

        Assert.Contains("## v1.3.0 (2026-12-10)", notes);
        Assert.Contains("新功能 C", notes);
        Assert.Contains("新功能 B", notes);
        Assert.DoesNotContain("新功能 A", notes);
        Assert.DoesNotContain("说明文字", notes);
        Assert.True(notes.IndexOf("新功能 C", StringComparison.Ordinal) < notes.IndexOf("新功能 B", StringComparison.Ordinal));
    }

    [Fact]
    public void ExtractReleaseBodyNotes_TakesChineseSection()
    {
        const string body = """
            ### 更新日志 (中文)

            - 修复 A

            ### Changelog (English)

            - Fixed A

            ### 下载 / Downloads
            """;

        Assert.Equal("- 修复 A", AppUpdateService.ExtractReleaseBodyNotes(body));
    }

    [Fact]
    public async Task CheckForUpdate_UsesMirrorChyanFirstWhenCdkIsSet()
    {
        Uri? mirrorRequest = null;
        var gitHubCalled = false;
        const string mirrorBody = """
            {"code":0,"msg":"success","data":{"version_name":"v0.1.6","version_number":3,
             "url":"https://mirrorchyan.com/api/resources/download/TOK","sha256":"ABCDEF",
             "channel":"stable","os":"windows","arch":"","filesize":558670,
             "release_note":"### 更新日志 (中文)\n\n- Mirror酱 更新\n\n### 下载 / Downloads"}}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(req =>
        {
            mirrorRequest = req.RequestUri;
            return JsonResponse(mirrorBody);
        }));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
        {
            gitHubCalled = true;
            throw new InvalidOperationException("GitHub should not be called when MirrorChyan succeeds.");
        }));

        using var mirror = new MirrorChyanService(() => "test-cdk", mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.CheckForUpdateAsync("0.1.4");

        Assert.NotNull(update);
        Assert.False(gitHubCalled);
        Assert.NotNull(mirrorRequest);
        Assert.Contains("/ok-manager/latest?", mirrorRequest!.AbsoluteUri);
        Assert.Contains("os=win", mirrorRequest.Query);
        Assert.DoesNotContain("arch=", mirrorRequest.Query);
        Assert.Contains("current_version=v0.1.4", mirrorRequest.Query);
        Assert.Equal("0.1.6", update!.Version);
        Assert.Equal("v0.1.6", update.TagName);
        Assert.Equal("Mirror酱", update.SourceLabel);
        Assert.Equal("- Mirror酱 更新", update.Notes);
        Assert.NotNull(update.UpdatePackage);
        Assert.Equal("https://mirrorchyan.com/api/resources/download/TOK", update.UpdatePackage!.Url);
        Assert.Equal("abcdef", update.UpdatePackage.Sha256);
        Assert.Equal(558670, update.UpdatePackage.Size);
    }

    [Fact]
    public async Task CheckForUpdate_ReturnsNullWhenMirrorChyanSaysAlreadyLatest()
    {
        var gitHubCalled = false;
        const string mirrorBody = """
            {"code":0,"msg":"current version is latest","data":{"version_name":"v0.1.5","version_number":2,
             "url":null,"sha256":null,"channel":"stable","os":"windows","arch":"","filesize":null}}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(_ => JsonResponse(mirrorBody)));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
        {
            gitHubCalled = true;
            throw new InvalidOperationException("GitHub should not be called when MirrorChyan reports latest.");
        }));

        using var mirror = new MirrorChyanService(() => "test-cdk", mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.CheckForUpdateAsync("0.1.5");

        Assert.Null(update);
        Assert.False(gitHubCalled);
    }

    [Fact]
    public async Task CheckForUpdate_FallsBackToGitHubWhenMirrorChyanFails()
    {
        const string gitHubBody = """
            {"tag_name":"v0.1.6","html_url":"https://github.com/ok-oldking/ok-manager/releases/tag/v0.1.6",
             "body":"### 更新日志 (中文)\n\n- GitHub 回退","prerelease":false,"draft":false,
             "assets":[{"name":"OK-Manager-v0.1.6-update.7z","browser_download_url":"https://github.com/dl/update.7z","size":12345}]}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(_ =>
            JsonResponse("""{"code":7001,"msg":"expired","data":null}""", HttpStatusCode.Forbidden)));
        using var gitHubHttp = new HttpClient(new FuncHandler(req =>
            req.RequestUri!.Host == "raw.githubusercontent.com"
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : JsonResponse(gitHubBody)));

        using var mirror = new MirrorChyanService(() => "expired-cdk", mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.CheckForUpdateAsync("0.1.5");

        Assert.NotNull(update);
        Assert.Equal("GitHub", update!.SourceLabel);
        Assert.Equal("0.1.6", update.Version);
        Assert.Equal("https://github.com/dl/update.7z", update.UpdatePackage!.Url);
    }

    [Fact]
    public async Task CheckForUpdate_SkipsMirrorChyanWhenNoCdkSet()
    {
        var mirrorCalled = false;
        const string gitHubBody = """
            {"tag_name":"v0.1.6","html_url":"https://github.com/ok-oldking/ok-manager/releases/tag/v0.1.6",
             "body":"### 更新日志 (中文)\n\n- GitHub 直连","prerelease":false,"draft":false,
             "assets":[{"name":"OK-Manager-v0.1.6-update.7z","browser_download_url":"https://github.com/dl/update.7z","size":12345}]}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(_ =>
        {
            mirrorCalled = true;
            throw new InvalidOperationException("MirrorChyan should not be called without CDK.");
        }));
        using var gitHubHttp = new HttpClient(new FuncHandler(req =>
            req.RequestUri!.Host == "raw.githubusercontent.com"
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : JsonResponse(gitHubBody)));

        using var mirror = new MirrorChyanService(() => null, mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.CheckForUpdateAsync("0.1.5");

        Assert.NotNull(update);
        Assert.False(mirrorCalled);
        Assert.Equal("GitHub", update!.SourceLabel);
    }

    [Fact]
    public async Task ValidateMirrorChyanCdk_UsesCandidateCdkAndReturnsUpdate()
    {
        Uri? capturedUri = null;
        const string mirrorBody = """
            {"code":0,"msg":"success","data":{"version_name":"v0.2.0","version_number":20,
             "url":"https://mirrorchyan.com/api/resources/download/TOKEN","sha256":"ABCDEF",
             "channel":"stable","filesize":54321,"release_note":"- MirrorChyan update"}}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(req =>
        {
            capturedUri = req.RequestUri;
            return JsonResponse(mirrorBody);
        }));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called during CDK validation.")));

        using var mirror = new MirrorChyanService(() => "old-stored-cdk", mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.ValidateMirrorChyanCdkAsync("  candidate-cdk  ", "0.1.5");

        Assert.NotNull(capturedUri);
        Assert.Contains("/api/resources/ok-manager/latest?", capturedUri!.AbsoluteUri);
        Assert.Contains("cdk=candidate-cdk", capturedUri.Query);
        Assert.NotNull(update);
        Assert.Equal("Mirror酱", update!.SourceLabel);
        Assert.Equal("0.2.0", update.Version);
    }

    [Fact]
    public async Task ValidateMirrorChyanCdk_ReturnsNullWhenUpToDate()
    {
        const string mirrorBody = """
            {"code":0,"msg":"success","data":{"version_name":"v0.2.0","version_number":20,
             "url":"","channel":"stable"}}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(_ => JsonResponse(mirrorBody)));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called during CDK validation.")));

        using var mirror = new MirrorChyanService(() => null, mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var update = await updater.ValidateMirrorChyanCdkAsync("valid-cdk", "0.2.0");

        Assert.Null(update);
    }

    [Fact]
    public async Task ValidateMirrorChyanCdk_ThrowsOnInvalidCdkWithoutGitHubFallback()
    {
        using var mirrorHttp = new HttpClient(new FuncHandler(_ =>
            JsonResponse("""{"code":7002,"msg":"invalid cdk","data":null}""", HttpStatusCode.Forbidden)));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called during CDK validation.")));

        using var mirror = new MirrorChyanService(() => null, mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => updater.ValidateMirrorChyanCdkAsync("bad-cdk", "0.1.5"));

        Assert.Contains("无效", ex.Message);
    }

    [Fact]
    public async Task ValidateMirrorChyanCdk_ThrowsWhenNewerVersionHasNoDownloadUrl()
    {
        const string mirrorBody = """
            {"code":0,"msg":"success","data":{"version_name":"v0.2.0","version_number":20,
             "url":"","channel":"stable"}}
            """;
        using var mirrorHttp = new HttpClient(new FuncHandler(_ => JsonResponse(mirrorBody)));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called during CDK validation.")));

        using var mirror = new MirrorChyanService(() => null, mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => updater.ValidateMirrorChyanCdkAsync("bad-cdk", "0.1.5"));

        Assert.Contains("CDK", ex.Message);
    }

    [Fact]
    public async Task ValidateMirrorChyanCdk_RejectsEmptyCdk()
    {
        using var mirrorHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("HTTP should not be called for empty CDK.")));
        using var gitHubHttp = new HttpClient(new FuncHandler(_ =>
            throw new InvalidOperationException("GitHub should not be called.")));

        using var mirror = new MirrorChyanService(() => null, mirrorHttp);
        using var gitHub = new GitHubReleaseService(gitHubHttp);
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror, gitHubHttp);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(
            () => updater.ValidateMirrorChyanCdkAsync("   ", "0.1.5"));

        Assert.Contains("CDK", ex.Message);
    }

    /// <summary>
    /// Live check against MirrorChyan for OK-Manager itself using mirrorchyan.local.json at the repo root.
    /// Does nothing when that file is absent.
    /// </summary>
    [Fact]
    public async Task Live_AppUpdate_ResolvesFromMirrorChyan()
    {
        var repoRoot = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
        var cdkFile = Path.Combine(repoRoot, "mirrorchyan.local.json");
        if (!File.Exists(cdkFile))
            return;

        using var doc = JsonDocument.Parse(File.ReadAllText(cdkFile));
        var cdk = doc.RootElement.GetProperty("cdk").GetString();

        using var mirror = new MirrorChyanService(() => cdk);
        using var gitHub = new GitHubReleaseService();
        using var updater = new AppUpdateService(new AppPaths(_root), gitHub, mirror);

        var update = await updater.CheckForUpdateAsync("0.1.0");

        Assert.NotNull(update);
        Assert.Equal("Mirror酱", update!.SourceLabel);
        Assert.StartsWith("v", update.TagName);
        Assert.NotNull(update.UpdatePackage);
        Assert.StartsWith("https://", update.UpdatePackage!.Url);
        Assert.False(string.IsNullOrWhiteSpace(update.UpdatePackage.Sha256));
        Assert.True(update.UpdatePackage.Size > 0);
        Assert.False(string.IsNullOrWhiteSpace(update.Notes));

        // Passing the latest version back should report already up to date (null).
        var upToDate = await updater.CheckForUpdateAsync(update.Version);
        Assert.Null(upToDate);
    }

    private static HttpResponseMessage JsonResponse(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private sealed class FuncHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(handler(request));
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { /* best effort */ }
    }
}
