using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace ScriptManager.Win32;

/// <summary>
/// Launches the lightweight ScriptManager.Agent inside an existing Windows Child Session
/// without installing a permanent Windows Service by duplicating the primary token of an
/// interactive process already running inside that child session (e.g. explorer.exe / sihost.exe).
/// </summary>
public static class ChildSessionProcessLauncher
{
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
    private const uint TOKEN_ASSIGN_PRIMARY = 0x0001;
    private const uint TOKEN_DUPLICATE = 0x0002;
    private const uint TOKEN_QUERY = 0x0008;
    private const uint TOKEN_ADJUST_PRIVILEGES = 0x0020;
    private const uint SE_PRIVILEGE_ENABLED = 0x00000002;
    private const uint MAXIMUM_ALLOWED = 0x02000000;
    private const int SecurityImpersonation = 2;
    private const int TokenPrimary = 1;
    private const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
    private const uint CREATE_NO_WINDOW = 0x08000000;
    private const uint LOGON_WITH_PROFILE = 0x00000001;
    private const int TokenElevationType = 18;
    private const int TokenLinkedToken = 19;
    private const int TokenElevationTypeLimited = 3;

    public sealed record SessionLaunchResult(bool Success, int Pid, string Message, bool Elevated)
    {
        public static SessionLaunchResult Fail(string message) => new(false, 0, message, Elevated: false);
    }

    /// <summary>
    /// A direct launch that succeeded with an unelevated token must not satisfy callers that need an
    /// elevated agent (scripts whose exe manifests require Administrator would fail with error 740).
    /// Returns true only when the direct launch is good enough and the SYSTEM task/service fallbacks
    /// can be skipped.
    /// </summary>
    public static bool ShouldKeepDirectLaunch(bool directSuccess, bool directElevated, bool callerIsAdministrator)
        => directSuccess && (directElevated || !callerIsAdministrator);

    public static SessionLaunchResult LaunchInSession(
        uint targetSessionId,
        string executablePath,
        string arguments,
        string? workingDirectory = null,
        bool allowUnelevatedFallback = true)
    {
        if (!File.Exists(executablePath))
            return SessionLaunchResult.Fail($"未找到代理可执行文件: {executablePath}");

        TryEnablePrivilege("SeDebugPrivilege");
        TryEnablePrivilege("SeAssignPrimaryTokenPrivilege");
        TryEnablePrivilege("SeIncreaseQuotaPrivilege");
        TryEnablePrivilege("SeTcbPrivilege");

        var commandLine = $"\"{executablePath}\" {arguments}".Trim();
        var workDir = workingDirectory ?? Path.GetDirectoryName(executablePath) ?? Environment.CurrentDirectory;

        // When running as SYSTEM (via one-shot Task Scheduler helper), WTSQueryUserToken is the
        // official API to get the target session's user token directly.
        if (WTSQueryUserToken(targetSessionId, out var wtsToken) && wtsToken != IntPtr.Zero)
        {
            try
            {
                var wtsResult = LaunchFromToken(wtsToken, targetSessionId, commandLine, workDir, allowUnelevatedFallback);
                if (wtsResult.Success)
                    return wtsResult;
            }
            finally
            {
                CloseHandle(wtsToken);
            }
        }

        var anchorPids = FindInteractiveProcessesInSession(targetSessionId);
        if (anchorPids.Count == 0)
            return SessionLaunchResult.Fail($"在子会话 #{targetSessionId} 中尚未找到交互式桌面进程（explorer.exe/sihost.exe）。");

        string lastError = "未尝试启动。";
        foreach (var anchorPid in anchorPids)
        {
            var attempt = LaunchFromAnchorPid(anchorPid, targetSessionId, commandLine, workDir, allowUnelevatedFallback);
            if (attempt.Success)
                return attempt;
            lastError = attempt.Message;
        }

        return SessionLaunchResult.Fail(lastError);
    }

    private static SessionLaunchResult LaunchFromAnchorPid(
        int anchorPid,
        uint targetSessionId,
        string commandLine,
        string workDir,
        bool allowUnelevatedFallback)
    {
        IntPtr hProcess = IntPtr.Zero;
        IntPtr hToken = IntPtr.Zero;

        try
        {
            hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)anchorPid);
            if (hProcess == IntPtr.Zero)
                return SessionLaunchResult.Fail($"OpenProcess(PID {anchorPid}) failed: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");

