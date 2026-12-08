using ScriptManager.Core.Models;
using ScriptManager.Win32;

namespace ScriptManager.Tests;

public sealed class QueueTimeoutTests
{
    [Theory]
    [InlineData(null, true, null)]
    [InlineData("", true, null)]
    [InlineData("   ", true, null)]
    [InlineData("30", true, 30)]
    [InlineData(" 90 ", true, 90)]
    [InlineData("1", true, 1)]
    [InlineData("10080", true, 10080)]
    public void TryParseMinutes_AcceptsEmptyAndPositiveIntegers(string? input, bool ok, int? expected)
    {
        var result = QueueTimeout.TryParseMinutes(input, out var minutes, out var error);
        Assert.Equal(ok, result);
        Assert.Equal(expected, minutes);
        Assert.Null(error);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-5")]
    [InlineData("10081")]
    [InlineData("abc")]
    [InlineData("1.5")]
    public void TryParseMinutes_RejectsInvalidInput(string input)
    {
        var result = QueueTimeout.TryParseMinutes(input, out var minutes, out var error);
        Assert.False(result);
        Assert.Null(minutes);
        Assert.NotNull(error);
    }

    [Fact]
    public void IsValid_MatchesParseRules()
    {
        Assert.True(QueueTimeout.IsValid(null));
        Assert.True(QueueTimeout.IsValid(1));
        Assert.True(QueueTimeout.IsValid(QueueTimeout.MaxMinutes));
        Assert.False(QueueTimeout.IsValid(0));
        Assert.False(QueueTimeout.IsValid(-1));
        Assert.False(QueueTimeout.IsValid(QueueTimeout.MaxMinutes + 1));
    }

    [Fact]
    public void ShouldKeepDirectLaunch_ElevatedDirectLaunchIsAlwaysEnough()
    {
        Assert.True(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: true, directElevated: true, callerIsAdministrator: true));
        Assert.True(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: true, directElevated: true, callerIsAdministrator: false));
    }

    [Fact]
    public void ShouldKeepDirectLaunch_UnelevatedDirectLaunchOnlyWithoutAdminCaller()
    {
        // Admin caller must escalate: scripts whose exe requires Administrator would fail with 740.
        Assert.False(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: true, directElevated: false, callerIsAdministrator: true));
        // Without admin there is no escalation channel, so the unelevated agent is the best we have.
        Assert.True(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: true, directElevated: false, callerIsAdministrator: false));
    }

    [Fact]
    public void ShouldKeepDirectLaunch_FailedDirectLaunchNeverKept()
    {
        Assert.False(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: false, directElevated: false, callerIsAdministrator: true));
        Assert.False(ChildSessionProcessLauncher.ShouldKeepDirectLaunch(directSuccess: false, directElevated: true, callerIsAdministrator: true));
    }
}
