using System.Collections.Concurrent;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MapShardWorkerPoolTests
{
    [Fact]
    public async Task TwoIndependentMapsRunInParallelOnFixedWorkers()
    {
        using var pool = CreatePool(workerCount: 2);
        var mapA = new Envirnoment { sMapName = "POC-A" };
        var mapB = new Envirnoment { sMapName = "POC-B" };
        using var bothStarted = new CountdownEvent(2);
        using var release = new ManualResetEventSlim(false);
        var workers = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);
        var items = new[]
        {
            new MapShardWorkItem(mapA, mapA.sMapName, context =>
            {
                workers[context.ShardId] = context.WorkerIndex;
                bothStarted.Signal();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            }),
            new MapShardWorkItem(mapB, mapB.sMapName, context =>
            {
                workers[context.ShardId] = context.WorkerIndex;
                bothStarted.Signal();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            })
        };

        var tick = Task.Run(() => pool.ExecuteTick(42, items));
        Assert.True(bothStarted.Wait(TimeSpan.FromSeconds(2)), "两张独立地图没有同时进入执行阶段。");
        release.Set();
        await tick;

        Assert.Equal(2, workers.Count);
        Assert.NotEqual(workers[mapA.sMapName], workers[mapB.sMapName]);
        Assert.Equal(2, pool.WorkerCount);
    }

    [Fact]
    public async Task SameMapNeverHasMoreThanOneWriterAcrossConcurrentTicks()
    {
        using var pool = CreatePool(workerCount: 3, queueCapacity: 128);
        var map = new Envirnoment { sMapName = "SINGLE-WRITER" };
        var activeWriters = 0;
        var maximumWriters = 0;
        var executions = 0;

        var callers = Enumerable.Range(0, 8)
            .Select(caller => Task.Factory.StartNew(() =>
            {
                for (var offset = 0; offset < 8; offset++)
                {
                    var tick = caller * 8 + offset + 1;
                    pool.ExecuteTick(tick, new[]
                    {
                        new MapShardWorkItem(map, map.sMapName, _ =>
                        {
                            var current = Interlocked.Increment(ref activeWriters);
                            UpdateMaximum(ref maximumWriters, current);
                            Thread.SpinWait(10_000);
                            Interlocked.Increment(ref executions);
                            Interlocked.Decrement(ref activeWriters);
                        })
                    });
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default))
            .ToArray();

        await Task.WhenAll(callers);

        Assert.Equal(64, executions);
        Assert.Equal(1, maximumWriters);
        Assert.Equal(1, pool.AssignedShardCount);
    }

    [Fact]
    public void DuplicateMapWorkInSameTickIsRejectedBeforeQueueing()
    {
        using var pool = CreatePool(workerCount: 2);
        var map = new Envirnoment { sMapName = "DUPLICATE" };
        var item = new MapShardWorkItem(map, map.sMapName, _ => { });

        var exception = Assert.Throws<ArgumentException>(() => pool.ExecuteTick(7, new[] { item, item }));

        Assert.Contains("同一 Tick", exception.Message, StringComparison.Ordinal);
        Assert.Equal(0, pool.AssignedShardCount);
    }

    [Fact]
    public void ManyMapsUseOnlyConfiguredFixedWorkerCount()
    {
        using var pool = CreatePool(workerCount: 4);
        var workers = new ConcurrentDictionary<int, byte>();
        var maps = Enumerable.Range(0, 100)
            .Select(index => new Envirnoment { sMapName = $"MAP-{index:D3}" })
            .ToArray();
        var items = maps
            .Select(map => new MapShardWorkItem(map, map.sMapName, context => workers.TryAdd(context.WorkerIndex, 0)))
            .ToArray();

        pool.ExecuteTick(1, items);

        Assert.Equal(4, pool.WorkerCount);
        Assert.Equal(4, workers.Count);
        Assert.Equal(100, pool.AssignedShardCount);
    }

    [Fact]
    public void WorkerFailureIsReportedAndNextTickCanStillRun()
    {
        using var pool = CreatePool(workerCount: 2);
        var failingMap = new Envirnoment { sMapName = "FAIL" };
        var healthyMap = new Envirnoment { sMapName = "HEALTHY" };

        var exception = Assert.Throws<AggregateException>(() => pool.ExecuteTick(1, new[]
        {
            new MapShardWorkItem(failingMap, failingMap.sMapName, _ => throw new InvalidOperationException("boom"))
        }));
        Assert.Contains(exception.InnerExceptions, item => item is InvalidOperationException { Message: "boom" });

        var ran = false;
        pool.ExecuteTick(2, new[]
        {
            new MapShardWorkItem(healthyMap, healthyMap.sMapName, _ => ran = true)
        });
        Assert.True(ran);
    }

    [Fact]
    public async Task FullWorkerQueueRejectsExplicitlyAndDisposeLeavesNoLiveWorker()
    {
        var pool = CreatePool(workerCount: 1, queueCapacity: 1);
        using var firstStarted = new ManualResetEventSlim(false);
        using var releaseFirst = new ManualResetEventSlim(false);
        var firstMap = new Envirnoment { sMapName = "CAPACITY-A" };
        var queuedMap = new Envirnoment { sMapName = "CAPACITY-B" };
        var rejectedMap = new Envirnoment { sMapName = "CAPACITY-C" };
        int queuedExecutions = 0;

        Task first = Task.Run(() => pool.ExecuteTick(1,
        [
            new MapShardWorkItem(firstMap, firstMap.sMapName, _ =>
            {
                firstStarted.Set();
                Assert.True(releaseFirst.Wait(TimeSpan.FromSeconds(5)));
            })
        ]));
        Assert.True(firstStarted.Wait(TimeSpan.FromSeconds(2)));

        Task queued = Task.Run(() => pool.ExecuteTick(2,
        [
            new MapShardWorkItem(queuedMap, queuedMap.sMapName,
                _ => Interlocked.Increment(ref queuedExecutions))
        ]));
        Assert.True(SpinWait.SpinUntil(() => pool.QueueDepth == 1, TimeSpan.FromSeconds(2)));

        AggregateException rejection = Assert.Throws<AggregateException>(() => pool.ExecuteTick(3,
        [
            new MapShardWorkItem(rejectedMap, rejectedMap.sMapName, _ => { })
        ]));
        Assert.Contains(rejection.InnerExceptions,
            exception => exception is InvalidOperationException { Message: var message }
                         && message.Contains("队列已满", StringComparison.Ordinal));

        releaseFirst.Set();
        await Task.WhenAll(first, queued);
        Assert.Equal(1, queuedExecutions);

        pool.Dispose();
        Assert.Equal(0, pool.LiveWorkerCount);
        Assert.Equal(0, pool.QueueDepth);
    }

    private static MapShardWorkerPool CreatePool(int workerCount, int queueCapacity = 256)
    {
        return new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            workerCount,
            queueCapacity,
            TimeSpan.FromSeconds(10)));
    }

    private static void UpdateMaximum(ref int target, int value)
    {
        var observed = Volatile.Read(ref target);
        while (value > observed)
        {
            var previous = Interlocked.CompareExchange(ref target, value, observed);
            if (previous == observed)
            {
                return;
            }

            observed = previous;
        }
    }
}
