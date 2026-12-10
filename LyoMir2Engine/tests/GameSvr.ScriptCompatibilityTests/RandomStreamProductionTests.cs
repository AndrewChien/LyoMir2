using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RandomStreamProductionTests : IDisposable
{
    private readonly RandomNumber _random = RandomNumber.GetInstance();

    public void Dispose()
    {
        RandomStreamRuntime.Configure(new RandomStreamOptions(
            RandomStreamRolloutMode.Disabled,
            RandomStreamOptions.DefaultRootSeed,
            RandomStreamOptions.DefaultCapacity));
    }

    [Fact]
    public void MapShardWorkerAutomaticallySelectsStableShardStream()
    {
        ConfigureAuthority(20260712UL);
        int[] first = ExecuteShardSequence("worker-map");

        ConfigureAuthority(20260712UL);
        int[] second = ExecuteShardSequence("worker-map");

        ConfigureAuthority(20260712UL);
        int[] other = ExecuteShardSequence("other-map");

        Assert.Equal(first, second);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void ExistingM2ShareFacadeUsesAuthorityStreamInsideScope()
    {
        RandomNumber? previous = M2Share.RandomNumber;
        try
        {
            M2Share.RandomNumber = _random;
            ConfigureAuthority(7654321UL);
            int[] first;
            using (RandomStreamContext.Enter("facade-map", RandomStreamSystem.Combat))
            {
                first = DrawFromFacade(12);
            }

            ConfigureAuthority(7654321UL);
            int[] second;
            using (RandomStreamContext.Enter("facade-map", RandomStreamSystem.Combat))
            {
                second = DrawFromFacade(12);
            }

            Assert.Equal(first, second);
            Assert.Equal(12, RandomStreamRuntime.GetMetrics().Draws);
        }
        finally
        {
            M2Share.RandomNumber = previous;
        }
    }

    [Fact]
    public void MapAndCombatScopesRemainIndependentInProductionFacade()
    {
        RandomNumber? previous = M2Share.RandomNumber;
        try
        {
            M2Share.RandomNumber = _random;
            ConfigureAuthority(8080UL);
            int[] world;
            int[] combat;
            using (RandomStreamContext.Enter("scope-map", RandomStreamSystem.World))
            {
                world = DrawFromFacade(8);
                using (RandomStreamContext.EnterSystem(RandomStreamSystem.Combat))
                {
                    combat = DrawFromFacade(8);
                }
            }

            ConfigureAuthority(8080UL);
            using (RandomStreamContext.Enter("scope-map", RandomStreamSystem.Combat))
            {
                Assert.Equal(combat, DrawFromFacade(8));
            }
            using (RandomStreamContext.Enter("scope-map", RandomStreamSystem.World))
            {
                Assert.Equal(world, DrawFromFacade(8));
            }
        }
        finally
        {
            M2Share.RandomNumber = previous;
        }
    }

    private int[] ExecuteShardSequence(string shardId)
    {
        var values = new int[10];
        using var pool = new MapShardWorkerPool(new MapShardWorkerPoolOptions(1, 8, TimeSpan.FromSeconds(2)));
        var identity = new object();
        var work = new[]
        {
            new MapShardWorkItem(identity, shardId, _ =>
            {
                for (int index = 0; index < values.Length; index++)
                {
                    values[index] = _random.Random(1_000_000);
                }
            })
        };
        pool.ExecuteTick(1, work);
        return values;
    }

    private static int[] DrawFromFacade(int count)
    {
        var values = new int[count];
        for (int index = 0; index < count; index++)
        {
            values[index] = M2Share.RandomNumber.Random(1_000_000);
        }
        return values;
    }

    private static void ConfigureAuthority(ulong seed)
    {
        RandomStreamRuntime.Configure(new RandomStreamOptions(RandomStreamRolloutMode.Authority, seed, 64));
    }
}
