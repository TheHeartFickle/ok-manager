using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;

namespace ScriptManager.Win32;

/// <summary>
/// Enforces a single running instance of OK-Manager per Windows user across sessions
/// using a named kernel Mutex, and forwards activation requests from secondary launches
/// to the primary instance over a user-scoped Named Pipe.
/// </summary>
public sealed class SingleInstanceGuard : IDisposable
{
    public const string ActivateCommand = "ACTIVATE";
    public const string ActivateAndRunQueueCommand = "ACTIVATE_AND_RUN_QUEUE";

    /// <summary>Written back by the primary once it has read a command.</summary>
    private const byte AckByte = 0x06;

    private readonly Mutex _mutex;
    private readonly string _pipeName;
    private readonly bool _ownsMutex;
    private CancellationTokenSource? _listenerCts;
    private Task? _listenerTask;
    private bool _disposed;

    private SingleInstanceGuard(Mutex mutex, string pipeName, bool ownsMutex)
    {
        _mutex = mutex;
        _pipeName = pipeName;
        _ownsMutex = ownsMutex;
    }

    public static string GetDefaultMutexName()
    {
        var sid = GetCurrentUserSidSuffix();
        return $@"Global\OK-Manager-SingleInstance-{sid}";
    }

    public static string GetDefaultPipeName()
    {
        var sid = GetCurrentUserSidSuffix();
        return $"OK-Manager-Activate-{sid}";
    }

