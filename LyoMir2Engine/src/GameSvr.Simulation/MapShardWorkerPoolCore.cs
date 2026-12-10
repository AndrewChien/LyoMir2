using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Channels;

namespace GameSvr.Simulation;

public sealed record MapShardWorkerPoolCoreOptions(int WorkerCount, int QueueCapacity, TimeSpan TickTimeout)
{
    public void Validate()
    {
        if (WorkerCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(WorkerCount));
        }

        if (QueueCapacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(QueueCapacity));
        }

        if (TickTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(TickTimeout));
        }
    }

}

public readonly record struct MapShardTickContext(long SourceTick, string ShardId, int WorkerIndex);

public interface IMapShardCoreWorkItem
{
    object ShardIdentity { get; }

    string ShardId { get; }

    Action<MapShardTickContext> Execute { get; }
}

public interface IMapShardWorkerPoolObserver
{
    void WorkRejected(string shardId);

    void WorkQueued(int queueDepth);

    void TickTimedOut();

    void TickCompleted(int workItemCount, TimeSpan duration);

    void WorkerStopTimedOut(int workerIndex);

    void ShardAssigned(int workerIndex, string shardId);

    void WorkerStarted(int workerIndex);

    void QueueDepthChanged(int queueDepth);

    void WorkCompleted(string shardId, int workerIndex, TimeSpan duration);

    void WorkerStopped(int workerIndex);
}

/// <summary>
/// 与宿主领域类型解耦的固定地图分片 Worker 核心。分片按引用稳定绑定 Worker，
/// 同一 Tick 拒绝重复分片，并在阶段屏障等待所有有界工作完成。
/// </summary>
public sealed class MapShardWorkerPoolCore : IDisposable
{
    private sealed class Worker
    {
        public Worker(int index, Channel<QueuedWork> queue, Thread thread)
        {
            Index = index;
            Queue = queue;
            Thread = thread;
        }

        public int Index { get; }
        public Channel<QueuedWork> Queue { get; }
        public Thread Thread { get; }
        public int QueueDepth;
    }

    private sealed class TickBatch : IDisposable
    {
        private readonly CountdownEvent _remaining;
        private readonly ConcurrentQueue<Exception> _errors = new();
        private int _disposeRequested;
        private int _disposed;

        public TickBatch(int count)
        {
            _remaining = new CountdownEvent(count);
        }

        public void Complete(Exception? error)
        {
            if (error != null)
            {
                _errors.Enqueue(error);
            }

            bool completed = _remaining.Signal();
            if (completed && Volatile.Read(ref _disposeRequested) != 0)
            {
                DisposeCountdownOnce();
            }
        }

        public bool Wait(TimeSpan timeout) => _remaining.Wait(timeout);

        public void ThrowIfFailed()
        {
            if (!_errors.IsEmpty)
            {
                throw new AggregateException("地图分片工作执行失败。", _errors);
            }
        }

        public void Dispose()
        {
            Interlocked.Exchange(ref _disposeRequested, 1);
            bool completed;
            try
            {
                completed = _remaining.IsSet;
            }
            catch (ObjectDisposedException)
            {
                return;
            }
            if (completed)
            {
                DisposeCountdownOnce();
            }
        }

        private void DisposeCountdownOnce()
        {
            if (Interlocked.CompareExchange(ref _disposed, 1, 0) == 0)
            {
                _remaining.Dispose();
            }
        }

    }

    private readonly record struct QueuedWork(
        object ShardIdentity,
        long SourceTick,
        string ShardId,
        Action<MapShardTickContext> Execute,
        TickBatch Batch);

    private readonly MapShardWorkerPoolCoreOptions _options;
    private readonly IMapShardWorkerPoolObserver? _observer;
    private readonly Worker[] _workers;
    private readonly object _assignmentLock = new();
    private readonly Dictionary<object, int> _workerByShard = new(ReferenceEqualityComparer.Instance);
    private int _nextWorker;
    private int _liveWorkerCount;
    private int _stopped;

    public MapShardWorkerPoolCore(
        MapShardWorkerPoolCoreOptions options,
        IMapShardWorkerPoolObserver? observer = null)
    {
        options.Validate();
        _options = options;
        _observer = observer;
        _workers = new Worker[options.WorkerCount];

        for (var index = 0; index < _workers.Length; index++)
        {
            var queue = Channel.CreateBounded<QueuedWork>(new BoundedChannelOptions(options.QueueCapacity)
            {
                FullMode = BoundedChannelFullMode.Wait,
                SingleReader = true,
                SingleWriter = false,
                AllowSynchronousContinuations = false
            });
            var workerIndex = index;
            var thread = new Thread(() => RunWorker(workerIndex))
            {
                IsBackground = true,
                Name = $"MapShardWorker-{workerIndex}"
            };
            var worker = new Worker(workerIndex, queue, thread);
            _workers[index] = worker;
            worker.Thread.Start();
        }
    }

    public int WorkerCount => _workers.Length;

    public int QueueCapacity => _options.QueueCapacity;

    public int LiveWorkerCount => Volatile.Read(ref _liveWorkerCount);

    public int QueueDepth => TotalQueueDepth();

