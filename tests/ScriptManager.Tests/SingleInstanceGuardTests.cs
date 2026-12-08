using ScriptManager.Win32;
using Xunit;

namespace ScriptManager.Tests;

public sealed class SingleInstanceGuardTests
{
    private static (string MutexName, string PipeName) NewUniqueNames()
    {
        var id = Guid.NewGuid().ToString("N");
        return ($@"Local\OK-Manager-Test-Mutex-{id}", $"OK-Manager-Test-Pipe-{id}");
    }

    [Fact]
    public void TryAcquire_BlocksSecondInstance_UntilPrimaryDisposes()
    {
        var (mutexName, pipeName) = NewUniqueNames();

        using var primaryReady = new ManualResetEventSlim(false);
        using var releasePrimary = new ManualResetEventSlim(false);
        using var primaryReleased = new ManualResetEventSlim(false);
        SingleInstanceGuard? primaryGuard = null;

        var primaryThread = new Thread(() =>
        {
            primaryGuard = SingleInstanceGuard.TryAcquire(TimeSpan.Zero, mutexName, pipeName);
            primaryReady.Set();
            releasePrimary.Wait(TimeSpan.FromSeconds(10));
            primaryGuard?.Dispose();
            primaryReleased.Set();
        })
        { IsBackground = true };
        primaryThread.Start();

        Assert.True(primaryReady.Wait(TimeSpan.FromSeconds(5)));
        Assert.NotNull(primaryGuard);

        // Second instance on a different thread must fail to acquire.
        using var second = SingleInstanceGuard.TryAcquire(TimeSpan.Zero, mutexName, pipeName);
        Assert.Null(second);

        // After primary disposes, a new instance can acquire the lock.
        releasePrimary.Set();
        Assert.True(primaryReleased.Wait(TimeSpan.FromSeconds(5)));

        using var afterRelease = SingleInstanceGuard.TryAcquire(TimeSpan.FromSeconds(2), mutexName, pipeName);
        Assert.NotNull(afterRelease);
    }

    [Fact]
    public void NotifyExistingInstance_DeliversCommandsToPrimaryListener()
    {
        var (mutexName, pipeName) = NewUniqueNames();
        using var primary = SingleInstanceGuard.TryAcquire(TimeSpan.Zero, mutexName, pipeName);
        Assert.NotNull(primary);

        var received = new List<string>();
        using var firstReceived = new ManualResetEventSlim(false);
        using var secondReceived = new ManualResetEventSlim(false);

        primary!.StartListening(cmd =>
        {
            lock (received)
            {
                received.Add(cmd);
                if (received.Count == 1) firstReceived.Set();
                if (received.Count == 2) secondReceived.Set();
            }
        });

        Assert.True(SingleInstanceGuard.NotifyExistingInstance(
            SingleInstanceGuard.ActivateCommand,
            TimeSpan.FromSeconds(3),
            pipeName));
        Assert.True(firstReceived.Wait(TimeSpan.FromSeconds(3)));

        Assert.True(SingleInstanceGuard.NotifyExistingInstance(
            SingleInstanceGuard.ActivateAndRunQueueCommand,
            TimeSpan.FromSeconds(3),
            pipeName));
        Assert.True(secondReceived.Wait(TimeSpan.FromSeconds(3)));

        Assert.Equal(
            [SingleInstanceGuard.ActivateCommand, SingleInstanceGuard.ActivateAndRunQueueCommand],
            received);
    }

    [Fact]
    public void NotifyExistingInstance_ReturnsFalse_WhenNoListenerIsRunning()
    {
        var (_, pipeName) = NewUniqueNames();
        Assert.False(SingleInstanceGuard.NotifyExistingInstance(
            SingleInstanceGuard.ActivateCommand,
            TimeSpan.FromMilliseconds(200),
            pipeName));
    }

    [Fact]
    public void TryAcquire_RecoversFromAbandonedMutex()
    {
        var (mutexName, pipeName) = NewUniqueNames();
        using var acquired = new ManualResetEventSlim(false);

        // Simulate a crashed process: acquire the mutex on a thread that terminates without releasing it.
        var crashingThread = new Thread(() =>
        {
            var m = new Mutex(initiallyOwned: false, mutexName);
            Assert.True(m.WaitOne(TimeSpan.FromSeconds(2)));
            acquired.Set();
            // Intentionally do not release or dispose m; thread exits abandoning the mutex.
        })
        { IsBackground = true };
        crashingThread.Start();

        Assert.True(acquired.Wait(TimeSpan.FromSeconds(5)));
        Assert.True(crashingThread.Join(TimeSpan.FromSeconds(5)));

        using var recovered = SingleInstanceGuard.TryAcquire(TimeSpan.FromSeconds(2), mutexName, pipeName);
        Assert.NotNull(recovered);
    }
}
