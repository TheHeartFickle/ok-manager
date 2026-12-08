using System.Text.Json;
using ScriptManager.Core.Models;

namespace ScriptManager.Win32;

/// <summary>
/// Persists Windows Child Session IDs created by OK-Manager so that if the host crashes or is
/// force-killed before logging off its child session, the next startup or connect can automatically
/// clean up those orphaned sessions without touching unrelated user RDP sessions.
/// </summary>
public sealed class OwnedChildSessionTracker
{
    private static readonly TimeSpan BootTimeTolerance = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    private readonly string _filePath;
    private readonly Func<DateTimeOffset> _bootTimeProvider;
    private readonly object _gate = new();

    public OwnedChildSessionTracker(string filePath, Func<DateTimeOffset>? bootTimeProvider = null)
    {
        _filePath = filePath;
        _bootTimeProvider = bootTimeProvider ?? GetCurrentSystemBootTimeUtc;
    }

    public static DateTimeOffset GetCurrentSystemBootTimeUtc()
        => DateTimeOffset.UtcNow - TimeSpan.FromMilliseconds(Environment.TickCount64);

    public void RecordSession(uint sessionId)
    {
        if (sessionId == 0) return;

        lock (_gate)
        {
            var currentBoot = _bootTimeProvider();
            var entries = LoadValidEntriesLocked(currentBoot);
            entries.RemoveAll(e => e.SessionId == sessionId);
            entries.Add(new TrackedSessionEntry(sessionId, currentBoot));
            SaveEntriesLocked(entries);
        }
    }

    public void ClearSession(uint sessionId)
    {
        lock (_gate)
        {
            var currentBoot = _bootTimeProvider();
            var entries = LoadValidEntriesLocked(currentBoot);
            if (entries.RemoveAll(e => e.SessionId == sessionId) > 0)
            {
                SaveEntriesLocked(entries);
            }
        }
    }

    public IReadOnlyList<uint> CleanupOrphanedSessions(
        Func<IReadOnlyList<UserSessionInfo>> enumerateOtherSessions,
        Func<uint, bool> logoffSession,
        uint? activeOwnedSessionId = null)
    {
        lock (_gate)
        {
            var currentBoot = _bootTimeProvider();
            var entries = LoadValidEntriesLocked(currentBoot);
            if (entries.Count == 0)
            {
                DeleteFileSafe();
                return Array.Empty<uint>();
            }

            var otherSessions = enumerateOtherSessions();
            var otherById = new Dictionary<uint, UserSessionInfo>();
            foreach (var session in otherSessions)
            {
                otherById[session.SessionId] = session;
            }

            var cleaned = new List<uint>();
            var remaining = new List<TrackedSessionEntry>();

            foreach (var entry in entries)
            {
                if (activeOwnedSessionId.HasValue && entry.SessionId == activeOwnedSessionId.Value)
                {
                    remaining.Add(entry);
                    continue;
                }

                if (!otherById.ContainsKey(entry.SessionId))
                {
                    // Already logged off or no longer belongs to this user / non-console.
                    continue;
                }

                if (logoffSession(entry.SessionId))
                {
                    cleaned.Add(entry.SessionId);
                }
                else
                {
                    // Keep for a future retry if WTSLogoffSession temporarily failed.
                    remaining.Add(entry);
                }
            }

            SaveEntriesLocked(remaining);
            return cleaned;
        }
    }

    private List<TrackedSessionEntry> LoadValidEntriesLocked(DateTimeOffset currentBoot)
    {
        try
        {
            if (!File.Exists(_filePath))
                return new List<TrackedSessionEntry>();

            var json = File.ReadAllText(_filePath);
            var list = JsonSerializer.Deserialize<List<TrackedSessionEntry>>(json, JsonOptions);
            if (list is null || list.Count == 0)
                return new List<TrackedSessionEntry>();

            // Discard entries from a previous OS boot, because Windows resets session IDs after reboot.
            return list
                .Where(e => e.SessionId != 0 && (e.BootTimeUtc - currentBoot).Duration() <= BootTimeTolerance)
                .ToList();
        }
        catch
        {
            return new List<TrackedSessionEntry>();
        }
    }

    private void SaveEntriesLocked(List<TrackedSessionEntry> entries)
    {
        if (entries.Count == 0)
        {
            DeleteFileSafe();
            return;
        }

        try
        {
            var dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllText(_filePath, JsonSerializer.Serialize(entries, JsonOptions));
        }
        catch
        {
            // Non-fatal: tracking is best-effort.
        }
    }

    private void DeleteFileSafe()
    {
        try
        {
            if (File.Exists(_filePath))
                File.Delete(_filePath);
        }
        catch
        {
            // Ignore.
        }
    }

    private sealed record TrackedSessionEntry(uint SessionId, DateTimeOffset BootTimeUtc);
}
