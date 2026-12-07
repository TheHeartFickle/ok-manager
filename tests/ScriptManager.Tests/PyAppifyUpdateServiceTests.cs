using ScriptManager.Core.Models;
using ScriptManager.Core.Services;

namespace ScriptManager.Tests;

public sealed class PyAppifyUpdateServiceTests : IDisposable
{
    private readonly string _tempRoot;

    public PyAppifyUpdateServiceTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "PyAppifyTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    [Fact]
    public async Task UpdateAsync_replaces_stale_repo_directory_without_HEAD()
    {
        var (service, app, manifest, logs) = await CreateFixtureAsync();
        using var _ = logs;

        // Simulate a leftover empty/incomplete repo directory without HEAD.
        Directory.CreateDirectory(app.RepoDir);
        File.WriteAllText(Path.Combine(app.RepoDir, "leftover.txt"), "stale");

        await service.UpdateAsync(manifest, app, "v1.0.1", progress: null, CancellationToken.None);

        Assert.True(File.Exists(Path.Combine(app.RepoDir, "HEAD")));
        Assert.False(File.Exists(Path.Combine(app.RepoDir, "leftover.txt")));
        Assert.Equal("v2", File.ReadAllText(Path.Combine(app.WorkingDir, "app.txt")).Trim());
        Assert.Equal("v1.0.1", PyAppifyUpdateService.ReadAppJson(app).CurrentVersion);
    }

    [Fact]
    public async Task UpdateAsync_replaces_stray_file_at_repo_path()
    {
        var (service, app, manifest, logs) = await CreateFixtureAsync();
        using var _ = logs;

        File.WriteAllText(app.RepoDir, "not a directory");

        await service.UpdateAsync(manifest, app, "v1.0.1", progress: null, CancellationToken.None);

        Assert.True(Directory.Exists(app.RepoDir));
        Assert.True(File.Exists(Path.Combine(app.RepoDir, "HEAD")));
        Assert.Equal("v2", File.ReadAllText(Path.Combine(app.WorkingDir, "app.txt")).Trim());
    }

    private async Task<(PyAppifyUpdateService Service, PyAppifyApp App, ScriptManifest Manifest, LogHubService Logs)> CreateFixtureAsync()
    {
        var originDir = Path.Combine(_tempRoot, "origin");
        Directory.CreateDirectory(originDir);

        await GitCli.CheckedAsync(originDir, new[] { "init", "--quiet" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "config", "user.email", "test@example.com" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "config", "user.name", "Test" }, CancellationToken.None);

        File.WriteAllText(Path.Combine(originDir, "app.txt"), "v1\n");
        await GitCli.CheckedAsync(originDir, new[] { "add", "app.txt" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "commit", "--quiet", "-m", "v1" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "tag", "v1.0.0" }, CancellationToken.None);

        File.WriteAllText(Path.Combine(originDir, "app.txt"), "v2\n");
        await GitCli.CheckedAsync(originDir, new[] { "add", "app.txt" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "commit", "--quiet", "-m", "v2" }, CancellationToken.None);
        await GitCli.CheckedAsync(originDir, new[] { "tag", "v1.0.1" }, CancellationToken.None);

        var installRoot = Path.Combine(_tempRoot, "install");
        var appDir = Path.Combine(installRoot, "data", "apps", "demo");
        var workingDir = Path.Combine(appDir, "working");
        Directory.CreateDirectory(workingDir);
        File.WriteAllText(Path.Combine(workingDir, "app.txt"), "v1\n");

        var gitUrl = new Uri(originDir).AbsoluteUri;
        File.WriteAllText(Path.Combine(appDir, "app.json"), $$"""
        {
          "current_version": "v1.0.0",
          "current_profile": "China",
          "profiles": [
            {
              "name": "China",
              "git_url": "{{gitUrl}}",
              "requirements": "",
              "pip_args": ""
            }
          ]
        }
        """);

        var logs = new LogHubService(new AppPaths(Path.Combine(_tempRoot, "logs")));
        var app = PyAppifyUpdateService.FindApp(installRoot)!;
        var manifest = new ScriptManifest { Id = "demo", Name = "Demo" };
        return (new PyAppifyUpdateService(logs), app, manifest, logs);
    }

    public void Dispose()
    {
        try { UninstallService.DeleteDirectoryAsync(_tempRoot, CancellationToken.None).GetAwaiter().GetResult(); } catch { }
    }
}
