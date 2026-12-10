using System.Net.Sockets;
using Robot.Core;

namespace RobotSvr.Host;

public sealed class ResilientProtocolRobotSession : IProtocolRobotSession
{
    private readonly ProtocolLoginOptions _login;
    private readonly RobotConfiguration _configuration;
    private readonly SemaphoreSlim _sessionGate = new(1, 1);
    private readonly CancellationTokenSource _lifetime = new();
    private ProtocolRobotSession? _session;
    private long _commandCount;
    private long _reconnectCount;
    private int _disposed;

    private ResilientProtocolRobotSession(
        ProtocolLoginOptions login,
        RobotConfiguration configuration,
        ProtocolRobotSession session)
    {
        _login = login;
        _configuration = configuration;
        _session = session;
    }

    public long CommandCount => Interlocked.Read(ref _commandCount);

    public long ReconnectCount => Interlocked.Read(ref _reconnectCount);

    public static async Task<ResilientProtocolRobotSession> ConnectAsync(
        ProtocolLoginOptions login,
        RobotConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(configuration);
        login.Validate();
        configuration.Validate();

        ProtocolRobotSession session = await ProtocolRobotSession.ConnectAsync(
            login,
            configuration,
            cancellationToken).ConfigureAwait(false);
        return new ResilientProtocolRobotSession(login, configuration, session);
    }

    public async Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        await _sessionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            ProtocolRobotSession? session = _session;
            if (session is null)
            {
                return false;
            }

            try
            {
                bool submitted = await session.RunDecisionOnceAsync(cancellationToken)
                    .ConfigureAwait(false);
                if (submitted)
                {
                    Interlocked.Increment(ref _commandCount);
                }

                return submitted;
            }
            catch (Exception exception) when (IsTransportFailure(exception))
            {
                return false;
            }
        }
        finally
        {
            _sessionGate.Release();
        }
    }

    public async Task RunReceiveAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _disposed) != 0, this);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken,
            _lifetime.Token);

        while (true)
        {
            linked.Token.ThrowIfCancellationRequested();
            ProtocolRobotSession session = await GetCurrentSessionAsync(linked.Token)
                .ConfigureAwait(false);
            try
            {
                await session.RunReceiveAsync(linked.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (linked.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception) when (IsTransportFailure(exception))
            {
                await ReconnectAsync(session, linked.Token).ConfigureAwait(false);
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }
        _lifetime.Cancel();
        ProtocolRobotSession? session;
        await _sessionGate.WaitAsync().ConfigureAwait(false);
        try
        {
            session = _session;
            _session = null;
        }
        finally
        {
            _sessionGate.Release();
        }

        if (session is not null)
        {
            await session.DisposeAsync().ConfigureAwait(false);
        }

        _lifetime.Dispose();
    }

    private async Task<ProtocolRobotSession> GetCurrentSessionAsync(CancellationToken cancellationToken)
    {
        await _sessionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return _session ?? throw new IOException("Protocol session is reconnecting.");
        }
        finally
        {
            _sessionGate.Release();
        }
    }

    private async Task ReconnectAsync(
        ProtocolRobotSession disconnected,
        CancellationToken cancellationToken)
    {
        await _sessionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (!ReferenceEquals(_session, disconnected))
            {
                return;
            }

            _session = null;
        }
        finally
        {
            _sessionGate.Release();
        }

        await disconnected.DisposeAsync().ConfigureAwait(false);
        Exception? lastFailure = null;
        for (var attempt = 1; attempt <= _login.ReconnectMaxAttempts; attempt++)
        {
            int delayMilliseconds = CalculateDelayMilliseconds(attempt);
            await Task.Delay(delayMilliseconds, cancellationToken).ConfigureAwait(false);
            try
            {
                ProtocolRobotSession replacement = await ProtocolRobotSession.ConnectAsync(
                    _login,
                    _configuration,
                    cancellationToken).ConfigureAwait(false);
                bool discardReplacement;
                await _sessionGate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    discardReplacement = Volatile.Read(ref _disposed) != 0;
                    if (!discardReplacement)
                    {
                        _session = replacement;
                        Interlocked.Increment(ref _reconnectCount);
                    }
                }
                finally
                {
                    _sessionGate.Release();
                }

                if (discardReplacement)
                {
                    await replacement.DisposeAsync().ConfigureAwait(false);
                    throw new ObjectDisposedException(nameof(ResilientProtocolRobotSession));
                }

                return;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException exception)
            {
                lastFailure = exception;
            }
            catch (Exception exception) when (IsTransportFailure(exception))
            {
                lastFailure = exception;
            }
        }

        throw new IOException(
            $"Protocol session failed to reconnect after {_login.ReconnectMaxAttempts} attempts.",
            lastFailure);
    }

    private int CalculateDelayMilliseconds(int attempt)
    {
        int exponent = Math.Min(attempt - 1, 10);
        long delay = (long)_login.ReconnectBaseDelayMilliseconds << exponent;
        return (int)Math.Min(delay, 60000L);
    }

    private static bool IsTransportFailure(Exception exception)
    {
        return exception is IOException or SocketException or TimeoutException or ObjectDisposedException;
    }
}