            if (!OpenProcessToken(hProcess, TOKEN_DUPLICATE | TOKEN_QUERY, out hToken))
                return SessionLaunchResult.Fail($"OpenProcessToken(PID {anchorPid}) failed: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");

            return LaunchFromToken(hToken, targetSessionId, commandLine, workDir, allowUnelevatedFallback);
        }
        finally
        {
            if (hToken != IntPtr.Zero) CloseHandle(hToken);
            if (hProcess != IntPtr.Zero) CloseHandle(hProcess);
        }
    }

    private static SessionLaunchResult LaunchFromToken(
        IntPtr hToken,
        uint targetSessionId,
        string commandLine,
        string workDir,
        bool allowUnelevatedFallback)
    {
        IntPtr hLinkedToken = IntPtr.Zero;
        IntPtr hPrimaryToken = IntPtr.Zero;

        // Early in logon, processes such as taskhostw.exe can still belong to SYSTEM. Never reuse such a
        // token: scripts would run with the wrong profile, registry hive and credentials.
        var account = GetTokenUserSid(hToken);
        if (!IsUserAccountSid(account))
            return SessionLaunchResult.Fail($"子会话 #{targetSessionId} 的用户令牌尚未就绪（当前令牌账户: {account?.Value ?? "未知"}）。");

        string? elevatedFailure = null;
        try
        {
            // Anchor processes like explorer.exe (and WTSQueryUserToken) return a filtered (non-elevated)
            // UAC token. Prefer its linked elevated token so scripts requiring Admin (and games running elevated)
            // work inside the child session without UAC prompts or UIPI blocks.
            if (TryGetLinkedElevatedToken(hToken, out hLinkedToken))
            {
                var elevatedResult = TryLaunchWithToken(hLinkedToken, targetSessionId, commandLine, workDir, elevated: true);
                if (elevatedResult.Success)
                    return elevatedResult;
                elevatedFailure = elevatedResult.Message;
            }

            // When the caller can escalate via SYSTEM task/service, do not spawn a sacrificial
            // unelevated agent first: the pipe server only accepts a single connection, so a
            // short-lived unelevated agent connecting and being killed would break the pipe.
            if (!allowUnelevatedFallback)
            {
                return SessionLaunchResult.Fail(
                    elevatedFailure ?? $"未能直接以提权令牌在子会话 #{targetSessionId} 中启动代理。");
            }

            if (!DuplicateTokenEx(hToken, MAXIMUM_ALLOWED, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out hPrimaryToken))
                return SessionLaunchResult.Fail($"DuplicateTokenEx failed: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");

            var unelevated = TryLaunchWithToken(hPrimaryToken, targetSessionId, commandLine, workDir, elevated: false);
            // Surface why the elevated launch did not happen instead of silently hiding it behind the
            // filtered token: the caller decides whether to keep the unelevated agent or escalate.
            if (unelevated.Success && elevatedFailure is not null)
            {
                unelevated = unelevated with
                {
                    Message = $"代理已用非提权令牌启动；提权令牌启动此前失败：{elevatedFailure}"
                };
            }
            return unelevated;
        }
        finally
        {
            if (hPrimaryToken != IntPtr.Zero) CloseHandle(hPrimaryToken);
            if (hLinkedToken != IntPtr.Zero) CloseHandle(hLinkedToken);
        }
    }

    /// <summary>
    /// True for real user accounts (local/domain S-1-5-21-*, Entra ID S-1-12-1-*); false for SYSTEM,
    /// service accounts and the per-session window manager / font driver accounts.
    /// </summary>
    public static bool IsUserAccountSid(SecurityIdentifier? sid)
        => sid is not null &&
           (sid.Value.StartsWith("S-1-5-21-", StringComparison.Ordinal) ||
            sid.Value.StartsWith("S-1-12-1-", StringComparison.Ordinal));

    private static SecurityIdentifier? GetTokenUserSid(IntPtr hToken)
    {
        try
        {
            using var identity = new WindowsIdentity(hToken);
            return identity.User;
        }
        catch
        {
            return null;
        }
    }

    private static void TryEnablePrivilege(string privilegeName)
    {
        IntPtr hToken = IntPtr.Zero;
        try
        {
            if (!OpenProcessToken(GetCurrentProcess(), TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY, out hToken))
                return;
            if (!LookupPrivilegeValueW(null, privilegeName, out var luid))
                return;
            var tp = new TOKEN_PRIVILEGES
            {
                PrivilegeCount = 1,
                Luid = luid,
                Attributes = SE_PRIVILEGE_ENABLED
            };
            AdjustTokenPrivileges(hToken, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero);
        }
        catch
        {
            // Best effort.
        }
        finally
        {
            if (hToken != IntPtr.Zero) CloseHandle(hToken);
        }
    }

    private static bool TryGetLinkedElevatedToken(IntPtr hToken, out IntPtr hPrimaryElevatedToken)
    {
        hPrimaryElevatedToken = IntPtr.Zero;

        var elevationTypeBuf = Marshal.AllocHGlobal(sizeof(int));
        try
        {
            if (!GetTokenInformation(hToken, TokenElevationType, elevationTypeBuf, sizeof(int), out _))
                return false;

            var elevationType = Marshal.ReadInt32(elevationTypeBuf);
            if (elevationType != TokenElevationTypeLimited)
                return false;
        }
        finally
        {
            Marshal.FreeHGlobal(elevationTypeBuf);
        }

        var linkedSize = IntPtr.Size;
        var linkedBuf = Marshal.AllocHGlobal(linkedSize);
        IntPtr rawLinked = IntPtr.Zero;
        try
        {
            if (!GetTokenInformation(hToken, TokenLinkedToken, linkedBuf, (uint)linkedSize, out _))
                return false;

            rawLinked = Marshal.ReadIntPtr(linkedBuf);
            if (rawLinked == IntPtr.Zero)
                return false;

            if (DuplicateTokenEx(rawLinked, MAXIMUM_ALLOWED, IntPtr.Zero, SecurityImpersonation, TokenPrimary, out hPrimaryElevatedToken))
                return true;

            return false;
        }
        finally
        {
            if (rawLinked != IntPtr.Zero) CloseHandle(rawLinked);
            Marshal.FreeHGlobal(linkedBuf);
        }
    }

    private static SessionLaunchResult TryLaunchWithToken(
        IntPtr hPrimaryToken,
        uint targetSessionId,
        string commandLine,
        string workDir,
        bool elevated)
    {
        IntPtr envBlock = IntPtr.Zero;
        try
        {
            CreateEnvironmentBlock(out envBlock, hPrimaryToken, false);

            var si = new STARTUPINFO
            {
                cb = Marshal.SizeOf<STARTUPINFO>(),
                lpDesktop = @"winsta0\default"
            };

            var suffix = elevated ? "（管理员）" : string.Empty;

            // CreateProcessAsUserW honors the token's SessionId (requires SeAssignPrimaryTokenPrivilege,
            // which SYSTEM has). Do NOT fall back to CreateProcessWithTokenW: Secondary Logon ignores the
            // token's SessionId and starts the process in the caller's session, crashing with 0xc0000142.
            if (CreateProcessAsUserW(
                    hPrimaryToken,
                    null,
                    commandLine,
                    IntPtr.Zero,
                    IntPtr.Zero,
                    false,
                    CREATE_UNICODE_ENVIRONMENT | CREATE_NO_WINDOW,
                    envBlock,
                    workDir,
                    ref si,
                    out var pi))
            {
                var pid = pi.dwProcessId;
                CloseHandle(pi.hThread);
                CloseHandle(pi.hProcess);
                return new SessionLaunchResult(true, pid, $"已在子会话 #{targetSessionId} 中启动代理进程{suffix}（PID {pid}）。", elevated);
            }

            var errAsUser = Marshal.GetLastWin32Error();
            return SessionLaunchResult.Fail(
                $"无法直接通过 CreateProcessAsUser 在子会话 #{targetSessionId} 中启动代理（错误码 {errAsUser}）。");
        }
        finally
        {
            if (envBlock != IntPtr.Zero) DestroyEnvironmentBlock(envBlock);
        }
    }

    /// <summary>
    /// Launches the agent into the target Child Session. When running as Administrator (not SYSTEM),
    /// uses a temporary one-shot Task Scheduler task running as SYSTEM so CreateProcessAsUserW has
    /// SeAssignPrimaryTokenPrivilege + SeTcbPrivilege without installing any permanent Windows Service.
    /// </summary>
    public static async Task<(bool Success, string Message)> LaunchWithElevationFallbackAsync(
        uint targetSessionId,
        string agentExePath,
        string pipeName,
        string currentAppExePath,
        CancellationToken cancellationToken = default)
    {
        var args = $"--pipe \"{pipeName}\"";
        var isAdmin = ChildSessionEnvironmentService.IsAdministrator();
        var direct = LaunchInSession(targetSessionId, agentExePath, args, allowUnelevatedFallback: !isAdmin);
        if (ShouldKeepDirectLaunch(direct.Success, direct.Elevated, isAdmin))
        {
            return (true, direct.Message);
        }

        if (isAdmin)
        {
            var taskResult = await LaunchViaOneShotSystemTaskAsync(
                targetSessionId,
                pipeName,
                currentAppExePath,
                cancellationToken).ConfigureAwait(false);
            if (taskResult.Success)
                return taskResult;

            // Task Scheduler can fail with E_FAIL ("未指定的错误") on some Windows 11 26H2
            // systems or when the Schedule service / task store is broken (#19). Fall back to
            // a temporary one-shot LocalSystem Windows Service via SCM.
            var serviceResult = await LaunchViaOneShotServiceAsync(
                targetSessionId,
                pipeName,
                currentAppExePath,
                cancellationToken).ConfigureAwait(false);
            if (serviceResult.Success)
                return serviceResult;

            // Both SYSTEM escalation paths failed: only now fall back to launching an unelevated
            // agent so non-admin scripts can still run without racing the pipe server earlier.
            var unelevated = LaunchInSession(targetSessionId, agentExePath, args, allowUnelevatedFallback: true);
            if (unelevated.Success)
                return (true, $"{unelevated.Message}；提权回退失败，代理保持非管理员: {serviceResult.Message}");

            return (false, $"{taskResult.Message}；备选临时系统服务也启动失败: {serviceResult.Message}");
        }

        var psi = new ProcessStartInfo
        {
            FileName = currentAppExePath,
            Arguments = $"--launch-child-agent {targetSessionId} \"{pipeName}\"",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
                return (false, "Failed to start elevated agent launcher.");

            await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return proc.ExitCode == 0
                ? (true, $"Launched child-session agent via UAC helper into Session #{targetSessionId}.")
                : (false, $"Elevated agent launcher exited with code {proc.ExitCode}.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return (false, "UAC elevation cancelled while starting Child Session runner agent.");
        }
        catch (Exception ex)
        {
            return (false, $"Failed to launch agent: {ex.Message}");
        }
    }

    private static async Task<(bool Success, string Message)> LaunchViaOneShotSystemTaskAsync(
        uint targetSessionId,
        string pipeName,
        string currentAppExePath,
        CancellationToken cancellationToken)
    {
        var taskName = $"OKManager_ChildAgent_{Guid.NewGuid():N}";
        var xmlPath = Path.Combine(Path.GetTempPath(), $"{taskName}.xml");
        var escapedExe = System.Security.SecurityElement.Escape(currentAppExePath);
        var escapedArgs = System.Security.SecurityElement.Escape($"--launch-child-agent {targetSessionId} {pipeName}");
        var escapedWorkDir = System.Security.SecurityElement.Escape(Path.GetDirectoryName(currentAppExePath) ?? Environment.CurrentDirectory);
        var xml = $"""
            <?xml version="1.0" encoding="UTF-16"?>
            <Task version="1.2" xmlns="http://schemas.microsoft.com/windows/2004/02/mit/task">
              <Principals>
                <Principal id="Author">
                  <UserId>S-1-5-18</UserId>
                  <RunLevel>HighestAvailable</RunLevel>
                </Principal>
              </Principals>
              <Settings>
                <MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>
                <DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>
                <StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>
                <AllowHardTerminate>true</AllowHardTerminate>
                <StartWhenAvailable>false</StartWhenAvailable>
                <RunOnlyIfNetworkAvailable>false</RunOnlyIfNetworkAvailable>
                <AllowStartOnDemand>true</AllowStartOnDemand>
                <Enabled>true</Enabled>
                <Hidden>true</Hidden>
                <ExecutionTimeLimit>PT1M</ExecutionTimeLimit>
              </Settings>
              <Actions Context="Author">
                <Exec>
                  <Command>{escapedExe}</Command>
                  <Arguments>{escapedArgs}</Arguments>
                  <WorkingDirectory>{escapedWorkDir}</WorkingDirectory>
                </Exec>
              </Actions>
            </Task>
            """;
        try
        {
            await File.WriteAllTextAsync(xmlPath, xml, System.Text.Encoding.Unicode, cancellationToken).ConfigureAwait(false);

            var (createCode, createOut) = await RunSchtasksAsync(
                $"/Create /TN \"{taskName}\" /XML \"{xmlPath}\" /F",
                cancellationToken).ConfigureAwait(false);
            if (createCode != 0)
            {
                // Some Windows builds fail /XML import with E_FAIL ("未指定的错误"); retry with CLI flags.
                var cliArgs = BuildSchtasksCliCreateArguments(taskName, currentAppExePath, targetSessionId, pipeName);
                var (cliCode, cliOut) = await RunSchtasksAsync(cliArgs, cancellationToken).ConfigureAwait(false);
                if (cliCode != 0)
                {
                    return (false, $"创建一次性系统计划任务失败（退出码 {createCode}）: {createOut}");
                }
            }

            var (runCode, runOut) = await RunSchtasksAsync(
                $"/Run /TN \"{taskName}\"",
                cancellationToken).ConfigureAwait(false);
            if (runCode != 0)
            {
                return (false, $"触发一次性系统计划任务失败（退出码 {runCode}）: {runOut}");
            }

            return (true, $"已通过一次性系统任务在子会话 #{targetSessionId} 中启动管理员代理。");
        }
        finally
        {
            try { File.Delete(xmlPath); } catch { }
            try
            {
                // Give Task Scheduler a moment to launch the process before deleting the task definition.
                await Task.Delay(1500, CancellationToken.None).ConfigureAwait(false);
                await RunSchtasksAsync($"/Delete /TN \"{taskName}\" /F", CancellationToken.None).ConfigureAwait(false);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    private static async Task<(int ExitCode, string Output)> RunSchtasksAsync(string arguments, CancellationToken ct)
    {
        using var proc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "schtasks.exe",
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            }
        };
        proc.Start();
        var stdoutTask = proc.StandardOutput.ReadToEndAsync(ct);
        var stderrTask = proc.StandardError.ReadToEndAsync(ct);
        await proc.WaitForExitAsync(ct).ConfigureAwait(false);
        var output = (await stdoutTask.ConfigureAwait(false) + " " + await stderrTask.ConfigureAwait(false)).Trim();
        return (proc.ExitCode, output);
    }

    public static string BuildSchtasksCliCreateArguments(
        string taskName,
        string currentAppExePath,
        uint targetSessionId,
        string pipeName)
    {
        var taskRun = $"\\\"{currentAppExePath}\\\" --launch-child-agent {targetSessionId} {pipeName}";
        return $"/Create /TN \"{taskName}\" /TR \"{taskRun}\" /SC ONCE /ST 00:00 /RU SYSTEM /RL HIGHEST /F";
    }

    public static string BuildOneShotServiceBinaryPath(
        string currentAppExePath,
        uint targetSessionId,
        string pipeName,
        string serviceName)
        => $"\"{currentAppExePath}\" --launch-child-agent-service {targetSessionId} \"{pipeName}\" \"{serviceName}\"";

    private static Task<(bool Success, string Message)> LaunchViaOneShotServiceAsync(
        uint targetSessionId,
        string pipeName,
        string currentAppExePath,
        CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            var serviceName = $"OKManagerChildAgent_{Guid.NewGuid():N}";
            var binaryPath = BuildOneShotServiceBinaryPath(currentAppExePath, targetSessionId, pipeName, serviceName);

            IntPtr scm = OpenSCManagerW(null, null, SC_MANAGER_CREATE_SERVICE);
            if (scm == IntPtr.Zero)
            {
                var err = Marshal.GetLastWin32Error();
                return (false, $"OpenSCManager 失败（错误码 {err}: {new Win32Exception(err).Message}）");
            }

            IntPtr svc = IntPtr.Zero;
            try
            {
                svc = CreateServiceW(
                    scm,
                    serviceName,
                    serviceName,
                    SERVICE_ALL_ACCESS,
                    SERVICE_WIN32_OWN_PROCESS,
                    SERVICE_DEMAND_START,
                    SERVICE_ERROR_IGNORE,
                    binaryPath,
                    null,
                    IntPtr.Zero,
                    null,
                    null,
                    null);
                if (svc == IntPtr.Zero)
                {
                    var err = Marshal.GetLastWin32Error();
                    return (false, $"CreateService 失败（错误码 {err}: {new Win32Exception(err).Message}）");
                }

                if (!StartServiceW(svc, 0, IntPtr.Zero))
                {
                    var err = Marshal.GetLastWin32Error();
                    return (false, $"StartService 失败（错误码 {err}: {new Win32Exception(err).Message}）");
                }

                return (true, $"已通过一次性系统服务在子会话 #{targetSessionId} 中启动管理员代理。");
            }
            finally
            {
                if (svc != IntPtr.Zero)
                {
                    DeleteService(svc);
                    CloseServiceHandle(svc);
                }
                CloseServiceHandle(scm);
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Entry point for the temporary one-shot LocalSystem service (<c>--launch-child-agent-service</c>).
    /// Reports RUNNING to SCM, runs <paramref name="work"/>, then reports STOPPED cleanly.
    /// </summary>
    public static int RunOneShotServiceEntry(string serviceName, Func<bool> work)
    {
        var succeeded = false;
        ServiceCtrlHandlerProc ctrlHandler = _ => { };
        ServiceMainProc serviceMain = (_, _) =>
        {
            var statusHandle = RegisterServiceCtrlHandlerW(serviceName, ctrlHandler);
            var status = new SERVICE_STATUS
            {
                dwServiceType = SERVICE_WIN32_OWN_PROCESS,
                dwCurrentState = SERVICE_RUNNING,
                dwControlsAccepted = 0,
                dwWin32ExitCode = 0
            };
            if (statusHandle != IntPtr.Zero)
                SetServiceStatus(statusHandle, ref status);

            try
            {
                succeeded = work();
            }
            catch
            {
                succeeded = false;
            }
            finally
            {
                status.dwCurrentState = SERVICE_STOPPED;
                status.dwWin32ExitCode = succeeded ? 0u : 1u;
                if (statusHandle != IntPtr.Zero)
                    SetServiceStatus(statusHandle, ref status);
            }
        };

        var namePtr = Marshal.StringToHGlobalUni(serviceName);
        try
        {
            var table = new[]
            {
                new SERVICE_TABLE_ENTRYW { lpServiceName = namePtr, lpServiceProc = serviceMain },
                new SERVICE_TABLE_ENTRYW { lpServiceName = IntPtr.Zero, lpServiceProc = null }
            };

            if (!StartServiceCtrlDispatcherW(table))
            {
                // If invoked directly outside SCM, still execute the launch work.
                return work() ? 0 : 1;
            }

            GC.KeepAlive(serviceMain);
            GC.KeepAlive(ctrlHandler);
            return succeeded ? 0 : 1;
        }
        finally
        {
            Marshal.FreeHGlobal(namePtr);
        }
    }

    private static List<int> FindInteractiveProcessesInSession(uint sessionId)
    {
        var pids = new List<int>();
        string[] preferred = ["explorer", "sihost", "ctfmon", "taskhostw"];
        foreach (var name in preferred)
        {
            foreach (var proc in Process.GetProcessesByName(name))
            {
                try
                {
                    if ((uint)proc.SessionId == sessionId)
                    {
                        pids.Add(proc.Id);
                    }
                }
                catch
                {
                    // Skip inaccessible processes.
                }
                finally
                {
                    proc.Dispose();
                }
            }
        }

        return pids;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct STARTUPINFO
    {
        public int cb;
        public string? lpReserved;
        public string? lpDesktop;
        public string? lpTitle;
        public uint dwX;
        public uint dwY;
        public uint dwXSize;
        public uint dwYSize;
        public uint dwXCountChars;
        public uint dwYCountChars;
        public uint dwFillAttribute;
        public uint dwFlags;
        public short wShowWindow;
        public short cbReserved2;
        public IntPtr lpReserved2;
        public IntPtr hStdInput;
        public IntPtr hStdOutput;
        public IntPtr hStdError;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_INFORMATION
    {
        public IntPtr hProcess;
        public IntPtr hThread;
        public int dwProcessId;
        public int dwThreadId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LUID
    {
        public uint LowPart;
        public int HighPart;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TOKEN_PRIVILEGES
    {
        public uint PrivilegeCount;
        public LUID Luid;
        public uint Attributes;
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LookupPrivilegeValueW(string? lpSystemName, string lpName, out LUID lpLuid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AdjustTokenPrivileges(
        IntPtr tokenHandle,
        [MarshalAs(UnmanagedType.Bool)] bool disableAllPrivileges,
        ref TOKEN_PRIVILEGES newState,
        uint bufferLength,
        IntPtr previousState,
        IntPtr returnLength);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSQueryUserToken(uint sessionId, out IntPtr phToken);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(
        IntPtr tokenHandle,
        int tokenInformationClass,
        IntPtr tokenInformation,
        uint tokenInformationLength,
        out uint returnLength);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateTokenEx(
        IntPtr hExistingToken,
        uint dwDesiredAccess,
        IntPtr lpTokenAttributes,
        int impersonationLevel,
        int tokenType,
        out IntPtr phNewToken);

    [DllImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateEnvironmentBlock(out IntPtr lpEnvironment, IntPtr hToken, [MarshalAs(UnmanagedType.Bool)] bool bInherit);

    [DllImport("userenv.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyEnvironmentBlock(IntPtr lpEnvironment);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessAsUserW(
        IntPtr hToken,
        string? lpApplicationName,
        string lpCommandLine,
        IntPtr lpProcessAttributes,
        IntPtr lpThreadAttributes,
        [MarshalAs(UnmanagedType.Bool)] bool bInheritHandles,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateProcessWithTokenW(
        IntPtr hToken,
        uint dwLogonFlags,
        string? lpApplicationName,
        string lpCommandLine,
        uint dwCreationFlags,
        IntPtr lpEnvironment,
        string? lpCurrentDirectory,
        ref STARTUPINFO lpStartupInfo,
        out PROCESS_INFORMATION lpProcessInformation);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr hObject);

    private const uint SC_MANAGER_CREATE_SERVICE = 0x0002;
    private const uint SERVICE_ALL_ACCESS = 0xF01FF;
    private const uint SERVICE_WIN32_OWN_PROCESS = 0x00000010;
    private const uint SERVICE_DEMAND_START = 0x00000003;
    private const uint SERVICE_ERROR_IGNORE = 0x00000000;
    private const uint SERVICE_STOPPED = 0x00000001;
    private const uint SERVICE_RUNNING = 0x00000004;

    private delegate void ServiceMainProc(uint dwNumServicesArgs, IntPtr lpServiceArgVectors);
    private delegate void ServiceCtrlHandlerProc(uint dwControl);

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_TABLE_ENTRYW
    {
        public IntPtr lpServiceName;
        public ServiceMainProc? lpServiceProc;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SERVICE_STATUS
    {
        public uint dwServiceType;
        public uint dwCurrentState;
        public uint dwControlsAccepted;
        public uint dwWin32ExitCode;
        public uint dwServiceSpecificExitCode;
        public uint dwCheckPoint;
        public uint dwWaitHint;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr OpenSCManagerW(string? lpMachineName, string? lpDatabaseName, uint dwDesiredAccess);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CreateServiceW(
        IntPtr hSCManager,
        string lpServiceName,
        string lpDisplayName,
        uint dwDesiredAccess,
        uint dwServiceType,
        uint dwStartType,
        uint dwErrorControl,
        string lpBinaryPathName,
        string? lpLoadOrderGroup,
        IntPtr lpdwTagId,
        string? lpDependencies,
        string? lpServiceStartName,
        string? lpPassword);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartServiceW(IntPtr hService, uint dwNumServiceArgs, IntPtr lpServiceArgVectors);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteService(IntPtr hService);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseServiceHandle(IntPtr hSCObject);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool StartServiceCtrlDispatcherW(SERVICE_TABLE_ENTRYW[] lpServiceStartTable);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr RegisterServiceCtrlHandlerW(string lpServiceName, ServiceCtrlHandlerProc lpHandlerProc);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetServiceStatus(IntPtr hServiceStatus, ref SERVICE_STATUS lpServiceStatus);
}
