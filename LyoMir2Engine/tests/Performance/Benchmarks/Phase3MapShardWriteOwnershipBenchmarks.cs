using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3MapShardWriteOwnershipBenchmarks
{
    private const int LeasesPerInvoke = 64;
    private readonly Envirnoment _map = new() { sMapName = "BENCH-OWNERSHIP" };
    private readonly MapShardTickContext _context = new(42, "map:0:BENCH-OWNERSHIP", 0);

    [GlobalSetup]
    public void Setup()
    {
        _ = MapShardPartitionPolicy.Describe(_map);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = LeasesPerInvoke)]
    public int LegacyDescriptorBoundary()
    {
        int checksum = 0;
        for (int index = 0; index < LeasesPerInvoke; index++)
        {
            checksum += MapShardPartitionPolicy.Describe(_map).ShardId.Length;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = LeasesPerInvoke)]
    public int SingleWriterLeaseBoundary()
    {
        int checksum = 0;
        for (int index = 0; index < LeasesPerInvoke; index++)
        {
            using Envirnoment.MapShardWriteScope scope = _map.EnterMapShardWrite(_context);
            checksum++;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = LeasesPerInvoke)]
    public int SingleWriterLeaseWithSixteenGuards()
    {
        int checksum = 0;
        for (int index = 0; index < LeasesPerInvoke; index++)
        {
            using Envirnoment.MapShardWriteScope scope = _map.EnterMapShardWrite(_context);
            for (int guard = 0; guard < 16; guard++)
            {
                _map.AssertMapShardWriteAccess();
                checksum++;
            }
        }
        return checksum;
    }
}