    public int AssignedShardCount
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_assignmentLock, 62, "GameSvr.Simulation/MapShardWorkerPoolCore.cs :: _assignmentLock"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _workerByShard.Count;
                }
            }
        }
    }

    public void ExecuteTick<TWorkItem>(long sourceTick, IReadOnlyList<TWorkItem> workItems)
        where TWorkItem : IMapShardCoreWorkItem
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _stopped) != 0, this);
        ArgumentNullException.ThrowIfNull(workItems);
        if (workItems.Count == 0)
        {
            return;
        }

        ValidateDistinctShards(workItems);
        using var batch = new TickBatch(workItems.Count);
        var started = Stopwatch.GetTimestamp();
        var queuedCount = 0;

        try
        {
            for (var index = 0; index < workItems.Count; index++)
            {
                var item = workItems[index];
                ArgumentNullException.ThrowIfNull(item.ShardIdentity);
                ArgumentNullException.ThrowIfNull(item.Execute);
                var worker = GetAssignedWorker(item.ShardIdentity, item.ShardId);
                var queuedWork = new QueuedWork(
                    item.ShardIdentity,
                    sourceTick,
                    item.ShardId ?? string.Empty,
                    item.Execute,
                    batch);
                Interlocked.Increment(ref worker.QueueDepth);
                if (!worker.Queue.Writer.TryWrite(queuedWork))
                {
                    Interlocked.Decrement(ref worker.QueueDepth);
                    _observer?.WorkRejected(item.ShardId ?? string.Empty);
                    batch.Complete(new InvalidOperationException($"地图分片 Worker {worker.Index} 队列已满：{item.ShardId}"));
                    continue;
                }

                queuedCount++;
                _observer?.WorkQueued(TotalQueueDepth());
            }

            if (!batch.Wait(_options.TickTimeout))
            {
                _observer?.TickTimedOut();
                throw new TimeoutException($"地图分片 Tick {sourceTick} 在 {_options.TickTimeout.TotalMilliseconds:F0}ms 内未完成。已入队 {queuedCount}/{workItems.Count}。 ");
            }

            batch.ThrowIfFailed();
        }
        finally
        {
            _observer?.TickCompleted(workItems.Count, Stopwatch.GetElapsedTime(started));
        }
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _stopped, 1) != 0)
        {
            return;
        }

        foreach (var worker in _workers)
        {
            worker.Queue.Writer.TryComplete();
        }

        List<string>? timedOutWorkers = null;
        foreach (var worker in _workers)
        {
            if (!worker.Thread.Join(TimeSpan.FromSeconds(2)))
            {
                _observer?.WorkerStopTimedOut(worker.Index);
                worker.Thread.Interrupt();
                if (!worker.Thread.Join(TimeSpan.FromSeconds(2)))
                {
                    timedOutWorkers ??= new List<string>();
                    timedOutWorkers.Add(worker.Thread.Name ?? worker.Index.ToString());
                }
            }
        }
        if (timedOutWorkers != null)
        {
            throw new InvalidOperationException(
                "地图分片 Worker 未能在停止期限内退出：" + string.Join(", ", timedOutWorkers));
        }
    }

    private static void ValidateDistinctShards<TWorkItem>(IReadOnlyList<TWorkItem> workItems)
        where TWorkItem : IMapShardCoreWorkItem
    {
        var identities = new HashSet<object>(ReferenceEqualityComparer.Instance);
        for (var index = 0; index < workItems.Count; index++)
        {
            if (workItems[index].ShardIdentity == null)
            {
                throw new ArgumentException("地图分片标识不能为空。", nameof(workItems));
            }

            if (!identities.Add(workItems[index].ShardIdentity))
            {
                throw new ArgumentException("同一 Tick 不允许为同一地图提交多个写任务。", nameof(workItems));
            }
        }
    }

    private Worker GetAssignedWorker(object shardIdentity, string shardId)
    {
        int workerIndex;
        bool assigned = false;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_assignmentLock, 62, "GameSvr.Simulation/MapShardWorkerPoolCore.cs :: _assignmentLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_workerByShard.TryGetValue(shardIdentity, out workerIndex))
                {
                    workerIndex = _nextWorker;
                    _nextWorker = (_nextWorker + 1) % _workers.Length;
                    _workerByShard.Add(shardIdentity, workerIndex);
                    assigned = true;
                }
            }
        }

        if (assigned)
        {
            _observer?.ShardAssigned(workerIndex, shardId);
        }
        return _workers[workerIndex];
    }

    private void RunWorker(int workerIndex)
    {
        var worker = _workers[workerIndex];
        Interlocked.Increment(ref _liveWorkerCount);
        _observer?.WorkerStarted(workerIndex);
        try
        {
            while (worker.Queue.Reader.WaitToReadAsync().AsTask().GetAwaiter().GetResult())
            {
                while (worker.Queue.Reader.TryRead(out var queuedWork))
                {
                    Interlocked.Decrement(ref worker.QueueDepth);
                    _observer?.QueueDepthChanged(TotalQueueDepth());
                    Exception? error = null;
                    var started = Stopwatch.GetTimestamp();
                    try
                    {
                        var context = new MapShardTickContext(
                            queuedWork.SourceTick,
                            queuedWork.ShardId,
                            workerIndex);
                        queuedWork.Execute(context);
                    }
                    catch (Exception exception)
                    {
                        error = exception;
                    }
                    finally
                    {
                        _observer?.WorkCompleted(queuedWork.ShardId, workerIndex, Stopwatch.GetElapsedTime(started));
                        queuedWork.Batch.Complete(error);
                    }
                }
            }
        }
        catch (ThreadInterruptedException)
        {
        }
        finally
        {
            _observer?.WorkerStopped(workerIndex);
            Interlocked.Decrement(ref _liveWorkerCount);
        }
    }

    private int TotalQueueDepth()
    {
        var total = 0;
        for (var index = 0; index < _workers.Length; index++)
        {
            total += Math.Max(0, Volatile.Read(ref _workers[index].QueueDepth));
        }

        return total;
    }
}
