using System.Collections.Concurrent;

namespace GameSvr.Simulation.Tests;

public sealed class MapShardWorkerPoolCoreTests
{
    [Fact]
    public async Task IndependentShardsRunInParallelOnStableFixedWorkers()
    {
        var observer = new RecordingObserver();
        using var pool = new MapShardWorkerPoolCore(
            new MapShardWorkerPoolCoreOptions(2, 16, TimeSpan.FromSeconds(5)),
            observer);
        Assert.True(SpinWait.SpinUntil(() => pool.LiveWorkerCount == 2, TimeSpan.FromSeconds(2)));

        object shardA = new();
        object shardB = new();
        using var entered = new CountdownEvent(2);
        using var release = new ManualResetEventSlim(false);
        var workers = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        CoreWorkItem[] workItems =
        {
            new(shardA, "A", context => Enter(context, entered, release, workers)),
            new(shardB, "B", context => Enter(context, entered, release, workers))
        };

        Task tick = Task.Run(() => pool.ExecuteTick(42, workItems));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
        release.Set();
        await tick;

        Assert.Equal(2, workers.Count);
        Assert.NotEqual(workers["A"], workers["B"]);
        Assert.Equal(2, pool.AssignedShardCount);
        Assert.Equal(2, observer.Assigned);
        Assert.Equal(2, observer.Completed);
        Assert.Equal(0, pool.QueueDepth);
    }

    [Fact]
    public void DuplicateShardInSameTickIsRejectedBeforeQueueing()
    {
        using var pool = new MapShardWorkerPoolCore(
            new MapShardWorkerPoolCoreOptions(1, 4, TimeSpan.FromSeconds(2)));
        object identity = new();
        CoreWorkItem[] workItems =
        {
            new(identity, "same", _ => { }),
            new(identity, "same", _ => { })
        };

        ArgumentException error = Assert.Throws<ArgumentException>(() => pool.ExecuteTick(1, workItems));

        Assert.Contains("同一 Tick", error.Message, StringComparison.Ordinal);
        Assert.Equal(0, pool.AssignedShardCount);
        Assert.Equal(0, pool.QueueDepth);
    }

    [Fact]
    public void DisposeStopsEveryCoreWorker()
    {
        var observer = new RecordingObserver();
        var pool = new MapShardWorkerPoolCore(
            new MapShardWorkerPoolCoreOptions(3, 8, TimeSpan.FromSeconds(2)),
            observer);
        Assert.True(SpinWait.SpinUntil(() => pool.LiveWorkerCount == 3, TimeSpan.FromSeconds(2)));

        pool.Dispose();

        Assert.Equal(0, pool.LiveWorkerCount);
        Assert.Equal(3, observer.Started);
        Assert.Equal(3, observer.Stopped);
    }

    private static void Enter(
        MapShardTickContext context,
        CountdownEvent entered,
        ManualResetEventSlim release,
        ConcurrentDictionary<string, int> workers)
    {
        workers[context.ShardId] = context.WorkerIndex;
        entered.Signal();
        Assert.True(release.Wait(TimeSpan.FromSeconds(2)));
    }

    private readonly record struct CoreWorkItem(
        object ShardIdentity,
        string ShardId,
        Action<MapShardTickContext> Execute) : IMapShardCoreWorkItem;

    private sealed class RecordingObserver : IMapShardWorkerPoolObserver
    {
        public int Assigned;
        public int Completed;
        public int Started;
        public int Stopped;

        public void WorkRejected(string shardId) { }
        public void WorkQueued(int queueDepth) { }
        public void TickTimedOut() { }
        public void TickCompleted(int workItemCount, TimeSpan duration) { }
        public void WorkerStopTimedOut(int workerIndex) { }
        public void ShardAssigned(int workerIndex, string shardId) => Interlocked.Increment(ref Assigned);
        public void WorkerStarted(int workerIndex) => Interlocked.Increment(ref Started);
        public void QueueDepthChanged(int queueDepth) { }
        public void WorkCompleted(string shardId, int workerIndex, TimeSpan duration) => Interlocked.Increment(ref Completed);
        public void WorkerStopped(int workerIndex) => Interlocked.Increment(ref Stopped);
    }
}
