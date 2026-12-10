using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3MapShardPartitionPolicyBenchmarks
{
    private const int MapsPerInvoke = 64;
    private readonly Envirnoment[] _maps = Enumerable.Range(0, MapsPerInvoke)
        .Select(index => new Envirnoment
        {
            sMapName = $"MAP-{index:D3}",
            nServerIndex = index % 2,
            ShardInstanceId = index % 4 == 0 ? index + 1 : 0,
            wWidth = index == 0 ? (short)1_000 : (short)500,
            wHeight = index == 0 ? (short)800 : (short)500
        })
        .ToArray();
    private readonly MapShardPartitionOptions _options = new(
        512L * 1024L,
        10_000,
        TimeSpan.FromMilliseconds(20),
        128,
        16);

    [GlobalSetup]
    public void Setup()
    {
        foreach (Envirnoment map in _maps)
        {
            _ = MapShardPartitionPolicy.Describe(map);
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = MapsPerInvoke)]
    public int LegacyMapNameIdentity()
    {
        int checksum = 0;
        foreach (Envirnoment map in _maps)
        {
            checksum += map.sMapName.Length;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = MapsPerInvoke)]
    public int CachedMapOrInstanceDescriptor()
    {
        int checksum = 0;
        foreach (Envirnoment map in _maps)
        {
            checksum += MapShardPartitionPolicy.Describe(map).ShardId.Length;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = MapsPerInvoke)]
    public long PartitionAndRegionEvaluation()
    {
        long checksum = 0;
        foreach (Envirnoment map in _maps)
        {
            MapShardPartitionPlan plan = MapShardPartitionPolicy.Evaluate(
                map,
                new MapShardLoadSample(12_000, TimeSpan.FromMilliseconds(25)),
                _options);
            checksum += plan.CellCount + plan.RegionColumns + plan.RegionRows;
        }
        return checksum;
    }
}