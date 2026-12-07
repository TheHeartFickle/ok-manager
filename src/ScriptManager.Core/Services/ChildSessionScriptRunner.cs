using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

public interface IChildSessionController
{
    ChildSessionConnectionState ConnectionState { get; }
    bool IsAgentConnected { get; }
    Task EnsureConnectedWithAgentAsync(CancellationToken cancellationToken = default);
    Task DisconnectAsync();
}

/// <summary>
/// Executes scripts inside the active Windows Child Session via the Named Pipe runner agent.
/// </summary>
public sealed class ChildSessionScriptRunner : IScriptSessionRunner
{
    private readonly AppPaths _paths;
    private readonly LogHubService _logs;
    private readonly ChildSessionPipeHost _pipeHost;
    private readonly IChildSessionController _controller;

    public ExecutionSessionMode SessionMode => ExecutionSessionMode.ChildSession;

    public ChildSessionScriptRunner(
        AppPaths paths,
        LogHubService logs,
        ChildSessionPipeHost pipeHost,
        IChildSessionController controller)
    {
        _paths = paths;
        _logs = logs;
        _pipeHost = pipeHost;
        _controller = controller;
    }

    public bool IsRunning(string scriptId) => _pipeHost.IsScriptRunning(scriptId);

    public async Task<ScriptRunResult> RunAsync(
        ScriptManifest manifest,
        string? argumentsOverride = null,
        CancellationToken cancellationToken = default,
        RunCapture? capture = null)
    {
        var launch = _paths.ResolveLaunch(manifest, argumentsOverride);
        var exePath = launch.ExecutablePath;
        if (launch.Error is { } launchError)
        {
            _logs.LogError(manifest.Id, launchError, "子会话运行器");
            return new ScriptRunResult(manifest.Id, -1, false, launchError);
        }

        if (!File.Exists(exePath))
        {
            var err = $"未找到可执行文件: {exePath}，请先安装脚本。";
            _logs.LogError(manifest.Id, err, "子会话运行器");
            return new ScriptRunResult(manifest.Id, -1, false, err);
        }

        if (!_controller.IsAgentConnected)
        {
            _logs.LogInfo(manifest.Id, "子会话代理尚未连接，正在连接子会话...", "子会话运行器");
            try
            {
                await _controller.EnsureConnectedWithAgentAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex)
            {
                _logs.LogWarning(manifest.Id, $"连接子会话已取消: {ex.Message}", "子会话运行器");
                return new ScriptRunResult(manifest.Id, -1, WasCancelled: true, ErrorMessage: ex.Message);
            }
            catch (Exception ex)
            {
                _logs.LogError(manifest.Id, $"连接子会话失败: {ex.Message}", "子会话运行器");
                return new ScriptRunResult(manifest.Id, -1, false, ex.Message);
            }
        }

        var workingDir = launch.WorkingDirectory;
        var args = launch.Arguments;
        _logs.LogInfo(manifest.Id, $"已派发至子会话代理执行: \"{exePath}\" {args}", "子会话运行器");

        return await _pipeHost.RunScriptAsync(manifest, exePath, args, workingDir, cancellationToken, capture, launch.EnvironmentVariables)
            .ConfigureAwait(false);
    }

    public Task StopAsync(string scriptId, CancellationToken cancellationToken = default)
        => _pipeHost.StopScriptAsync(scriptId, cancellationToken);

    public Task StopAllAsync(CancellationToken cancellationToken = default)
        => _pipeHost.StopAllScriptsAsync(cancellationToken);
}
