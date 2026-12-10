using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class TargetMapShardProductionBenchmarks
{
    private const int MapCount = 4;
    private const int ActorsPerMap = 8_192;
    private const int WorkIterations = 128;
    private readonly Envirnoment[] _maps = new Envirnoment[MapCount];
    private readonly BenchmarkActor[][] _actors = new BenchmarkActor[MapCount][];
    private readonly long[] _mapChecksums = new long[MapCount];
    private MapShardWorkerPool _pool = null!;
    private MapShardWorkItem[] _workItems = null!;
    private long _sourceTick;

    [GlobalSetup]
    public void Setup()
    {
        _pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            MapCount,
            64,
            TimeSpan.FromSeconds(10)));
        _workItems = new MapShardWorkItem[MapCount];
        for (int mapIndex = 0; mapIndex < MapCount; mapIndex++)
        {
            var map = new Envirnoment { sMapName = $"TARGET-BENCH-{mapIndex}" };
            _maps[mapIndex] = map;
            var actors = new BenchmarkActor[ActorsPerMap];
            for (int actorIndex = 0; actorIndex < actors.Length; actorIndex++)
            {
                actors[actorIndex] = new BenchmarkActor(
                    unchecked((mapIndex + 1) * 1_000_003 + actorIndex),
                    WorkIterations)
                {
                    m_PEnvir = map,
                    m_sMapName = map.sMapName
                };
            }
            _actors[mapIndex] = actors;
            int capturedMapIndex = mapIndex;
            _workItems[mapIndex] = MapShardWorkItem.ForMap(
                map,
                _ => _mapChecksums[capturedMapIndex] = RunMap(capturedMapIndex));
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _pool.Dispose();
    }

    [Benchmark(Baseline = true)]
    public long LegacySerialFourMapActors()
    {
        long checksum = 0;
        for (int mapIndex = 0; mapIndex < MapCount; mapIndex++)
        {
            checksum = unchecked(checksum + RunMap(mapIndex));
        }
        return checksum;
    }

    [Benchmark]
    public long AuthorityFourWorkersFourMapActors()
    {
        _pool.ExecuteTick(Interlocked.Increment(ref _sourceTick), _workItems);
        long checksum = 0;
        for (int mapIndex = 0; mapIndex < _mapChecksums.Length; mapIndex++)
        {
            checksum = unchecked(checksum + _mapChecksums[mapIndex]);
        }
        return checksum;
    }

    private long RunMap(int mapIndex)
    {
        BenchmarkActor[] actors = _actors[mapIndex];
        long checksum = 0;
        for (int actorIndex = 0; actorIndex < actors.Length; actorIndex++)
        {
            actors[actorIndex].Run();
            checksum = unchecked(checksum + actors[actorIndex].State);
        }
        return checksum;
    }

    private sealed class BenchmarkActor : AnimalObject
    {
        private readonly int _workIterations;

        public BenchmarkActor(int state, int workIterations)
        {
            State = state;
            _workIterations = workIterations;
        }

        public int State { get; private set; }

        public override void Run()
        {
            int value = State;
            for (int iteration = 0; iteration < _workIterations; iteration++)
            {
                value = unchecked((value * 1_664_525) + 1_013_904_223);
                value ^= value >>> 13;
            }
            State = value;
        }
    }
}
