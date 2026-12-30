using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using UPlay.Application.Puertos;

[assembly: InternalsVisibleTo("UPlay.Infrastructure.Tests")]

namespace UPlay.Infrastructure.Instancia;

/// <summary>
/// Instancia única por sesión de Windows mediante un mutex con nombre
/// <c>Local\UPlay.GameHub.&lt;SHA-256 del SID&gt;</c> (RF-10, plan §7).
/// La propiedad del mutex la mantiene un hilo dedicado, de modo que <see cref="Dispose"/> puede
/// llamarse desde cualquier hilo y siempre libera el mutex.
/// </summary>
public sealed class MutexInstanceCoordinator : IInstanceCoordinator
{
    private const string MutexPrefix = @"Local\UPlay.GameHub.";

    private readonly object _operationGate = new();
    private readonly AutoResetEvent _commandSignal = new(false);
    private readonly ManualResetEventSlim _commandCompleted = new(false);
    private readonly Thread _ownerThread;
    private readonly Mutex _mutex;

    private WorkerCommand _pendingCommand;
    private bool _acquireResult;
    private Exception? _workerError;
    private bool _workerOwnsMutex;
    private bool _clientOwnsMutex;
    private bool _disposed;

    /// <summary>Usa el SID de la cuenta de Windows actual.</summary>
    public MutexInstanceCoordinator() : this(GetCurrentUserSid())
    {
    }

    /// <summary>Constructor con SID inyectable para pruebas.</summary>
    internal MutexInstanceCoordinator(string sid)
    {
        MutexName = DeriveMutexName(sid);
        _mutex = new Mutex(false, MutexName);
        _ownerThread = new Thread(WorkerLoop)
        {
            IsBackground = true,
            Name = "GAME HUB instance coordinator"
        };
        _ownerThread.Start();
    }

    internal string MutexName { get; }

    internal static string DeriveMutexName(string sid)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sid);

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sid));
        return MutexPrefix + Convert.ToHexString(hash).ToLowerInvariant();
    }

    /// <inheritdoc />
    public bool TryBecomePrimary()
    {
        lock (_operationGate)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_clientOwnsMutex)
            {
                return true;
            }

            ExecuteOnOwnerThread(WorkerCommand.Acquire);

            if (_workerError is not null)
            {
                ExceptionDispatchInfo.Capture(_workerError).Throw();
            }

            if (_acquireResult)
            {
                _clientOwnsMutex = true;
            }

            return _acquireResult;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        lock (_operationGate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _clientOwnsMutex = false;

            try
            {
                ExecuteOnOwnerThread(WorkerCommand.Shutdown);
                _ownerThread.Join();
            }
            finally
            {
                _mutex.Dispose();
                _commandSignal.Dispose();
                _commandCompleted.Dispose();
            }
        }
    }

    private void ExecuteOnOwnerThread(WorkerCommand command)
    {
        _pendingCommand = command;
        _commandCompleted.Reset();
        _commandSignal.Set();
        if (!_commandCompleted.Wait(TimeSpan.FromSeconds(10)))
        {
            throw new TimeoutException("The instance coordinator worker thread did not respond in time.");
        }
    }

    private void WorkerLoop()
    {
        while (true)
        {
            _commandSignal.WaitOne();

            switch (_pendingCommand)
            {
                case WorkerCommand.Acquire:
                    AcquireOnOwnerThread();
                    _commandCompleted.Set();
                    break;

                case WorkerCommand.Shutdown:
                    ReleaseOnOwnerThread();
                    _commandCompleted.Set();
                    return;
            }
        }
    }

    private void AcquireOnOwnerThread()
    {
        try
        {
            bool acquired;
            try
            {
                acquired = _mutex.WaitOne(0);
            }
            catch (AbandonedMutexException)
            {
                // WaitOne(0) grants ownership when the mutex was abandoned.
                acquired = true;
            }

            if (acquired)
            {
                _workerOwnsMutex = true;
            }

            _acquireResult = acquired;
            _workerError = null;
        }
        catch (Exception exception)
        {
            _acquireResult = false;
            _workerError = exception;
        }
    }

    private void ReleaseOnOwnerThread()
    {
        if (!_workerOwnsMutex)
        {
            return;
        }

        _workerOwnsMutex = false;
        try
        {
            _mutex.ReleaseMutex();
        }
        catch (ApplicationException)
        {
            // The handle is disposed when the worker exits; the OS releases the mutex on process exit.
        }
    }

    private static string GetCurrentUserSid()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User?.Value
            ?? throw new InvalidOperationException("The current Windows identity has no user SID.");
    }

    private enum WorkerCommand
    {
        None,
        Acquire,
        Shutdown
    }
}
