using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.ServiceProcess;
using Microsoft.Win32;
using ScriptManager.Core.Localization;
using ScriptManager.Core.Models;

namespace ScriptManager.Win32;

/// <summary>
/// Checks and repairs Windows Child Session prerequisites (x64, supported Windows edition/version,
/// WTSEnableChildSessions, TermService, Schedule) and launches the lightweight runner agent inside the child session.
/// </summary>
public sealed class ChildSessionEnvironmentService
{
    private static readonly Version MinimumSupportedOsVersion = new(6, 2); // Windows 8 / Server 2012
    internal const string TerminalServicesPolicySubKey = @"SOFTWARE\Policies\Microsoft\Windows NT\Terminal Services";
    internal const string EnumerateHwBeforeSwValueName = "bEnumerateHWBeforeSW";

    public static ChildSessionSystemSupport CheckSystemSupport()
    {
        var is64Bit = Environment.Is64BitOperatingSystem;
        var osVersion = Environment.OSVersion.Version;
        var allowRemoteConnections = TryQueryAllowRemoteConnectionsPolicy();
        var (productName, editionId, currentBuild) = ReadRegistryOsInfo();
        var productType = TryGetProductType(osVersion);

        var supported = EvaluateSystemSupport(is64Bit, osVersion, HasChildSessionApi());
        var isHome = IsHomeEdition(allowRemoteConnections, editionId, productType);

        var displayName = FormatOsDisplayName(productName, editionId, currentBuild, osVersion, is64Bit);
        return new ChildSessionSystemSupport(supported, displayName, editionId, isHome);
    }

    /// <summary>
    /// Whether the Child Session can be tried at all: 64-bit Windows 8 or later that exports the
    /// Child Session API. The Windows edition is not a requirement: Home cannot host Remote Desktop
    /// for other PCs, but the loopback Child Session (WTSEnableChildSessions + the RDP ActiveX
    /// client's ConnectToChildSession) is reported to work there, as in BetterGI and Bunshin. Whether
    /// it really works shows in the connection result.
    /// </summary>
    public static bool EvaluateSystemSupport(bool is64Bit, Version osVersion, bool hasChildSessionApi)
        => is64Bit && osVersion >= MinimumSupportedOsVersion && hasChildSessionApi;

    /// <summary>
    /// True on editions that cannot host Remote Desktop (Home, S mode, Starter). Only used for a
    /// diagnostic note, never to block the Child Session.
    /// </summary>
    public static bool IsHomeEdition(bool? allowRemoteConnectionsPolicy, string? editionId, uint? productType)
    {
        if (allowRemoteConnectionsPolicy.HasValue)
            return !allowRemoteConnectionsPolicy.Value;

        if (productType.HasValue && IsUnsupportedProductType(productType.Value))
            return true;

        return !string.IsNullOrWhiteSpace(editionId) && IsUnsupportedEditionId(editionId);
    }

    private static bool HasChildSessionApi()
    {
        try
        {
            if (!NativeLibrary.TryLoad("wtsapi32.dll", out var handle))
                return false;
            try
            {
                return NativeLibrary.TryGetExport(handle, "WTSEnableChildSessions", out _)
                    && NativeLibrary.TryGetExport(handle, "WTSGetChildSessionId", out _);
            }
            finally
            {
                NativeLibrary.Free(handle);
            }
        }
        catch
        {
            // Let the connection attempt report the real error.
            return true;
        }
    }

