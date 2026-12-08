using System.Xml.Linq;
using ScriptManager.Core.Models;
using ScriptManager.Core.Services;
using ScriptManager.Win32;
using Xunit;

namespace ScriptManager.Tests;

public sealed class AutoStartAndQueueAutoRunTests
{
    [Fact]
    public void AppState_Defaults_MatchExpectedValues()
    {
        var state = new AppState();

        Assert.True(state.AutoStartWithWindows);
        Assert.Equal(QueueAutoRunMode.Never, state.QueueAutoRunMode);
        Assert.False(state.ShutdownAfterQueue);
        Assert.Null(state.LastAutoQueueRunLogicalDate);
    }

    [Fact]
    public void AppState_CopyFrom_PreservesStartupAndQueueAutoRunSettings()
    {
        var src = new AppState
        {
            AutoStartWithWindows = false,
            QueueAutoRunMode = QueueAutoRunMode.After15MinutesIdle,
            LastAutoQueueRunLogicalDate = "2026-12-02",
            ShutdownAfterQueue = true
        };

        var dst = new AppState();
        dst.CopyFrom(src);

        Assert.False(dst.AutoStartWithWindows);
        Assert.Equal(QueueAutoRunMode.After15MinutesIdle, dst.QueueAutoRunMode);
        Assert.Equal("2026-12-02", dst.LastAutoQueueRunLogicalDate);
        // The old "shut down after the queue" checkbox moves into the scheduling settings.
        Assert.False(dst.ShutdownAfterQueue);
        Assert.Equal(PostQueuePowerAction.Shutdown, dst.Scheduling.PowerAction);
    }

