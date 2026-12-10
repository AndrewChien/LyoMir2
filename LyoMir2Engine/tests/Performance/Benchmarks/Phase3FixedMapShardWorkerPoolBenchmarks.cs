using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3FixedMapShardWorkerPoolBenchmarks
{
    private const int SmallShardCount = 64;
    private const int LargeShardCount = 512;
    private readonly Envirnoment[] _maps = Enumerable.Range(0, LargeShardCount)
        .Select(index => new Envirnoment { sMapName = $"WORKER-BENCH-{index:D4}" })
        .ToArray();
    private MapShardWorkerPool _pool = null!;
    private MapShardWorkItem[] _smallWorkItems = null!;
    private MapShardWorkItem[] _largeWorkItems = null!;
    private long _sourceTick;

    [GlobalSetup]
    public void Setup()
    {
        _pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            4,
            1_024,
            TimeSpan.FromSeconds(10)));
        _smallWorkItems = _maps.Take(SmallShardCount)
            .Select(map => MapShardWorkItem.ForMap(map, static _ => { }))
            .ToArray();
        _largeWorkItems = _maps
            .Select(map => MapShardWorkItem.ForMap(map, static _ => { }))
            .ToArray();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _pool.Dispose();
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = SmallShardCount)]
    public int LegacySequentialDescriptorBoundary()
    {
        int checksum = 0;
        for (int index = 0; index < SmallShardCount; index++)
        {
            checksum += MapShardPartitionPolicy.Describe(_maps[index]).ShardId.Length;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = SmallShardCount)]
    public int FixedFourWorkersDispatch64Shards()
    {
        _pool.ExecuteTick(Interlocked.Increment(ref _sourceTick), _smallWorkItems);
        return _pool.LiveWorkerCount;
    }

    [Benchmark(OperationsPerInvoke = LargeShardCount)]
    public int FixedFourWorkersDispatch512Shards()
    {
        _pool.ExecuteTick(Interlocked.Increment(ref _sourceTick), _largeWorkItems);
        return _pool.LiveWorkerCount;
    }
}