    private static bool IsUnsupportedEditionId(string editionId)
    {
        var id = editionId.Trim();
        return id.StartsWith("Core", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("Cloud", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("Home", StringComparison.OrdinalIgnoreCase)
            || id.StartsWith("Starter", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsUnsupportedProductType(uint productType) => productType switch
    {
        0x02 => true, // PRODUCT_HOME_BASIC
        0x03 => true, // PRODUCT_HOME_PREMIUM
        0x05 => true, // PRODUCT_HOME_BASIC_N
        0x0B => true, // PRODUCT_STARTER
        0x1A => true, // PRODUCT_HOME_PREMIUM_N
        0x2F => true, // PRODUCT_STARTER_N
        0x42 => true, // PRODUCT_STARTER_E
        0x43 => true, // PRODUCT_HOME_BASIC_E
        0x44 => true, // PRODUCT_HOME_PREMIUM_E
        0x62 => true, // PRODUCT_CORE_N (Home N)
        0x63 => true, // PRODUCT_CORE_COUNTRYSPECIFIC (Home China)
        0x64 => true, // PRODUCT_CORE_SINGLELANGUAGE (Home Single Language)
        0x65 => true, // PRODUCT_CORE (Home)
        0xB2 => true, // PRODUCT_CLOUD (Windows S)
        0xB3 => true, // PRODUCT_CLOUDN
        0xB7 => true, // PRODUCT_CLOUDE (Windows SE)
        0xB8 => true, // PRODUCT_CLOUDEN
        _ => false
    };

    private static bool? TryQueryAllowRemoteConnectionsPolicy()
    {
        try
        {
            var hr = SLGetWindowsInformationDWORD(
                "TerminalServices-RemoteConnectionManager-AllowRemoteConnections",
                out var value);
            if (hr == 0)
            {
                return value != 0;
            }
        }
        catch
        {
            // Fall back to GetProductInfo / EditionID.
        }
        return null;
    }

    private static uint? TryGetProductType(Version osVersion)
    {
        try
        {
            if (GetProductInfo((uint)osVersion.Major, (uint)osVersion.Minor, 0, 0, out var productType) &&
                productType != 0)
            {
                return productType;
            }
        }
        catch
        {
            // Ignore when unavailable.
        }
        return null;
    }

    private static (string? ProductName, string? EditionId, int? CurrentBuild) ReadRegistryOsInfo()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (key is null)
                return (null, null, null);

            var productName = key.GetValue("ProductName") as string;
            var editionId = key.GetValue("EditionID") as string;
            int? build = null;
            if (key.GetValue("CurrentBuildNumber") is string buildStr && int.TryParse(buildStr, out var parsedBuild))
            {
                build = parsedBuild;
            }
            return (productName, editionId, build);
        }
        catch
        {
            return (null, null, null);
        }
    }

    internal static string FormatOsDisplayName(
        string? productName,
        string? editionId,
        int? currentBuild,
        Version osVersion,
        bool is64Bit)
    {
        var name = productName?.Trim();
        if (!string.IsNullOrWhiteSpace(name))
        {
            var build = currentBuild ?? osVersion.Build;
            if (build >= 22000 && name.StartsWith("Windows 10", StringComparison.OrdinalIgnoreCase))
            {
                name = "Windows 11" + name["Windows 10".Length..];
            }
            return is64Bit ? name : $"{name} (32-bit)";
        }

        if (!string.IsNullOrWhiteSpace(editionId))
        {
            var fallback = $"Windows {osVersion.Major}.{osVersion.Minor} ({editionId})";
            return is64Bit ? fallback : $"{fallback} (32-bit)";
        }

        return is64Bit ? $"Windows {osVersion}" : $"Windows {osVersion} (32-bit)";
    }

    public static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    public ChildSessionEnvironmentStatus CheckEnvironment(bool isAgentConnected = false)
    {
        var diagnostics = new List<string>();
        var is64Bit = Environment.Is64BitOperatingSystem;
        var systemSupport = CheckSystemSupport();
        if (!is64Bit)
            diagnostics.Add("需要 64 位 Windows 操作系统。");
        else if (!systemSupport.IsSupported)
            diagnostics.Add(Loc.Format("Child_DiagSystemUnsupported", systemSupport.OsDisplayName));

        var isAdmin = IsAdministrator();

        bool childEnabled = false;
        try
        {
            if (!WTSIsChildSessionsEnabled(out childEnabled))
            {
                var err = Marshal.GetLastWin32Error();
                diagnostics.Add($"查询子会话状态失败（Win32 错误码 {err}）。");
            }
            else if (!childEnabled)
            {
                diagnostics.Add("Windows 子会话功能尚未启用（WTSEnableChildSessions 为关闭）。");
            }
        }
        catch (Exception ex)
        {
            diagnostics.Add($"查询子会话状态异常: {ex.Message}");
        }

        var (termStatus, termRunning) = QueryService("TermService", diagnostics);

        var termServiceDll = ReadTermServiceDll();
        if (termServiceDll is not null && !IsNativeTermServiceDll(termServiceDll, Environment.SystemDirectory))
            diagnostics.Add(Loc.Format("Child_DiagTermServiceDllReplaced", termServiceDll));
        var (schedStatus, schedRunning) = QueryService("Schedule", diagnostics);

        var rdpHardwareGpuEnabled = IsRdpHardwareGpuEnabled();
        if (!rdpHardwareGpuEnabled)
        {
            diagnostics.Add("远程桌面硬件 GPU 策略尚未启用（bEnumerateHWBeforeSW），请前往「子会话 -> 一键修复」自动启用（建议重启后生效）。");
        }

        uint? childSessionId = TryGetChildSessionId();

        if (diagnostics.Count == 0)
        {
            diagnostics.Add("Windows 子会话所有前置检查均已通过。");
        }

        if (is64Bit && systemSupport.IsSupported && systemSupport.IsHomeEdition)
            diagnostics.Add(Loc.Format("Child_DiagHomeEdition", systemSupport.OsDisplayName));

        return new ChildSessionEnvironmentStatus
        {
            IsWindows64Bit = is64Bit,
            IsSystemVersionSupported = systemSupport.IsSupported,
            SystemVersionDisplay = systemSupport.OsDisplayName,
            IsAdministrator = isAdmin,
            IsChildSessionsEnabled = childEnabled,
            IsRdpHardwareGpuEnabled = rdpHardwareGpuEnabled,
            TermServiceStatus = termStatus,
            IsTermServiceRunning = termRunning,
            ScheduleServiceStatus = schedStatus,
            IsScheduleServiceRunning = schedRunning,
            ActiveChildSessionId = childSessionId,
            IsAgentConnected = isAgentConnected,
            DiagnosticMessages = diagnostics
        };
    }

    private const string TermServiceParametersSubKey = @"SYSTEM\CurrentControlSet\Services\TermService\Parameters";
    private const string TerminalServerSubKey = @"SYSTEM\CurrentControlSet\Control\Terminal Server";

    /// <summary>The Remote Desktop service's DLL (TermService\Parameters\ServiceDll), expanded; null when unreadable.</summary>
    public static string? ReadTermServiceDll()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(TermServiceParametersSubKey);
            return key?.GetValue("ServiceDll") is string value && !string.IsNullOrWhiteSpace(value)
                ? Environment.ExpandEnvironmentVariables(value.Trim())
                : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// True when the Remote Desktop service runs Windows' own termsrv.dll. RDP Wrapper and similar
    /// patches point ServiceDll at their own DLL; when they are outdated or half uninstalled the
    /// Child Session fails every time (BetterGI's environment check flags the same).
    /// </summary>
    public static bool IsNativeTermServiceDll(string serviceDll, string systemDirectory)
    {
        try
        {
            var expected = Path.GetFullPath(Path.Combine(systemDirectory, "termsrv.dll"));
            return string.Equals(Path.GetFullPath(serviceDll), expected, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Formats a compact OS summary for logs (display name, EditionID, build, and Home flag when applicable).
    /// </summary>
    public static string FormatSystemDiagnosticSummary(ChildSessionSystemSupport? support = null)
    {
        support ??= CheckSystemSupport();
        var editionPart = string.IsNullOrWhiteSpace(support.EditionId) ? string.Empty : $", EditionID={support.EditionId}";
        var homePart = support.IsHomeEdition ? ", Home" : string.Empty;
        return $"{support.OsDisplayName}{editionPart}{homePart}, Build={Environment.OSVersion.Version.Build}";
    }

    /// <summary>
    /// One log line about the Remote Desktop service, written when a Child Session connection fails,
    /// so a log shows what to look at: OS edition, service state, ServiceDll, child sessions, port, listener and policies.
    /// </summary>
    public static string DescribeRdpServiceState()
    {
        var parts = new List<string>
        {
            $"系统={FormatSystemDiagnosticSummary()}"
        };
        try
        {
            using var sc = new ServiceController("TermService");
            parts.Add($"TermService={FormatServiceStatus(sc.Status)}/{sc.StartType}");
        }
        catch (Exception ex)
        {
            parts.Add($"TermService=读取失败({ex.Message})");
        }

        var dll = ReadTermServiceDll();
        parts.Add($"ServiceDll={dll ?? "读取失败"}"
                  + (dll is not null && !IsNativeTermServiceDll(dll, Environment.SystemDirectory) ? "（非系统 termsrv.dll）" : string.Empty));

        try
        {
            parts.Add(WTSIsChildSessionsEnabled(out var enabled) ? $"子会话={(enabled ? "已启用" : "未启用")}" : "子会话=查询失败");
        }
        catch
        {
            parts.Add("子会话=查询失败");
        }

        var portStr = ReadRegistryValue(TerminalServerSubKey + @"\WinStations\RDP-Tcp", "PortNumber");
        parts.Add($"RDP-Tcp 端口={portStr ?? "未设置"}");
        parts.Add($"fEnableWinStation={ReadRegistryValue(TerminalServerSubKey + @"\WinStations\RDP-Tcp", "fEnableWinStation") ?? "未设置"}");

        var port = int.TryParse(portStr, out var parsedPort) && parsedPort > 0 && parsedPort <= 65535 ? parsedPort : 3389;
        parts.Add($"端口{port}监听={DescribeTcpPortListening(port)}");
        parts.Add($"localhost解析={DescribeLocalhostResolution()}");

        parts.Add($"fDenyTSConnections={ReadRegistryValue(TerminalServerSubKey, "fDenyTSConnections") ?? "未设置"}"
                  + $"（组策略 {ReadRegistryValue(TerminalServicesPolicySubKey, "fDenyTSConnections") ?? "未设置"}）");
        parts.Add($"LimitBlankPasswordUse={ReadRegistryValue(@"SYSTEM\CurrentControlSet\Control\Lsa", "LimitBlankPasswordUse") ?? "未设置"}");
        return string.Join("；", parts);
    }

    private static string DescribeTcpPortListening(int port)
    {
        try
        {
            var listeners = IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners();
            var matching = listeners.Where(ep => ep.Port == port).Select(ep => ep.Address.ToString()).Distinct().ToArray();
            return matching.Length > 0 ? $"是({string.Join(",", matching)})" : "否";
        }
        catch (Exception ex)
        {
            return $"查询失败({ex.Message})";
        }
    }

    private static string DescribeLocalhostResolution()
    {
        try
        {
            var addresses = Dns.GetHostAddresses("localhost");
            if (addresses.Length == 0) return "空";
            var hasNonLoopback = addresses.Any(ip => !IPAddress.IsLoopback(ip));
            var list = string.Join(",", addresses.Select(ip => ip.ToString()));
            return hasNonLoopback ? $"{list}（含非回环地址！）" : list;
        }
        catch (Exception ex)
        {
            return $"失败({ex.Message})";
        }
    }

    private static string? ReadRegistryValue(string subKey, string name)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(subKey);
            return key?.GetValue(name)?.ToString();
        }
        catch
        {
            return null;
        }
    }

    public static uint? TryGetChildSessionId()
    {
        try
        {
            if (WTSGetChildSessionId(out var sessionId) && sessionId != 0xFFFFFFFF && sessionId != 0)
            {
                return sessionId;
            }
        }
        catch
        {
            // Ignore when unavailable.
        }
        return null;
    }

    public static bool TryLogoffSession(uint sessionId, bool wait = false)
    {
        try
        {
            return WTSLogoffSession(IntPtr.Zero, (int)sessionId, wait);
        }
        catch
        {
            return false;
        }
    }

    public static bool TryLogoffCurrentSession(bool wait = false)
    {
        try
        {
            const int WTS_CURRENT_SESSION = -1;
            return WTSLogoffSession(IntPtr.Zero, WTS_CURRENT_SESSION, wait);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Enumerates all other Windows sessions belonging to the current user, excluding session 0 (services),
    /// the current process's session, and the active console session.
    /// </summary>
    public static IReadOnlyList<UserSessionInfo> EnumerateOtherCurrentUserSessions()
    {
        try
        {
            var currentSessionId = (uint)Process.GetCurrentProcess().SessionId;
            var activeConsoleSessionId = WTSGetActiveConsoleSessionId();
            var currentUserName = Environment.UserName;
            var currentDomainName = Environment.UserDomainName;
            var all = EnumerateAllSessions();
            return FilterOtherUserSessions(all, currentSessionId, activeConsoleSessionId, currentUserName, currentDomainName);
        }
        catch
        {
            return Array.Empty<UserSessionInfo>();
        }
    }

    public static IReadOnlyList<UserSessionInfo> FilterOtherUserSessions(
        IEnumerable<UserSessionInfo> sessions,
        uint currentSessionId,
        uint activeConsoleSessionId,
        string currentUserName,
        string currentDomainName)
    {
        var result = new List<UserSessionInfo>();
        foreach (var session in sessions)
        {
            if (session.SessionId == 0 || session.SessionId == currentSessionId)
                continue;

            if (activeConsoleSessionId != 0xFFFFFFFF && session.SessionId == activeConsoleSessionId)
                continue;

            if (string.IsNullOrWhiteSpace(session.UserName))
                continue;

            if (!string.Equals(session.UserName, currentUserName, StringComparison.OrdinalIgnoreCase))
                continue;

            if (!string.IsNullOrWhiteSpace(session.DomainName) &&
                !string.IsNullOrWhiteSpace(currentDomainName) &&
                !string.Equals(session.DomainName, currentDomainName, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (session.State is "Listen" or "Down" or "Init")
                continue;

            result.Add(session);
        }

        result.Sort((a, b) => a.SessionId.CompareTo(b.SessionId));
        return result;
    }

    private static IReadOnlyList<UserSessionInfo> EnumerateAllSessions()
    {
        const int WTSUserName = 5;
        const int WTSDomainName = 7;

        if (!WTSEnumerateSessionsW(IntPtr.Zero, 0, 1, out var pSessionInfo, out var count))
            return Array.Empty<UserSessionInfo>();

        var sessions = new List<UserSessionInfo>((int)count);
        try
        {
            var structSize = Marshal.SizeOf<WTS_SESSION_INFOW>();
            for (var i = 0; i < count; i++)
            {
                var currentPtr = IntPtr.Add(pSessionInfo, i * structSize);
                var info = Marshal.PtrToStructure<WTS_SESSION_INFOW>(currentPtr);
                var winStation = info.pWinStationName != IntPtr.Zero
                    ? Marshal.PtrToStringUni(info.pWinStationName) ?? string.Empty
                    : string.Empty;

                var userName = QuerySessionString(info.SessionId, WTSUserName);
                var domainName = QuerySessionString(info.SessionId, WTSDomainName);
                var stateName = info.State switch
                {
                    0 => "Active",
                    1 => "Connected",
                    2 => "ConnectQuery",
                    3 => "Shadow",
                    4 => "Disconnected",
                    5 => "Idle",
                    6 => "Listen",
                    7 => "Reset",
                    8 => "Down",
                    9 => "Init",
                    _ => info.State.ToString()
                };

                sessions.Add(new UserSessionInfo(
                    SessionId: info.SessionId,
                    UserName: userName,
                    DomainName: domainName,
                    WinStationName: winStation,
                    State: stateName,
                    IsDisconnected: info.State == 4,
                    IsActive: info.State == 0));
            }
        }
        finally
        {
            WTSFreeMemory(pSessionInfo);
        }

        return sessions;
    }

    private static string QuerySessionString(uint sessionId, int infoClass)
    {
        if (!WTSQuerySessionInformationW(IntPtr.Zero, sessionId, infoClass, out var buffer, out var bytesReturned))
            return string.Empty;

        try
        {
            return buffer != IntPtr.Zero && bytesReturned > 0
                ? Marshal.PtrToStringUni(buffer)?.TrimEnd('\0') ?? string.Empty
                : string.Empty;
        }
        finally
        {
            if (buffer != IntPtr.Zero)
                WTSFreeMemory(buffer);
        }
    }

    /// <summary>
    /// Returns true when the current process is running inside a local loopback RDP Child Session
    /// (as opposed to the main interactive console session).
    /// </summary>
    public static bool IsCurrentProcessInChildSession()
    {
        try
        {
            const uint WTS_CURRENT_SESSION = 0xFFFFFFFF;
            const int WTSClientName = 10;
            const int WTSClientAddress = 14;
            const int WTSClientProtocolType = 16;

            // 0 = Console, 1 = Legacy, 2 = RDP
            ushort protocolType = 0;
            if (WTSQuerySessionInformationW(IntPtr.Zero, WTS_CURRENT_SESSION, WTSClientProtocolType, out var protoBuf, out var protoBytes))
            {
                try
                {
                    if (protoBuf != IntPtr.Zero && protoBytes >= sizeof(ushort))
                    {
                        protocolType = (ushort)Marshal.ReadInt16(protoBuf);
                    }
                }
                finally
                {
                    if (protoBuf != IntPtr.Zero) WTSFreeMemory(protoBuf);
                }
            }

            // Console session is never a child session.
            if (protocolType != 2)
                return false;

            // Loopback RDP child session connects from the local machine itself.
            if (WTSQuerySessionInformationW(IntPtr.Zero, WTS_CURRENT_SESSION, WTSClientName, out var nameBuf, out var nameBytes))
            {
                try
                {
                    if (nameBuf != IntPtr.Zero && nameBytes > 0)
                    {
                        var clientName = Marshal.PtrToStringUni(nameBuf)?.TrimEnd('\0');
                        if (!string.IsNullOrWhiteSpace(clientName) &&
                            string.Equals(clientName, Environment.MachineName, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
                finally
                {
                    if (nameBuf != IntPtr.Zero) WTSFreeMemory(nameBuf);
                }
            }

            if (WTSQuerySessionInformationW(IntPtr.Zero, WTS_CURRENT_SESSION, WTSClientAddress, out var addrBuf, out var addrBytes))
            {
                try
                {
                    if (addrBuf != IntPtr.Zero && addrBytes >= Marshal.SizeOf<WTS_CLIENT_ADDRESS>())
                    {
                        var addr = Marshal.PtrToStructure<WTS_CLIENT_ADDRESS>(addrBuf);
                        // AF_UNSPEC (0): local loopback child session often reports unspecified/empty address.
                        if (addr.AddressFamily == 0)
                            return true;
                        // AF_INET (2): IPv4 is stored at bytes [2..5]. Loopback is 127.x.x.x or 0.0.0.0.
                        if (addr.AddressFamily == 2 && addr.Address is { Length: >= 6 } &&
                            (addr.Address[2] == 127 || (addr.Address[2] == 0 && addr.Address[3] == 0 && addr.Address[4] == 0 && addr.Address[5] == 0)))
                            return true;
                        // AF_INET6 (23): IPv6 ::1 (bytes [2..17] = 15 zeros followed by 1).
                        if (addr.AddressFamily == 23 && addr.Address is { Length: >= 18 })
                        {
                            var isLoopback6 = true;
                            for (var i = 2; i < 17; i++)
                            {
                                if (addr.Address[i] != 0) { isLoopback6 = false; break; }
                            }
                            if (isLoopback6 && (addr.Address[17] == 1 || addr.Address[17] == 0))
                                return true;
                        }
                    }
                }
                finally
                {
                    if (addrBuf != IntPtr.Zero) WTSFreeMemory(addrBuf);
                }
            }
        }
        catch
        {
            // Fall through to false.
        }

        return false;
    }

    /// <summary>
    /// Performs the privileged repair operations directly. Must be called from an elevated process.
    /// </summary>
    public static (bool Success, string Message) RepairElevated()
    {
        if (!IsAdministrator())
        {
            return (false, "修复环境需要管理员权限。");
        }

        var notes = new List<string>();

        if (!WTSEnableChildSessions(true))
        {
            var err = Marshal.GetLastWin32Error();
            return (false, $"启用子会话失败（WTSEnableChildSessions 错误码 {err}）。");
        }
        notes.Add("已启用 Windows 子会话。");

        EnsureServiceRunning("TermService", "demand", notes);
        EnsureServiceRunning("Schedule", "auto", notes);

        var (gpuOk, gpuNote) = EnableRdpHardwareGpu();
        notes.Add(gpuNote);
        if (!gpuOk)
        {
            return (false, string.Join(" ", notes));
        }

        return (true, string.Join(" ", notes));
    }

    public static bool IsRdpHardwareGpuEnabled()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(TerminalServicesPolicySubKey);
            return EvaluateRdpHardwareGpuPolicyValue(key?.GetValue(EnumerateHwBeforeSwValueName));
        }
        catch
        {
            return false;
        }
    }

    public static bool EvaluateRdpHardwareGpuPolicyValue(object? rawValue) => rawValue switch
    {
        int i => i == 1,
        uint u => u == 1,
        long l => l == 1,
        string s when int.TryParse(s, out var parsed) => parsed == 1,
        _ => false
    };

    public static (bool Success, string Message) EnableRdpHardwareGpu()
    {
        try
        {
            using var key = Registry.LocalMachine.CreateSubKey(TerminalServicesPolicySubKey, writable: true);
            if (key is null)
                return (false, "打开或创建 Terminal Services 策略注册表项失败。");

            var alreadyEnabled = EvaluateRdpHardwareGpuPolicyValue(key.GetValue(EnumerateHwBeforeSwValueName));
            if (alreadyEnabled)
                return (true, "远程桌面硬件 GPU 策略（bEnumerateHWBeforeSW=1）已处于启用状态。");

            key.SetValue(EnumerateHwBeforeSwValueName, 1, RegistryValueKind.DWord);
            return (true, "已启用远程桌面硬件 GPU 策略（bEnumerateHWBeforeSW=1，建议重启系统以确保生效）。");
        }
        catch (Exception ex)
        {
            return (false, $"启用远程桌面硬件 GPU 策略失败: {ex.Message}");
        }
    }

    /// <summary>
    /// Runs repair directly if elevated, otherwise triggers a UAC-elevated self-invocation
    /// with '--repair-child-session' so the user gets a standard Windows UAC prompt.
    /// </summary>
    public async Task<(bool Success, string Message)> RepairWithElevationAsync(
        string currentExecutablePath,
        CancellationToken cancellationToken = default)
    {
        if (IsAdministrator())
        {
            return await Task.Run(RepairElevated, cancellationToken).ConfigureAwait(false);
        }

        var psi = new ProcessStartInfo
        {
            FileName = currentExecutablePath,
            Arguments = "--repair-child-session",
            UseShellExecute = true,
            Verb = "runas",
            WindowStyle = ProcessWindowStyle.Hidden
        };

        try
        {
            using var proc = Process.Start(psi);
            if (proc is null)
                return (false, "启动提权修复进程失败。");

            await proc.WaitForExitAsync(cancellationToken).ConfigureAwait(false);
            return proc.ExitCode == 0
                ? (true, "已通过管理员权限完成子会话环境修复。")
                : (false, $"提权修复失败，退出码 {proc.ExitCode}。");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223) // ERROR_CANCELLED
        {
            return (false, "用户已取消 UAC 提权请求。");
        }
        catch (Exception ex)
        {
            return (false, $"提权失败: {ex.Message}");
        }
    }

    private static (string Status, bool Running) QueryService(string serviceName, List<string> diagnostics)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            var status = sc.Status;
            var statusZh = FormatServiceStatus(status);
            var running = status == ServiceControllerStatus.Running;
            if (!running)
            {
                diagnostics.Add($"服务 {serviceName} 当前状态为「{statusZh}」（需要运行中）。");
            }
            return (statusZh, running);
        }
        catch (Exception ex)
        {
            diagnostics.Add($"检测服务 {serviceName} 失败: {ex.Message}");
            return ("不可用", false);
        }
    }

    private static string FormatServiceStatus(ServiceControllerStatus status) => status switch
    {
        ServiceControllerStatus.Running => "运行中",
        ServiceControllerStatus.Stopped => "已停止",
        ServiceControllerStatus.StartPending => "正在启动",
        ServiceControllerStatus.StopPending => "正在停止",
        ServiceControllerStatus.Paused => "已暂停",
        ServiceControllerStatus.PausePending => "正在暂停",
        ServiceControllerStatus.ContinuePending => "正在恢复",
        _ => status.ToString()
    };

    private static void EnsureServiceRunning(string serviceName, string startMode, List<string> notes)
    {
        try
        {
            using var sc = new ServiceController(serviceName);
            if (sc.StartType == ServiceStartMode.Disabled)
            {
                RunSc($"config {serviceName} start= {startMode}");
                notes.Add($"已重新启用服务 {serviceName}。");
            }

            sc.Refresh();
            if (sc.Status != ServiceControllerStatus.Running)
            {
                sc.Start();
                sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(15));
                notes.Add($"已启动服务 {serviceName}。");
            }
        }
        catch (Exception ex)
        {
            notes.Add($"启动服务 {serviceName} 失败: {ex.Message}");
        }
    }

    private static void RunSc(string args)
    {
        using var proc = Process.Start(new ProcessStartInfo
        {
            FileName = "sc.exe",
            Arguments = args,
            UseShellExecute = false,
            CreateNoWindow = true
        });
        proc?.WaitForExit(10000);
    }

    [DllImport("slc.dll", CharSet = CharSet.Unicode)]
    private static extern int SLGetWindowsInformationDWORD(
        string pwszValueName,
        out uint pdwValue);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProductInfo(
        uint dwOSMajorVersion,
        uint dwOSMinorVersion,
        uint dwSpMajorVersion,
        uint dwSpMinorVersion,
        out uint pdwReturnedProductType);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSEnableChildSessions([MarshalAs(UnmanagedType.Bool)] bool bEnable);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSIsChildSessionsEnabled([MarshalAs(UnmanagedType.Bool)] out bool pbEnabled);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSGetChildSessionId(out uint pSessionId);

    [DllImport("kernel32.dll")]
    private static extern uint WTSGetActiveConsoleSessionId();

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSEnumerateSessionsW(
        IntPtr hServer,
        uint reserved,
        uint version,
        out IntPtr ppSessionInfo,
        out uint pCount);

    [DllImport("wtsapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSLogoffSession(IntPtr hServer, int sessionId, [MarshalAs(UnmanagedType.Bool)] bool bWait);

    [DllImport("wtsapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WTSQuerySessionInformationW(
        IntPtr hServer,
        uint sessionId,
        int wtsInfoClass,
        out IntPtr ppBuffer,
        out uint pBytesReturned);

    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr pMemory);

    [StructLayout(LayoutKind.Sequential)]
    private struct WTS_SESSION_INFOW
    {
        public uint SessionId;
        public IntPtr pWinStationName;
        public int State;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WTS_CLIENT_ADDRESS
    {
        public uint AddressFamily;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 20)]
        public byte[] Address;
    }
}