    [Fact]
    public void QueueAutoRunScheduler_NeverMode_NeverTriggers()
    {
        var started = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.FromHours(8));
        var now = started.AddHours(2);

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.Never,
            started,
            now,
            TimeSpan.FromHours(1),
            dailyResetHour: 5,
            lastAutoRunLogicalDate: null,
            hasPendingQueuedTasks: true,
            isQueueRunning: false,
            isAnyScriptBusy: false));
    }

    [Fact]
    public void QueueAutoRunScheduler_ImmediateOnStart_TriggersOncePerDay()
    {
        // Logical dates use local time, so build the timestamp with the local offset (CI runs in UTC).
        var offset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 2, 8, 0, 0));
        var started = new DateTimeOffset(2026, 12, 2, 8, 0, 0, offset);

        Assert.True(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart,
            started,
            started,
            TimeSpan.Zero,
            dailyResetHour: 5,
            lastAutoRunLogicalDate: null,
            hasPendingQueuedTasks: true,
            isQueueRunning: false,
            isAnyScriptBusy: false,
            allowOnStartModes: true));

        // Already ran today -> must not run again
        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart,
            started,
            started.AddHours(2),
            TimeSpan.Zero,
            dailyResetHour: 5,
            lastAutoRunLogicalDate: "2026-12-02",
            hasPendingQueuedTasks: true,
            isQueueRunning: false,
            isAnyScriptBusy: false,
            allowOnStartModes: true));

        // Disallowed when user just switched dropdown after startup
        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart,
            started,
            started,
            TimeSpan.Zero,
            dailyResetHour: 5,
            lastAutoRunLogicalDate: null,
            hasPendingQueuedTasks: true,
            isQueueRunning: false,
            isAnyScriptBusy: false,
            allowOnStartModes: false));
    }

    [Fact]
    public void QueueAutoRunScheduler_DelayedOnStartModes_RespectElapsedTime()
    {
        var started = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.FromHours(8));

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After15MinutesOnStart, started, started.AddMinutes(14),
            TimeSpan.Zero, 5, null, true, false, false));

        Assert.True(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After15MinutesOnStart, started, started.AddMinutes(15),
            TimeSpan.Zero, 5, null, true, false, false));

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After1HourOnStart, started, started.AddMinutes(59),
            TimeSpan.Zero, 5, null, true, false, false));

        Assert.True(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After1HourOnStart, started, started.AddHours(1),
            TimeSpan.Zero, 5, null, true, false, false));
    }

    [Fact]
    public void QueueAutoRunScheduler_After15MinutesIdle_RespectsIdleThresholdAndDailyResetHour()
    {
        var offset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 3, 4, 30, 0));
        var started = new DateTimeOffset(2026, 12, 2, 20, 0, 0, offset);
        var beforeReset = new DateTimeOffset(2026, 12, 3, 4, 30, 0, offset);
        var afterReset = new DateTimeOffset(2026, 12, 3, 5, 1, 0, offset);

        // Idle < 15 min -> false
        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After15MinutesIdle, started, beforeReset,
            TimeSpan.FromMinutes(14), dailyResetHour: 5, lastAutoRunLogicalDate: null,
            hasPendingQueuedTasks: true, isQueueRunning: false, isAnyScriptBusy: false));

        // 04:30 with reset hour 05:00 still belongs to logical date 2026-12-02 -> already ran
        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After15MinutesIdle, started, beforeReset,
            TimeSpan.FromMinutes(20), dailyResetHour: 5, lastAutoRunLogicalDate: "2026-12-02",
            hasPendingQueuedTasks: true, isQueueRunning: false, isAnyScriptBusy: false));

        // 05:01 with reset hour 05:00 is logical date 2026-12-03 -> triggers once for the new day
        Assert.True(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.After15MinutesIdle, started, afterReset,
            TimeSpan.FromMinutes(15), dailyResetHour: 5, lastAutoRunLogicalDate: "2026-12-02",
            hasPendingQueuedTasks: true, isQueueRunning: false, isAnyScriptBusy: false));
    }

    [Fact]
    public void QueueAutoRunScheduler_DoesNotTriggerWhenBusyOrNoPendingTasks()
    {
        var started = new DateTimeOffset(2026, 12, 2, 8, 0, 0, TimeSpan.FromHours(8));

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart, started, started, TimeSpan.Zero, 5, null,
            hasPendingQueuedTasks: false, isQueueRunning: false, isAnyScriptBusy: false));

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart, started, started, TimeSpan.Zero, 5, null,
            hasPendingQueuedTasks: true, isQueueRunning: true, isAnyScriptBusy: false));

        Assert.False(QueueAutoRunScheduler.ShouldTrigger(
            QueueAutoRunMode.ImmediateOnStart, started, started, TimeSpan.Zero, 5, null,
            hasPendingQueuedTasks: true, isQueueRunning: false, isAnyScriptBusy: true));
    }

    [Fact]
    public void WindowsStartupService_BuildTaskXml_GeneratesValidElevatedLogonTask()
    {
        var xml = WindowsStartupService.BuildTaskXml(
            @"PC\User&Name",
            @"C:\OK-Manager\ScriptManager.App.exe",
            WindowsStartupService.AutoStartArgument,
            @"C:\OK-Manager");

        var doc = XDocument.Parse(xml);
        XNamespace ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

        Assert.Equal(@"PC\User&Name", doc.Descendants(ns + "LogonTrigger").Single().Element(ns + "UserId")?.Value);
        Assert.Equal("HighestAvailable", doc.Descendants(ns + "Principal").Single().Element(ns + "RunLevel")?.Value);
        Assert.Equal("IgnoreNew", doc.Descendants(ns + "Settings").Single().Element(ns + "MultipleInstancesPolicy")?.Value);
        Assert.Equal("PT0S", doc.Descendants(ns + "Settings").Single().Element(ns + "ExecutionTimeLimit")?.Value);
        Assert.Equal("false", doc.Descendants(ns + "Settings").Single().Element(ns + "DisallowStartIfOnBatteries")?.Value);
        Assert.Equal(@"C:\OK-Manager\ScriptManager.App.exe", doc.Descendants(ns + "Exec").Single().Element(ns + "Command")?.Value);
        Assert.Equal("--autostart", doc.Descendants(ns + "Exec").Single().Element(ns + "Arguments")?.Value);
        Assert.Equal(@"C:\OK-Manager", doc.Descendants(ns + "Exec").Single().Element(ns + "WorkingDirectory")?.Value);
    }

    [Fact]
    public void QueueAutoRunScheduler_ShouldSkipAutoStart_OnlyWhenCompletedAndExitedToday()
    {
        var offset = TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 8, 10, 0, 0));
        var sameDay = new DateTimeOffset(2026, 12, 8, 10, 0, 0, offset);
        var beforeNextReset = new DateTimeOffset(2026, 12, 9, 4, 30, 0, offset);
        var afterNextReset = new DateTimeOffset(2026, 12, 9, 5, 1, 0, offset);

        // Completed today AND exited today -> skip auto-start
        Assert.True(QueueAutoRunScheduler.ShouldSkipAutoStart("2026-12-08", "2026-12-08", sameDay, dailyResetHour: 5));
        // Still before 05:00 reset -> still logical day 2026-12-08 -> skip auto-start
        Assert.True(QueueAutoRunScheduler.ShouldSkipAutoStart("2026-12-08", "2026-12-08", beforeNextReset, dailyResetHour: 5));
        // Past 05:00 reset -> new logical day 2026-12-09 -> do not skip
        Assert.False(QueueAutoRunScheduler.ShouldSkipAutoStart("2026-12-08", "2026-12-08", afterNextReset, dailyResetHour: 5));

        // Completed today, but app was NOT exited -> do not skip
        Assert.False(QueueAutoRunScheduler.ShouldSkipAutoStart("2026-12-08", null, sameDay, dailyResetHour: 5));
        // Exited today, but queue did NOT complete today -> do not skip
        Assert.False(QueueAutoRunScheduler.ShouldSkipAutoStart("2026-12-07", "2026-12-08", sameDay, dailyResetHour: 5));
        Assert.False(QueueAutoRunScheduler.ShouldSkipAutoStart(null, "2026-12-08", sameDay, dailyResetHour: 5));
    }
}
