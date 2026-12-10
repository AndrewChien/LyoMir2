using System.Threading.Channels;
using Robot.Core;

namespace RobotSvr.Host;

public sealed class ProtocolRobotLoginAdmission
{
    private readonly IProtocolRobotSessionConnector _connector;
    private readonly Channel<LoginRequest> _queue;
    private readonly ProtocolRobotRateGate _rateGate;
    private readonly int _workerCount;
    private int _runState;
    private int _peakQueueDepth;
    private long _throttledLoginCount;

    public ProtocolRobotLoginAdmission(
        IProtocolRobotSessionConnector connector,
        int workerCount,
        int loginRatePerSecond,
        int queueCapacity)
    {
        _connector = connector ?? throw new ArgumentNullException(nameof(connector));
        ArgumentOutOfRangeException.ThrowIfLessThan(workerCount, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(workerCount, ProtocolRobotFleetOptions.MaximumStartupConcurrency);
        ArgumentOutOfRangeException.ThrowIfLessThan(queueCapacity, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(queueCapacity, ProtocolRobotFleetOptions.MaximumQueueCapacity);

        _workerCount = workerCount;
        _rateGate = new ProtocolRobotRateGate(loginRatePerSecond);
        _queue = Channel.CreateBounded<LoginRequest>(new BoundedChannelOptions(queueCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = workerCount == 1,
            SingleWriter = false,
            AllowSynchronousContinuations = false
        });
    }

    public int QueueDepth => _queue.Reader.Count;

    public int PeakQueueDepth => Volatile.Read(ref _peakQueueDepth);

    public long ThrottledLoginCount => Interlocked.Read(ref _throttledLoginCount);

    public async Task<IProtocolRobotSession> ConnectAsync(
        ProtocolLoginOptions login,
        RobotConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(login);
        ArgumentNullException.ThrowIfNull(configuration);
        var request = new LoginRequest(login, configuration, cancellationToken);
        using CancellationTokenRegistration registration = cancellationToken.Register(
            static state =>
            {
                var pending = (LoginRequest)state!;
                pending.Completion.TrySetCanceled(pending.CancellationToken);
            },
            request);
        try
        {
            await _queue.Writer.WriteAsync(request, cancellationToken).ConfigureAwait(false);
            UpdatePeakQueueDepth(_queue.Reader.Count);
        }
        catch (ChannelClosedException exception)
        {
            throw new OperationCanceledException("RobotSvr 已停止接受新的登录请求。", exception, cancellationToken);
        }

        return await request.Completion.Task.ConfigureAwait(false);
    }

    public async Task RunAsync(
        CancellationToken stopToken,
        CancellationToken abortToken = default)
    {
        if (Interlocked.Exchange(ref _runState, 1) != 0)
        {
            throw new InvalidOperationException("同一个登录准入器只能运行一次。");
        }

        using CancellationTokenRegistration registration = stopToken.Register(
            static state => ((ChannelWriter<LoginRequest>)state!).TryComplete(),
            _queue.Writer);
        var workers = new Task[_workerCount];
        for (var index = 0; index < workers.Length; index++)
        {
            workers[index] = RunWorkerAsync(stopToken, abortToken);
        }

        try
        {
            await Task.WhenAll(workers).ConfigureAwait(false);
        }
        finally
        {
            _queue.Writer.TryComplete();
            CancelPending(stopToken.IsCancellationRequested ? stopToken : abortToken);
        }
    }

    public void Complete()
    {
        _queue.Writer.TryComplete();
    }

    private async Task RunWorkerAsync(CancellationToken stopToken, CancellationToken abortToken)
    {
        try
        {
            await foreach (LoginRequest request in _queue.Reader.ReadAllAsync(abortToken).ConfigureAwait(false))
            {
                if (stopToken.IsCancellationRequested || request.CancellationToken.IsCancellationRequested)
                {
                    request.Completion.TrySetCanceled(
                        request.CancellationToken.IsCancellationRequested
                            ? request.CancellationToken
                            : stopToken);
                    continue;
                }

                using var linked = CancellationTokenSource.CreateLinkedTokenSource(
                    stopToken,
                    abortToken,
                    request.CancellationToken);
                try
                {
                    if (await _rateGate.WaitAsync(linked.Token).ConfigureAwait(false))
                    {
                        Interlocked.Increment(ref _throttledLoginCount);
                    }

                    IProtocolRobotSession session = await _connector.ConnectAsync(
                        request.Login,
                        request.Configuration,
                        linked.Token).ConfigureAwait(false);
                    if (!request.Completion.TrySetResult(session))
                    {
                        await session.DisposeAsync().ConfigureAwait(false);
                    }
                }
                catch (OperationCanceledException) when (linked.IsCancellationRequested)
                {
                    request.Completion.TrySetCanceled(linked.Token);
                }
                catch (Exception exception)
                {
                    request.Completion.TrySetException(exception);
                }
            }
        }
        catch (OperationCanceledException) when (abortToken.IsCancellationRequested)
        {
        }
    }

    private void CancelPending(CancellationToken cancellationToken)
    {
        while (_queue.Reader.TryRead(out LoginRequest? request))
        {
            request.Completion.TrySetCanceled(cancellationToken);
        }
    }

    private void UpdatePeakQueueDepth(int candidate)
    {
        int current;
        do
        {
            current = Volatile.Read(ref _peakQueueDepth);
            if (candidate <= current)
            {
                return;
            }
        }
        while (Interlocked.CompareExchange(ref _peakQueueDepth, candidate, current) != current);
    }

    private sealed record LoginRequest(
        ProtocolLoginOptions Login,
        RobotConfiguration Configuration,
        CancellationToken CancellationToken)
    {
        public TaskCompletionSource<IProtocolRobotSession> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}