    /// <summary>
    /// Attempts to acquire the single-instance lock. Returns a guard when this process
    /// is the primary instance, or null if another instance already holds the lock.
    /// </summary>
    public static SingleInstanceGuard? TryAcquire(
        TimeSpan waitTimeout = default,
        string? mutexName = null,
        string? pipeName = null)
    {
        var resolvedMutexName = string.IsNullOrWhiteSpace(mutexName) ? GetDefaultMutexName() : mutexName;
        var resolvedPipeName = string.IsNullOrWhiteSpace(pipeName) ? GetDefaultPipeName() : pipeName;

        Mutex? mutex = null;
        try
        {
            mutex = CreateOrOpenMutex(resolvedMutexName);
            bool acquired;
            try
            {
                acquired = mutex.WaitOne(waitTimeout);
            }
            catch (AbandonedMutexException)
            {
                // Previous owner terminated abnormally; this process now owns the mutex.
                acquired = true;
            }

            if (!acquired)
            {
                mutex.Dispose();
                return null;
            }

            return new SingleInstanceGuard(mutex, resolvedPipeName, ownsMutex: true);
        }
        catch (UnauthorizedAccessException)
        {
            // An elevated instance of the same user already holds the mutex.
            mutex?.Dispose();
            return null;
        }
        catch
        {
            mutex?.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Starts listening on the activation named pipe so subsequent launches can bring
    /// the primary window to the foreground (or trigger a queue run).
    /// </summary>
    public void StartListening(Action<string> onCommand)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        StopListening();

        _listenerCts = new CancellationTokenSource();
        var ct = _listenerCts.Token;
        _listenerTask = Task.Run(() => ListenLoopAsync(onCommand, ct), ct);
    }

    public void StopListening()
    {
        var cts = Interlocked.Exchange(ref _listenerCts, null);
        if (cts is null) return;

        try { cts.Cancel(); } catch { }
        cts.Dispose();
        _listenerTask = null;
    }

    /// <summary>
    /// Sends a command (e.g. <see cref="ActivateCommand"/>) to an already-running primary instance.
    /// Returns true once the primary has read the command and acknowledged it.
    /// </summary>
    public static bool NotifyExistingInstance(
        string command = ActivateCommand,
        TimeSpan? timeout = null,
        string? pipeName = null)
    {
        var resolvedPipeName = string.IsNullOrWhiteSpace(pipeName) ? GetDefaultPipeName() : pipeName;
        var connectTimeoutMs = (int)Math.Clamp((timeout ?? TimeSpan.FromSeconds(2)).TotalMilliseconds, 100, 10000);

        try
        {
            using var client = new NamedPipeClientStream(".", resolvedPipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
            client.Connect(connectTimeoutMs);
            var bytes = Encoding.UTF8.GetBytes(command + "\n");
            client.Write(bytes, 0, bytes.Length);
            client.Flush();

            // Stay connected until the primary has read the command. Closing right after the write can
            // drop it: if the client disconnects before the server's ConnectNamedPipe returns, Windows
            // fails the connection with ERROR_NO_DATA and the buffered command is lost.
            using var ackCts = new CancellationTokenSource(connectTimeoutMs);
            var ack = new byte[1];
            var read = client.ReadAsync(ack, ackCts.Token).AsTask().GetAwaiter().GetResult();
            return read == 1 && ack[0] == AckByte;
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        StopListening();

        if (_ownsMutex)
        {
            try
            {
                _mutex.ReleaseMutex();
            }
            catch (ApplicationException)
            {
                // Disposed from a different thread than the one that acquired it;
                // Dispose() still closes the handle and process exit releases it.
            }
            catch (ObjectDisposedException)
            {
            }
        }

        _mutex.Dispose();
    }

    private async Task ListenLoopAsync(Action<string> onCommand, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = CreateActivationPipeServer(_pipeName);
                await server.WaitForConnectionAsync(ct).ConfigureAwait(false);

                using var reader = new StreamReader(server, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, bufferSize: 256, leaveOpen: true);
                var line = await reader.ReadLineAsync(ct).ConfigureAwait(false);
                if (!string.IsNullOrWhiteSpace(line))
                {
                    try
                    {
                        await server.WriteAsync(new[] { AckByte }, ct).ConfigureAwait(false);
                        await server.FlushAsync(ct).ConfigureAwait(false);
                    }
                    catch (IOException)
                    {
                        // The sender gave up waiting; the command was still read, so handle it.
                    }

                    try
                    {
                        onCommand(line.Trim());
                    }
                    catch
                    {
                        // Never tear down the listener loop due to a handler exception.
                    }
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                try
                {
                    await Task.Delay(200, ct).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
            finally
            {
                server?.Dispose();
            }
        }
    }

    private static Mutex CreateOrOpenMutex(string name)
    {
        var security = new MutexSecurity();
        var currentUser = WindowsIdentity.GetCurrent().User;
        if (currentUser is not null)
        {
            security.AddAccessRule(new MutexAccessRule(
                currentUser,
                MutexRights.FullControl,
                AccessControlType.Allow));
        }

        security.AddAccessRule(new MutexAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            MutexRights.FullControl,
            AccessControlType.Allow));

        return MutexAcl.Create(initiallyOwned: false, name, out _, security);
    }

    private static NamedPipeServerStream CreateActivationPipeServer(string pipeName)
    {
        var security = new PipeSecurity();
        var currentUser = WindowsIdentity.GetCurrent().User;
        if (currentUser is not null)
        {
            security.AddAccessRule(new PipeAccessRule(
                currentUser,
                PipeAccessRights.FullControl,
                AccessControlType.Allow));
        }

        security.AddAccessRule(new PipeAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            PipeAccessRights.FullControl,
            AccessControlType.Allow));

        return NamedPipeServerStreamAcl.Create(
            pipeName,
            PipeDirection.InOut,
            maxNumberOfServerInstances: 1,
            PipeTransmissionMode.Byte,
            PipeOptions.Asynchronous,
            inBufferSize: 1024,
            outBufferSize: 16,
            security);
    }

    private static string GetCurrentUserSidSuffix()
    {
        try
        {
            var sid = WindowsIdentity.GetCurrent().User?.Value;
            if (!string.IsNullOrWhiteSpace(sid))
                return sid;
        }
        catch
        {
            // Fallback to username below.
        }

        return Environment.UserName.Replace('\\', '_').Replace('/', '_');
    }
}
