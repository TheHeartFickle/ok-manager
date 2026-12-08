using System.Globalization;
using ScriptManager.Core.Models;

namespace ScriptManager.Core.Services;

/// <summary>
/// Pure scheduling rules for automatic queue execution. Enforces once-per-day execution
/// respecting <see cref="DailyResetSchedule"/> and the selected <see cref="QueueAutoRunMode"/>.
/// </summary>
public static class QueueAutoRunScheduler
{
    public static readonly TimeSpan After15MinutesDelay = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan After1HourDelay = TimeSpan.FromHours(1);
    public static readonly TimeSpan IdleThreshold = TimeSpan.FromMinutes(15);

    public static string FormatLogicalDate(DateOnly date)
        => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static DateOnly? TryParseLogicalDate(string? text)
        => DateOnly.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;

    public static bool HasAlreadyAutoRunToday(string? lastAutoRunLogicalDate, DateTimeOffset now, int dailyResetHour)
    {
        var last = TryParseLogicalDate(lastAutoRunLogicalDate);
        if (last is null) return false;
        var today = DailyResetSchedule.GetLogicalDate(now, dailyResetHour);
        return last.Value == today;
    }

    /// <summary>
    /// Returns true when Windows auto-start should exit immediately because a queue run already
    /// completed during the current logical day and the app was subsequently exited that same day.
    /// </summary>
    public static bool ShouldSkipAutoStart(
        string? lastCompletedQueueLogicalDate,
        string? lastExitedAfterQueueLogicalDate,
        DateTimeOffset now,
        int dailyResetHour)
        => HasAlreadyAutoRunToday(lastCompletedQueueLogicalDate, now, dailyResetHour) &&
           HasAlreadyAutoRunToday(lastExitedAfterQueueLogicalDate, now, dailyResetHour);

    public static bool ShouldTrigger(
        QueueAutoRunMode mode,
        DateTimeOffset appStartedAt,
        DateTimeOffset now,
        TimeSpan systemIdleDuration,
        int dailyResetHour,
        string? lastAutoRunLogicalDate,
        bool hasPendingQueuedTasks,
        bool isQueueRunning,
        bool isAnyScriptBusy,
        bool allowOnStartModes = true)
    {
        if (mode == QueueAutoRunMode.Never)
            return false;

        if (!hasPendingQueuedTasks || isQueueRunning || isAnyScriptBusy)
            return false;

        if (HasAlreadyAutoRunToday(lastAutoRunLogicalDate, now, dailyResetHour))
            return false;

        var elapsedSinceStart = now - appStartedAt;

        return mode switch
        {
            QueueAutoRunMode.ImmediateOnStart => allowOnStartModes,
            QueueAutoRunMode.After15MinutesOnStart => allowOnStartModes && elapsedSinceStart >= After15MinutesDelay,
            QueueAutoRunMode.After1HourOnStart => allowOnStartModes && elapsedSinceStart >= After1HourDelay,
            QueueAutoRunMode.After15MinutesIdle => systemIdleDuration >= IdleThreshold,
            _ => false
        };
    }
}
