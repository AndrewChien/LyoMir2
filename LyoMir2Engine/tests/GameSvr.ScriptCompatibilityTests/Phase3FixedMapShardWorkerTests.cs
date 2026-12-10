using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Phase3FixedMapShardWorkerCollection
{
    public const string Name = "Phase3FixedMapShardWorker";
}

[Collection(Phase3FixedMapShardWorkerCollection.Name)]
public sealed class Phase3FixedMapShardWorkerTests
{
    [Fact]
    public void HundredsOfMapsReuseConfiguredWorkersAndAllWorkersStopWithPool()
    {
        var pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            4,
            1_024,
            TimeSpan.FromSeconds(10)));
        try
        {
            Assert.True(SpinWait.SpinUntil(() => pool.LiveWorkerCount == 4, TimeSpan.FromSeconds(2)));
            var threadIds = new ConcurrentDictionary<int, byte>();
            var threadNames = new ConcurrentDictionary<string, byte>(StringComparer.Ordinal);
            Envirnoment[] shardIdentities = Enumerable.Range(0, 512)
                .Select(index => new Envirnoment { sMapName = $"FIXED-{index:D4}" })
                .ToArray();
            MapShardWorkItem[] workItems = shardIdentities
                .Select((identity, index) => new MapShardWorkItem(
                    identity,
                    $"fixed-worker-{index % 4}",
                    _ =>
                    {
                        threadIds.TryAdd(Environment.CurrentManagedThreadId, 0);
                        threadNames.TryAdd(Thread.CurrentThread.Name ?? string.Empty, 0);
                    }))
                .ToArray();

            pool.ExecuteTick(1, workItems);

            Assert.Equal(4, pool.WorkerCount);
            Assert.Equal(4, pool.LiveWorkerCount);
            Assert.Equal(4, threadIds.Count);
            Assert.Equal(4, threadNames.Count);
            Assert.All(threadNames.Keys, name => Assert.StartsWith("MapShardWorker-", name, StringComparison.Ordinal));
            Assert.Equal(512, pool.AssignedShardCount);
        }
        finally
        {
            pool.Dispose();
        }

        Assert.Equal(0, pool.LiveWorkerCount);
    }

    [Fact]
    public void ActiveWorkerMetricBalancesStartsAndStopsWithoutShardCardinality()
    {
        var measurements = new ConcurrentQueue<(long Value, int Worker)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, activeListener) =>
            {
                if (instrument.Meter.Name == GameServerMetrics.MeterName
                    && instrument.Name == "lyomir2.world.shards.workers.active")
                {
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((_, value, tags, _) =>
        {
            int worker = -1;
            foreach (KeyValuePair<string, object?> tag in tags)
            {
                Assert.Equal("worker", tag.Key);
                worker = Assert.IsType<int>(tag.Value);
            }
            measurements.Enqueue((value, worker));
        });
        listener.Start();

        var pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            3,
            16,
            TimeSpan.FromSeconds(2)));
        Assert.True(SpinWait.SpinUntil(() => pool.LiveWorkerCount == 3, TimeSpan.FromSeconds(2)));
        pool.Dispose();

        Assert.Equal(3, measurements.Count(item => item.Value == 1));
        Assert.Equal(3, measurements.Count(item => item.Value == -1));
        Assert.Equal(new[] { 0, 1, 2 }, measurements
            .Where(item => item.Value == 1)
            .Select(item => item.Worker)
            .OrderBy(worker => worker)
            .ToArray());
        Assert.Equal(0, pool.LiveWorkerCount);
    }

    [Fact]
    public void ProductionPoolCreatesThreadsOnlyFromConfiguredWorkerLoop()
    {
        string root = FindRepositoryRoot();
        string core = File.ReadAllText(Path.Combine(root, "src", "GameSvr.Simulation", "MapShardWorkerPoolCore.cs"));
        string host = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "MapShardWorkerPool.cs"));
        string engine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));

        Assert.Contains("public sealed class MapShardWorkerPoolCore", core, StringComparison.Ordinal);
        Assert.Contains("_workers = new Worker[options.WorkerCount]", core, StringComparison.Ordinal);
        Assert.Contains("for (var index = 0; index < _workers.Length; index++)", core, StringComparison.Ordinal);
        Assert.Equal(1, CountOccurrences(core, "new Thread("));
        Assert.Contains("Name = $\"MapShardWorker-{workerIndex}\"", core, StringComparison.Ordinal);
        Assert.Contains("_core.ExecuteTick(sourceTick, workItems)", host, StringComparison.Ordinal);
        Assert.Contains("MapShardWorkItem.ForMap(doorMaps[i], ProcessMapDoorsForMap)", engine, StringComparison.Ordinal);
        Assert.DoesNotContain("new Thread", ExtractMethod(engine, "private void ProcessMapDoor()", "private void ProcessMapDoorsForMap"), StringComparison.Ordinal);
    }

    private static int CountOccurrences(string source, string value)
    {
        int count = 0;
        int offset = 0;
        while ((offset = source.IndexOf(value, offset, StringComparison.Ordinal)) >= 0)
        {
            count++;
            offset += value.Length;
        }
        return count;
    }

    private static string ExtractMethod(string source, string startMarker, string endMarker)
    {
        int start = source.IndexOf(startMarker, StringComparison.Ordinal);
        int end = source.IndexOf(endMarker, start, StringComparison.Ordinal);
        Assert.True(start >= 0 && end > start);
        return source[start..end];
    }

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
