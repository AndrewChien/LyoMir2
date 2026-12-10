using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase4PlayerProjectionHandleBenchmarks : IDisposable
{
    private const int Operations = 1024;
    private DefaultEcsPlayerProjectionWorld _world = null!;
    private EntityId _entity;
    private PlayerProjectionHandle _handle;
    private TBaseObjectEcsHandle _facadeHandle;

    [GlobalSetup]
    public void Setup()
    {
        _world = new DefaultEcsPlayerProjectionWorld(16);
        var update = new PlayerProjectionUpdate(
            1001,
            new TransformComponent { MapId = 1, X = 12, Y = 34, Direction = 5 },
            new PlayerVisibilityComponent { ViewRange = 12, VisibleActors = 8, IsVisibilityActive = 1 },
            new PlayerMovementComponent { DestinationX = 13, DestinationY = 35, WalkSpeed = 600 },
            new PlayerVitalsComponent { Health = 500, MaxHealth = 800, Mana = 200, MaxMana = 300 },
            new PlayerCombatHotComponent { Attack = 0x00280010, Defense = 0x00120009 },
            new PlayerRuntimeFlagsComponent());
        if (!_world.TryUpsert(update, out _entity) ||
            !_world.TryGetHandle(1001, out _handle) ||
            !_world.TryGetFacadeHandle(1001, out _facadeHandle))
        {
            throw new InvalidOperationException("Unable to initialize the player projection benchmark.");
        }
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int EntityIdRead()
    {
        var checksum = 0;
        for (var index = 0; index < Operations; index++)
        {
            if (_world.TryGetSnapshot(_entity, out PlayerProjectionSnapshot snapshot))
            {
                checksum += snapshot.Transform.X;
            }
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int StableHandleRead()
    {
        var checksum = 0;
        for (var index = 0; index < Operations; index++)
        {
            if (_world.TryGetSnapshot(_handle, out PlayerProjectionSnapshot snapshot))
            {
                checksum += snapshot.Transform.X;
            }
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int TBaseObjectFacadeRead()
    {
        var checksum = 0;
        for (var index = 0; index < Operations; index++)
        {
            if (_world.TryGetFacadeSnapshot(_facadeHandle, out TBaseObjectEcsSnapshot snapshot))
            {
                checksum += snapshot.Transform.X;
            }
        }
        return checksum;
    }

    [GlobalCleanup]
    public void Dispose()
    {
        _world?.Dispose();
    }
}
