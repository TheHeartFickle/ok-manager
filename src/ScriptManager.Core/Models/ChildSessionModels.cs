namespace ScriptManager.Core.Models;

public enum ChildSessionConnectionState
{
    Disconnected,
    Connecting,
    Connected,
    Error
}

public sealed record ChildSessionSystemSupport(
    bool IsSupported,
    string OsDisplayName,
    string? EditionId,
    bool IsHomeEdition = false);

public sealed class ChildSessionEnvironmentStatus
{
    public bool IsWindows64Bit { get; init; }
    public bool IsSystemVersionSupported { get; init; } = true;
    public string SystemVersionDisplay { get; init; } = string.Empty;
    public bool IsAdministrator { get; init; }
    public bool IsChildSessionsEnabled { get; init; }
    public bool IsRdpHardwareGpuEnabled { get; init; }
    public string TermServiceStatus { get; init; } = "Unknown";
    public bool IsTermServiceRunning { get; init; }
    public string ScheduleServiceStatus { get; init; } = "Unknown";
    public bool IsScheduleServiceRunning { get; init; }
    public uint? ActiveChildSessionId { get; init; }
    public bool IsAgentConnected { get; init; }
    public IReadOnlyList<string> DiagnosticMessages { get; init; } = Array.Empty<string>();

    public bool IsReady =>
        IsWindows64Bit &&
        IsSystemVersionSupported &&
        IsChildSessionsEnabled &&
        IsTermServiceRunning &&
        IsScheduleServiceRunning;
}

public sealed record ChildSessionResolutionPreset(
    string Label,
    int Width,
    int Height,
    bool MatchPrimary = false)
{
    public override string ToString() => Label;
}

public sealed record UserSessionInfo(
    uint SessionId,
    string UserName,
    string DomainName,
    string WinStationName,
    string State,
    bool IsDisconnected,
    bool IsActive);
