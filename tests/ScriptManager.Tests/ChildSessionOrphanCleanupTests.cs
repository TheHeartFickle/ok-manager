using ScriptManager.Core.Models;
using ScriptManager.Win32;

namespace ScriptManager.Tests;

public sealed class ChildSessionOrphanCleanupTests : IDisposable
{
    private readonly string _tempRoot;

    public ChildSessionOrphanCleanupTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), "ChildSessionOrphanTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempRoot);
    }

    [Fact]
    public void FilterOtherUserSessions_ExcludesServicesConsoleCurrentAndOtherUsers()
    {
        var sessions = new List<UserSessionInfo>
        {
            new(0, "", "", "Services", "Disconnected", true, false),
            new(1, "admin", "PC", "Console", "Active", false, true),
            new(2, "admin", "PC", "RDP-Tcp#1", "Active", false, true),
            new(4, "ADMIN", "pc", "", "Disconnected", true, false),
            new(5, "otheruser", "PC", "RDP-Tcp#2", "Disconnected", true, false),
            new(6, "admin", "OTHERDOMAIN", "RDP-Tcp#3", "Disconnected", true, false),
            new(7, "admin", "PC", "RDP-Tcp", "Listen", false, false),
            new(3, "admin", "PC", "RDP-Tcp#4", "Active", false, true),
        };

        var filtered = ChildSessionEnvironmentService.FilterOtherUserSessions(
            sessions,
            currentSessionId: 2,
            activeConsoleSessionId: 1,
            currentUserName: "admin",
            currentDomainName: "PC");

        Assert.Equal(new uint[] { 3, 4 }, filtered.Select(s => s.SessionId).ToArray());
    }

    [Fact]
    public void OwnedChildSessionTracker_CleansOrphansAndPreservesActiveAndUnownedSessions()
    {
        var filePath = Path.Combine(_tempRoot, "owned-child-sessions.json");
        var bootTime = new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero);
        var tracker = new OwnedChildSessionTracker(filePath, () => bootTime);

        tracker.RecordSession(3);
        tracker.RecordSession(4);
        tracker.RecordSession(9); // already gone

        var loggedOff = new List<uint>();
        var currentOtherSessions = new List<UserSessionInfo>
        {
            new(3, "admin", "PC", "", "Disconnected", true, false),
            new(4, "admin", "PC", "RDP-Tcp#2", "Active", false, true),
            new(8, "admin", "PC", "RDP-Tcp#8", "Active", false, true), // unowned external RDP
        };

        var cleaned = tracker.CleanupOrphanedSessions(
            () => currentOtherSessions,
            id =>
            {
                loggedOff.Add(id);
                return true;
            },
            activeOwnedSessionId: 4);

        Assert.Equal(new uint[] { 3 }, cleaned);
        Assert.Equal(new uint[] { 3 }, loggedOff);
        Assert.True(File.Exists(filePath)); // #4 still tracked

        tracker.ClearSession(4);
        Assert.False(File.Exists(filePath));
    }

    [Fact]
    public void OwnedChildSessionTracker_DiscardsEntriesAfterSystemReboot()
    {
        var filePath = Path.Combine(_tempRoot, "owned-child-sessions.json");
        var boot1 = new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero);
        var boot2 = boot1.AddHours(2);

        var trackerBeforeReboot = new OwnedChildSessionTracker(filePath, () => boot1);
        trackerBeforeReboot.RecordSession(2);

        var trackerAfterReboot = new OwnedChildSessionTracker(filePath, () => boot2);
        var loggedOff = new List<uint>();
        var cleaned = trackerAfterReboot.CleanupOrphanedSessions(
            () => new[] { new UserSessionInfo(2, "admin", "PC", "RDP-Tcp#1", "Active", false, true) },
            id =>
            {
                loggedOff.Add(id);
                return true;
            });

        Assert.Empty(cleaned);
        Assert.Empty(loggedOff);
        Assert.False(File.Exists(filePath));
    }

    [Fact]
    public void OwnedChildSessionTracker_KeepsFailedLogoffForRetry()
    {
        var filePath = Path.Combine(_tempRoot, "owned-child-sessions.json");
        var bootTime = new DateTimeOffset(2026, 12, 8, 1, 0, 0, TimeSpan.Zero);
        var tracker = new OwnedChildSessionTracker(filePath, () => bootTime);
        tracker.RecordSession(6);

        var other = new[] { new UserSessionInfo(6, "admin", "PC", "", "Disconnected", true, false) };
        var first = tracker.CleanupOrphanedSessions(() => other, _ => false);
        Assert.Empty(first);
        Assert.True(File.Exists(filePath));

        var second = tracker.CleanupOrphanedSessions(() => other, _ => true);
        Assert.Equal(new uint[] { 6 }, second);
        Assert.False(File.Exists(filePath));
    }

    public void Dispose()
    {
        try { Directory.Delete(_tempRoot, recursive: true); } catch { }
    }
}
