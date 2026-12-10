using System.Threading.Channels;

namespace RobotSvr.Host;

public sealed class ProtocolRobotFleetScheduler
{
    private readonly object _gate = new();
    private readonly Dictionary<long, ScheduledSession> _sessions = [];
    private readonly TimeSpan _interval;
    private readonly Channel<DecisionWorkItem> _actionQueue;
    private readonly SemaphoreSlim _actionQueueSlots;
    private readonly ProtocolRobotRateGate _actionRateGate;
    private long _nextRegistrationId;
    private long _tickCount;
    private long _processedDecisionCount;
    private long _throttledActionCount;
    private int _timerCreationCount;
    private int _queueDepth;
    private int _peakQueueDepth;

    public ProtocolRobotFleetScheduler(int decisionIntervalMilliseconds)
        : this(
            decisionIntervalMilliseconds,
            ProtocolRobotFleetOptions.MaximumRatePerSecond,
            queueCapacity: 1024)
    {
    }

    public ProtocolRobotFleetScheduler(
        int decisionIntervalMilliseconds,
        int actionRatePerSecond,
        int queueCapacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(decisionIntervalMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(decisionIntervalMilliseconds, 60000);
        ArgumentOutOfRangeException.ThrowIfLessThan(queueCapacity, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            queueCapacity,
            ProtocolRobotFleetOptions.MaximumQueueCapacity);

        _interval = TimeSpan.FromMilliseconds(decisionIntervalMilliseconds);
        _actionRateGate = new ProtocolRobotRateGate(actionRatePerSecond);
        _actionQueueSlots = new SemaphoreSlim(queueCapacity, queueCapacity);
        _actionQueue = Channel.CreateBounded<DecisionWorkItem>(new BoundedChannelOptions(queueCapacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true,
            SingleWriter = true,
            AllowSynchronousContinuations = false
        });
    }

    public int ActiveSessionCount
    {
        get
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 84, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _sessions.Count;
                }
            }
        }
    }

    public int QueueDepth => Volatile.Read(ref _queueDepth);

    public int PeakQueueDepth => Volatile.Read(ref _peakQueueDepth);

    public long TickCount => Interlocked.Read(ref _tickCount);

    public long ProcessedDecisionCount => Interlocked.Read(ref _processedDecisionCount);

    public long ThrottledActionCount => Interlocked.Read(ref _throttledActionCount);

    public int TimerCreationCount => Volatile.Read(ref _timerCreationCount);

    public ProtocolRobotFleetRegistration Register(IProtocolRobotSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        long registrationId = Interlocked.Increment(ref _nextRegistrationId);
        var scheduled = new ScheduledSession(registrationId, session);
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 84, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _sessions.Add(registrationId, scheduled);
            }
        }

        return new ProtocolRobotFleetRegistration(this, scheduled);
    }

    public async Task RunAsync(CancellationToken cancellationToken = default)
    {
        await RunAsync(cancellationToken, cancellationToken).ConfigureAwait(false);
        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task RunAsync(
        CancellationToken stopToken,
        CancellationToken abortToken)
    {
        if (Interlocked.Increment(ref _timerCreationCount) != 1)
        {
            Interlocked.Decrement(ref _timerCreationCount);
            throw new InvalidOperationException("同一个 Fleet 调度器只能运行一次。");
        }

        Task actionWorker = RunActionWorkerAsync(abortToken);
        try
        {
            using var timer = new PeriodicTimer(_interval);
            while (await timer.WaitForNextTickAsync(stopToken).ConfigureAwait(false))
            {
                Interlocked.Increment(ref _tickCount);
                ScheduledSession[] snapshot;
                using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 84, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _gate"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        snapshot = _sessions.Values.ToArray();
                    }
                }

                foreach (ScheduledSession scheduled in snapshot)
                {
                    if (!scheduled.TryQueue(out DecisionWorkItem workItem))
                    {
                        continue;
                    }

                    try
                    {
                        await EnqueueActionAsync(workItem, stopToken).ConfigureAwait(false);
                    }
                    catch
                    {
                        scheduled.CancelQueued();
                        throw;
                    }
                }
            }
        }
        catch (OperationCanceledException) when (stopToken.IsCancellationRequested)
        {
        }
        finally
        {
            _actionQueue.Writer.TryComplete();
            await ObserveActionWorkerAsync(actionWorker, abortToken).ConfigureAwait(false);
        }
    }

    private async Task RunActionWorkerAsync(CancellationToken abortToken)
    {
        try
        {
            await foreach (DecisionWorkItem workItem in _actionQueue.Reader
                               .ReadAllAsync(abortToken)
                               .ConfigureAwait(false))
            {
                MarkActionDequeued();
                try
                {
                    if (await _actionRateGate.WaitAsync(abortToken).ConfigureAwait(false))
                    {
                        Interlocked.Increment(ref _throttledActionCount);
                    }

                    await RunDecisionAsync(workItem, abortToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (abortToken.IsCancellationRequested)
                {
                    workItem.Scheduled.CancelQueued();
                    throw;
                }
            }
        }
        catch (OperationCanceledException) when (abortToken.IsCancellationRequested)
        {
        }
        finally
        {
            while (_actionQueue.Reader.TryRead(out DecisionWorkItem workItem))
            {
                MarkActionDequeued();
                workItem.Scheduled.CancelQueued();
            }
        }
    }

    private async Task RunDecisionAsync(
        DecisionWorkItem workItem,
        CancellationToken cancellationToken)
    {
        ScheduledSession scheduled = workItem.Scheduled;
        try
        {
            if (scheduled.TryBegin())
            {
                await scheduled.Session.RunDecisionOnceAsync(cancellationToken)
                    .ConfigureAwait(false);
                Interlocked.Increment(ref _processedDecisionCount);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch (Exception exception)
        {
            scheduled.TryFail(exception);
            RemoveFailed(scheduled);
        }
        finally
        {
            scheduled.Complete();
        }
    }

    private void RemoveFailed(ScheduledSession scheduled)
    {
        scheduled.DeactivateAndCaptureDecision();
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 84, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _sessions.Remove(scheduled.RegistrationId);
            }
        }
    }

    private async ValueTask UnregisterAsync(ScheduledSession scheduled)
    {
        Task activeDecision = scheduled.DeactivateAndCaptureDecision();
        using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_gate, 84, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _gate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _sessions.Remove(scheduled.RegistrationId);
            }
        }

        await activeDecision.ConfigureAwait(false);
    }

    private async ValueTask EnqueueActionAsync(
        DecisionWorkItem workItem,
        CancellationToken cancellationToken)
    {
        await _actionQueueSlots.WaitAsync(cancellationToken).ConfigureAwait(false);
        int depth = Interlocked.Increment(ref _queueDepth);
        try
        {
            await _actionQueue.Writer.WriteAsync(workItem, cancellationToken).ConfigureAwait(false);
            UpdatePeakQueueDepth(depth);
        }
        catch
        {
            Interlocked.Decrement(ref _queueDepth);
            _actionQueueSlots.Release();
            throw;
        }
    }

    private void MarkActionDequeued()
    {
        Interlocked.Decrement(ref _queueDepth);
        _actionQueueSlots.Release();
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

    private static async Task ObserveActionWorkerAsync(
        Task actionWorker,
        CancellationToken abortToken)
    {
        try
        {
            await actionWorker.ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (abortToken.IsCancellationRequested)
        {
        }
    }

    internal sealed class ScheduledSession
    {
        private readonly object _decisionGate = new();
        private readonly TaskCompletionSource<Exception> _failure =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        private TaskCompletionSource? _deactivationCompletion;
        private bool _active = true;
        private bool _queued;
        private bool _running;

        public ScheduledSession(long registrationId, IProtocolRobotSession session)
        {
            RegistrationId = registrationId;
            Session = session;
        }

        public long RegistrationId { get; }

        public IProtocolRobotSession Session { get; }

        public Task<Exception> Failure => _failure.Task;

        public void TryFail(Exception exception)
        {
            _failure.TrySetResult(exception);
        }

        public bool TryQueue(out DecisionWorkItem workItem)
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_decisionGate, 83, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _decisionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_active || _queued || _running)
                    {
                        workItem = default;
                        return false;
                    }

                    _queued = true;
                    workItem = new DecisionWorkItem(this);
                    return true;
                }
            }
        }

        public bool TryBegin()
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_decisionGate, 83, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _decisionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_queued)
                    {
                        return false;
                    }

                    _queued = false;
                    if (!_active)
                    {
                        CompleteDeactivationIfIdle();
                        return false;
                    }

                    _running = true;
                    return true;
                }
            }
        }

        public void Complete()
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_decisionGate, 83, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _decisionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _running = false;
                    CompleteDeactivationIfIdle();
                }
            }
        }

        public void CancelQueued()
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_decisionGate, 83, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _decisionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (!_queued || _running)
                    {
                        return;
                    }

                    _queued = false;
                    CompleteDeactivationIfIdle();
                }
            }
        }

        public Task DeactivateAndCaptureDecision()
        {
            using (var __lyoLockScope = Robot.Core.LockDiagnostics.Track(_decisionGate, 83, "RobotSvr/Host/ProtocolRobotFleetScheduler.cs :: _decisionGate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _active = false;
                    if (!_queued && !_running)
                    {
                        return Task.CompletedTask;
                    }

                    _deactivationCompletion ??= new TaskCompletionSource(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    return _deactivationCompletion.Task;
                }
            }
        }

        private void CompleteDeactivationIfIdle()
        {
            if (!_active && !_queued && !_running)
            {
                _deactivationCompletion?.TrySetResult();
            }
        }
    }

    internal readonly record struct DecisionWorkItem(ScheduledSession Scheduled);

    public sealed class ProtocolRobotFleetRegistration : IAsyncDisposable
    {
        private readonly ProtocolRobotFleetScheduler _owner;
        private ScheduledSession? _scheduled;

        internal ProtocolRobotFleetRegistration(
            ProtocolRobotFleetScheduler owner,
            ScheduledSession scheduled)
        {
            _owner = owner;
            _scheduled = scheduled;
        }

        public Task<Exception> Failure =>
            (_scheduled ?? throw new ObjectDisposedException(nameof(ProtocolRobotFleetRegistration))).Failure;

        public async ValueTask DisposeAsync()
        {
            ScheduledSession? scheduled = Interlocked.Exchange(ref _scheduled, null);
            if (scheduled is not null)
            {
                await _owner.UnregisterAsync(scheduled).ConfigureAwait(false);
            }
        }
    }
}
