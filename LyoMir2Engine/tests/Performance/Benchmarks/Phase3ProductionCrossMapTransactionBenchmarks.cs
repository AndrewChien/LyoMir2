using System.Reflection;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr;
using GameSvr.Simulation;
using SystemModule;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3ProductionCrossMapTransactionBenchmarks
{
    private MapShardWorkerPool _pool = null!;
    private ProductionCrossMapTransferService _service = null!;
    private Envirnoment _legacyA = null!;
    private Envirnoment _legacyB = null!;
    private AnimalObject _legacyActor = null!;
    private Envirnoment _transactionA = null!;
    private Envirnoment _transactionB = null!;
    private AnimalObject _transactionActor = null!;
    private long _sourceTick;

    [GlobalSetup]
    public void Setup()
    {
        EnsureBenchmarkConfig();
        _pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(
            2,
            64,
            TimeSpan.FromSeconds(5)));
        _service = new ProductionCrossMapTransferService(_pool);
        _legacyA = CreateEnvironment("BENCH-LEGACY-A");
        _legacyB = CreateEnvironment("BENCH-LEGACY-B");
        _legacyActor = CreateActor(_legacyA);
        AddActor(_legacyA, _legacyActor);
        _transactionA = CreateEnvironment("BENCH-TX-A");
        _transactionB = CreateEnvironment("BENCH-TX-B");
        _transactionActor = CreateActor(_transactionA);
        AddActor(_transactionA, _transactionActor);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _pool.Dispose();
    }

    [Benchmark(Baseline = true)]
    public int LegacyDeleteRouteAdd()
    {
        Envirnoment source = _legacyActor.m_PEnvir;
        Envirnoment target = ReferenceEquals(source, _legacyA) ? _legacyB : _legacyA;
        source.DeleteFromMap(4, 4, CellType.OS_MOVINGOBJECT, _legacyActor);
        _legacyActor.m_PEnvir = target;
        _legacyActor.m_sMapName = target.sMapName;
        _legacyActor.m_sMapFileName = target.m_sMapFileName;
        target.AddToMap(4, 4, CellType.OS_MOVINGOBJECT, _legacyActor);
        return target.MonCount;
    }

    [Benchmark]
    public int FiveStageWorkerTransaction()
    {
        Envirnoment target = ReferenceEquals(_transactionActor.m_PEnvir, _transactionA)
            ? _transactionB
            : _transactionA;
        if (!_service.TryTransfer(
                _transactionActor,
                target,
                4,
                4,
                Interlocked.Increment(ref _sourceTick),
                static () => true))
        {
            throw new InvalidOperationException("基准跨图事务意外回滚。");
        }

        return target.MonCount;
    }

    private static void EnsureBenchmarkConfig()
    {
        foreach (string name in new[]
                 {
                     "Server.conf",
                     "Command.conf",
                     "String.conf",
                     "Exps.conf",
                     "Global.conf"
                 })
        {
            string path = Path.Combine(AppContext.BaseDirectory, name);
            if (!File.Exists(path) || new FileInfo(path).Length == 0)
            {
                File.WriteAllText(path, "[CrossMapBenchmark]\r\nEnabled=1\r\n");
            }
        }
    }

    private static AnimalObject CreateActor(Envirnoment environment) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_sMapFileName = environment.m_sMapFileName,
        m_nCurrX = 4,
        m_nCurrY = 4,
        m_btRaceServer = Grobal2.RC_ANIMAL
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor)
    {
        actor.m_boAddToMaped = false;
        actor.m_boDelFormMaped = true;
        if (!ReferenceEquals(
                actor,
                environment.AddToMap(4, 4, CellType.OS_MOVINGOBJECT, actor)))
        {
            throw new InvalidOperationException("无法初始化基准对象。");
        }
    }

    private static Envirnoment CreateEnvironment(string name)
    {
        const short width = 16;
        const short height = 16;
        var environment = new Envirnoment
        {
            sMapName = name,
            m_sMapFileName = name + ".map",
            nServerIndex = 0,
            wWidth = width,
            wHeight = height
        };
        var layers = new LayeredSpatialCellIndex(width, height);
        var cells = new MapCellinfo[width * height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                int offset = x * height + y;
                cells[offset] = new MapCellinfo();
                cells[offset].BindSpatialIndex(layers, x, y);
            }
        }

        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(environment, cells);
        typeof(Envirnoment).GetProperty(
                nameof(Envirnoment.SpatialLayers),
                BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(environment, layers);
        return environment;
    }
}
