using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;

namespace ScriptManager.Agent;

/// <summary>
/// Lightweight runner agent executed inside the Windows Child Session.
/// Connects back to the main OK-Manager app via a local Named Pipe, launches scripts
/// attached to Windows Job Objects (JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE), streams live
/// stdout/stderr logs, and cleanly terminates process trees on stop or disconnect.
/// </summary>
internal static class Program
{
    private static readonly ConcurrentDictionary<string, ManagedScriptProcess> ActiveScripts = new(StringComparer.OrdinalIgnoreCase);
    private static readonly SemaphoreSlim WriteLock = new(1, 1);
    private static StreamWriter? _writer;

    public static async Task<int> Main(string[] args)
    {
        var pipeName = ParsePipeName(args);
        if (string.IsNullOrWhiteSpace(pipeName))
        {
            return 2;
        }

        using var cts = new CancellationTokenSource();
        using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);

        try
        {
            await client.ConnectAsync(15_000, cts.Token).ConfigureAwait(false);
        }
        catch
        {
            return 3;
        }

        using var reader = new StreamReader(client, new UTF8Encoding(false), leaveOpen: true);
        _writer = new StreamWriter(client, new UTF8Encoding(false)) { AutoFlush = false };
        var receivedShutdown = false;

        try
        {
            await SendPongAsync(cts.Token).ConfigureAwait(false);

            while (!cts.IsCancellationRequested && client.IsConnected)
            {
                var line = await reader.ReadLineAsync(cts.Token).ConfigureAwait(false);
                if (line is null)
                    break;

                var msg = AgentMessage.DeserializeLine(line);
                if (msg is null)
                    continue;

                switch (msg.Type)
                {
                    case AgentMessageType.Ping:
                        await SendPongAsync(cts.Token).ConfigureAwait(false);
                        break;

                    case AgentMessageType.StartScript:
                        _ = Task.Run(() => StartScriptAsync(msg, cts.Token), cts.Token);
                        break;

                    case AgentMessageType.StopScript:
                        if (!string.IsNullOrWhiteSpace(msg.ScriptId))
                        {
                            StopScript(msg.ScriptId);
                        }
                        break;

                    case AgentMessageType.StopAll:
                        StopAllScripts();
                        break;

                    case AgentMessageType.CaptureNow:
                        if (!string.IsNullOrWhiteSpace(msg.ScriptId) &&
                            ActiveScripts.TryGetValue(msg.ScriptId, out var capturing))
                        {
                            capturing.Capture?.CaptureNow?.Invoke();
                        }
                        break;

                    case AgentMessageType.Shutdown:
                        receivedShutdown = true;
                        StopAllScripts();
                        cts.Cancel();
                        break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Clean exit.
        }
        finally
        {
            StopAllScripts();
            _writer?.Dispose();
            _writer = null;

            // If the host crashed or was terminated without sending Shutdown, log off this
            // Child Session ourselves so it does not linger as an orphaned Disconnected session.
            if (!receivedShutdown && ChildSessionEnvironmentService.IsCurrentProcessInChildSession())
            {
                ChildSessionEnvironmentService.TryLogoffCurrentSession(wait: false);
            }
        }

        return 0;
    }

    private static async Task StartScriptAsync(AgentMessage request, CancellationToken agentToken)
    {
        var scriptId = request.ScriptId ?? "unknown";
        var executable = request.Executable ?? string.Empty;
        var arguments = request.Arguments ?? string.Empty;
        var workingDir = string.IsNullOrWhiteSpace(request.WorkingDirectory)
            ? Path.GetDirectoryName(executable) ?? Environment.CurrentDirectory
            : request.WorkingDirectory;

        if (!File.Exists(executable))
        {
            await SendAsync(new AgentMessage
            {
                Type = AgentMessageType.ScriptExited,
                ScriptId = scriptId,
                ExitCode = -1,
                Message = $"Executable not found: '{executable}'."
            }).ConfigureAwait(false);
            return;
        }

        var managed = new ManagedScriptProcess(CancellationTokenSource.CreateLinkedTokenSource(agentToken));
        if (!ActiveScripts.TryAdd(scriptId, managed))
        {
            managed.Dispose();
            await SendAsync(new AgentMessage
            {
                Type = AgentMessageType.Error,
                ScriptId = scriptId,
                Message = $"Script '{scriptId}' is already running in Child Session."
            }).ConfigureAwait(false);
            return;
        }

        try
        {
            // Keep the Child Session desktop awake while a script is running so idle display/screensaver
            // lock does not switch away from the interactive desktop and cause Access Denied (5) on
            // SetForegroundWindow, GetCursorPos, or SendInput.
            using var keepAwake = new KeepAwakeHold($"child:{scriptId}", keepDisplayOn: true);

            var psi = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (ProcessOutputEncoding.Resolve(request.OutputEncoding, out _) is { } encoding)
            {
                psi.StandardOutputEncoding = encoding;
                psi.StandardErrorEncoding = encoding;
            }

            if (request.EnvironmentVariables is not null)
            {
                foreach (var (key, value) in request.EnvironmentVariables)
                    psi.Environment[key] = value;
            }

            var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
            managed.Process = process;

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    _ = SendAsync(new AgentMessage
                    {
                        Type = AgentMessageType.Log,
                        ScriptId = scriptId,
                        LogLevel = LogLevelKind.StdOut,
                        LogSource = "child:stdout",
                        Message = e.Data
                    });
                }
            };

            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    _ = SendAsync(new AgentMessage
                    {
                        Type = AgentMessageType.Log,
                        ScriptId = scriptId,
                        LogLevel = LogLevelKind.StdErr,
                        LogSource = "child:stderr",
                        Message = e.Data
                    });
                }
            };

            try
            {
                if (!process.Start())
                {
                    await SendAsync(new AgentMessage
                    {
                        Type = AgentMessageType.ScriptExited,
                        ScriptId = scriptId,
                        ExitCode = -1,
                        Message = "Process.Start returned false in Child Session."
                    }).ConfigureAwait(false);
                    return;
                }
            }
            catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 740)
            {
                // ERROR_ELEVATION_REQUIRED: the script's exe manifest requires Administrator but this
                // agent was started with an unelevated token.
                await SendAsync(new AgentMessage
                {
                    Type = AgentMessageType.ScriptExited,
                    ScriptId = scriptId,
                    ExitCode = -1,
                    Message = $"「{executable}」需要管理员权限运行，但子会话代理未以管理员身份启动。" +
                              "请在项目卡中改用主桌面模式运行，或重试连接子会话以让代理以管理员身份进入。"
                }).ConfigureAwait(false);
                return;
            }

            try
            {
                var job = new JobObject();
                job.AssignProcess(process);
                managed.Job = job;
            }
            catch (Exception ex)
            {
                await SendAsync(new AgentMessage
                {
                    Type = AgentMessageType.Log,
                    ScriptId = scriptId,
                    LogLevel = LogLevelKind.Warning,
                    LogSource = "ChildAgent",
                    Message = $"JobObject warning: {ex.Message}"
                }).ConfigureAwait(false);
            }

            try { process.StandardInput.Close(); } catch { }
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            if (!string.IsNullOrWhiteSpace(request.CaptureDirectory))
            {
                StartCapture(request, managed, process.Id);
            }

            await SendAsync(new AgentMessage
            {
                Type = AgentMessageType.ScriptStarted,
                ScriptId = scriptId,
                Message = $"Started PID {process.Id} in Child Session #{Process.GetCurrentProcess().SessionId}."
            }).ConfigureAwait(false);

            using var reg = managed.Cts.Token.Register(() => managed.TerminateTree());

            // Watch the run from the start: a script may close the game before it exits and leave
            // the game's launcher open, which is then only known as the game from earlier snapshots.
            var gameTracker = new GameProcessTracker(request.GameProcess, request.WorkingDirectory);
            using var watchCts = CancellationTokenSource.CreateLinkedTokenSource(managed.Cts.Token);
            if (managed.Job is { } watchedJob)
                _ = gameTracker.Watch(watchedJob, watchCts.Token);

            try
            {
                await process.WaitForExitAsync(managed.Cts.Token).ConfigureAwait(false);

                if (managed.Job is { ActiveProcessCount: > 0 } job)
                {
                    var leftRunning = await job.WaitForScriptProcessesExitAsync(
                        gameTracker,
                        waiting => _ = SendAsync(new AgentMessage
                        {
                            Type = AgentMessageType.Log,
                            ScriptId = scriptId,
                            LogLevel = LogLevelKind.Info,
                            LogSource = "ChildAgent",
                            Message = $"仍在等待脚本进程退出：{ProcessJobExtensions.DescribeProcesses(waiting)}"
                        }),
                        managed.Cts.Token).ConfigureAwait(false);
                    if (leftRunning.Count > 0)
                        job.KeepProcessesOnClose(); // the script left the game or a background service (adb) running
                }
            }
            catch (OperationCanceledException)
            {
                managed.TerminateTree();
                try { await process.WaitForExitAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); } catch { }
                await SendAsync(new AgentMessage
                {
                    Type = AgentMessageType.ScriptExited,
                    ScriptId = scriptId,
                    ExitCode = -1,
                    WasCancelled = true,
                    Message = "Terminated in Child Session."
                }).ConfigureAwait(false);
                return;
            }
            finally
            {
                watchCts.Cancel();
            }

            await SendAsync(new AgentMessage
            {
                Type = AgentMessageType.ScriptExited,
                ScriptId = scriptId,
                ExitCode = process.ExitCode,
                WasCancelled = false
            }).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            await SendAsync(new AgentMessage
            {
                Type = AgentMessageType.ScriptExited,
                ScriptId = scriptId,
                ExitCode = -1,
                Message = ex.Message
            }).ConfigureAwait(false);
        }
        finally
        {
            if (managed.Recorder is not null)
            {
                await managed.Recorder.DisposeAsync().ConfigureAwait(false);
            }
            ActiveScripts.TryRemove(scriptId, out _);
            managed.Dispose();
        }
    }

    /// <summary>Screenshots the script's window and the game window in this session for the host's run report.</summary>
    private static void StartCapture(AgentMessage request, ManagedScriptProcess managed, int rootProcessId)
    {
        var scriptId = request.ScriptId ?? "unknown";
        var game = new GameWindowSpec { Process = request.GameProcess, Title = request.GameTitle };
        var capture = new RunCapture
        {
            FramesDirectory = request.CaptureDirectory!,
            Interval = TimeSpan.FromMilliseconds(Math.Max(2000, request.CaptureIntervalMs)),
            GameWindow = game.IsEmpty ? null : game,
            OnFrame = frame => _ = SendAsync(new AgentMessage
            {
                Type = AgentMessageType.Frame,
                ScriptId = scriptId,
                FrameSequence = frame.Sequence,
                FrameTime = frame.Time,
                FrameKind = frame.Kind,
                FrameFile = frame.FileName,
                FrameWidth = frame.Width,
                FrameHeight = frame.Height,
                FrameChange = frame.Change,
                FrameTitle = frame.WindowTitle
            })
        };

        managed.Capture = capture;
        managed.Recorder = new RunFrameRecorder(
            new WindowCapturer(),
            capture,
            () => managed.Job is { } job ? job.GetProcessIds() : new[] { rootProcessId },
            warning => _ = SendAsync(new AgentMessage
            {
                Type = AgentMessageType.Log,
                ScriptId = scriptId,
                LogLevel = LogLevelKind.Warning,
                LogSource = RunMonitor.LogSource,
                Message = warning
            }));
        managed.Recorder.Start();
    }

    private static void StopScript(string scriptId)
    {
        if (ActiveScripts.TryGetValue(scriptId, out var managed))
        {
            managed.Cts.Cancel();
            managed.TerminateTree();
        }
    }

    private static void StopAllScripts()
    {
        foreach (var kv in ActiveScripts)
        {
            kv.Value.Cts.Cancel();
            kv.Value.TerminateTree();
        }
    }

    private static Task SendPongAsync(CancellationToken ct)
    {
        using var current = Process.GetCurrentProcess();
        using var identity = WindowsIdentity.GetCurrent();
        return SendAsync(new AgentMessage
        {
            Type = AgentMessageType.Pong,
            AgentPid = current.Id,
            SessionId = (uint)current.SessionId,
            IsElevated = ChildSessionEnvironmentService.IsAdministrator(),
            AccountName = identity.Name,
            IsServiceAccount = !ChildSessionProcessLauncher.IsUserAccountSid(identity.User)
        }, ct);
    }

    private static async Task SendAsync(AgentMessage message, CancellationToken ct = default)
    {
        await WriteLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_writer is null) return;
            await _writer.WriteLineAsync(message.SerializeLine().AsMemory(), ct).ConfigureAwait(false);
            await _writer.FlushAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            // Pipe may already be closed.
        }
        finally
        {
            WriteLock.Release();
        }
    }

    private static string? ParsePipeName(string[] args)
    {
        for (var i = 0; i < args.Length - 1; i++)
        {
            if (string.Equals(args[i], "--pipe", StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }

    private sealed class ManagedScriptProcess : IDisposable
    {
        public CancellationTokenSource Cts { get; }
        public Process? Process { get; set; }
        public JobObject? Job { get; set; }
        public RunCapture? Capture { get; set; }
        public RunFrameRecorder? Recorder { get; set; }

        public ManagedScriptProcess(CancellationTokenSource cts)
        {
            Cts = cts;
        }

        public void TerminateTree()
        {
            try
            {
                if (Job is not null)
                {
                    Job.Terminate(1);
                    Job.Dispose();
                    Job = null;
                }
                else if (Process is { HasExited: false })
                {
                    Process.Kill(entireProcessTree: true);
                }
            }
            catch
            {
                // Best effort cleanup.
            }
        }

        public void Dispose()
        {
            Job?.Dispose();
            Process?.Dispose();
            Cts.Dispose();
        }
    }
}
