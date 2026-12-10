using SystemModule;

namespace GameSvr.Simulation.Tests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class RandomStreamCollection
{
    public const string Name = "ReplayableRandomStream";
}

[Collection(RandomStreamCollection.Name)]
public sealed class ReplayableRandomStreamTests : IDisposable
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
    public void AuthorityProducesStableGoldenVector()
    {
        ConfigureAuthority(123456789UL);
        int[] actual = new int[8];
        using (RandomStreamContext.Enter("map-a", RandomStreamSystem.Combat))
        {
            for (int index = 0; index < actual.Length; index++)
            {
                actual[index] = _random.Random(1000);
            }
        }

        Assert.Equal(new[] { 686, 973, 403, 165, 122, 607, 315, 596 }, actual);
    }

    [Fact]
    public void ShardAndSystemStreamsDoNotPerturbEachOther()
    {
        ConfigureAuthority(42UL);
        int[] mapAFirst = Draw("map-a", RandomStreamSystem.Combat, 6);
        int[] mapBFirst = Draw("map-b", RandomStreamSystem.Combat, 6);
        int[] lootFirst = Draw("map-a", RandomStreamSystem.Loot, 6);

        ConfigureAuthority(42UL);
        int[] lootSecond = Draw("map-a", RandomStreamSystem.Loot, 6);
        int[] mapBSecond = Draw("map-b", RandomStreamSystem.Combat, 6);
        int[] mapASecond = Draw("map-a", RandomStreamSystem.Combat, 6);

        Assert.Equal(mapAFirst, mapASecond);
        Assert.Equal(mapBFirst, mapBSecond);
        Assert.Equal(lootFirst, lootSecond);
        Assert.NotEqual(mapAFirst, mapBFirst);
        Assert.NotEqual(mapAFirst, lootFirst);
    }

    [Fact]
    public void SnapshotRestoreReplaysSubsequentDraws()
    {
        ConfigureAuthority(777UL);
        using (RandomStreamContext.Enter("replay-map", RandomStreamSystem.Ai))
        {
            _random.Random(100);
            Assert.True(RandomStreamRuntime.TryCaptureCurrent(out RandomStreamSnapshot snapshot));
            int[] first = DrawCurrent(12);
            Assert.True(RandomStreamRuntime.TryRestoreCurrent(in snapshot));
            int[] replay = DrawCurrent(12);
            Assert.Equal(first, replay);
        }
        Assert.Equal(1, RandomStreamRuntime.GetMetrics().ReplayRestores);
    }

    [Fact]
    public void NestedScopeRestoresOuterStream()
    {
        ConfigureAuthority(9988UL);
        int first;
        int second;
        using (RandomStreamContext.Enter("map-nested", RandomStreamSystem.World))
        {
            first = _random.Random(100000);
            using (RandomStreamContext.Enter("map-nested", RandomStreamSystem.Script))
            {
                _random.Random(100000);
                _random.Random(100000);
            }
            second = _random.Random(100000);
        }

        ConfigureAuthority(9988UL);
        using (RandomStreamContext.Enter("map-nested", RandomStreamSystem.World))
        {
            Assert.Equal(first, _random.Random(100000));
            Assert.Equal(second, _random.Random(100000));
        }
    }

    [Fact]
    public void RegistryCapacityIsBoundedAndFallsBackSafely()
    {
        RandomStreamRuntime.Configure(new RandomStreamOptions(RandomStreamRolloutMode.Authority, 123UL, 16));
        for (int index = 0; index < 17; index++)
        {
            using (RandomStreamContext.Enter("capacity-" + index, RandomStreamSystem.World))
            {
                int value = _random.Random(10);
                Assert.InRange(value, 0, 9);
            }
        }

        RandomStreamMetricsSnapshot metrics = RandomStreamRuntime.GetMetrics();
        Assert.Equal(16, metrics.ActiveStreams);
        Assert.Equal(1, metrics.StreamRejections);
        Assert.Equal(1, metrics.LegacyFallbacks);
    }

    [Fact]
    public void CrossThreadUseOfSameStreamIsRejectedWithoutRacingState()
    {
        ConfigureAuthority(321UL);
        using (RandomStreamContext.Enter("single-writer", RandomStreamSystem.World))
        {
            _random.Random(100);
        }

        int workerValue = -1;
        var worker = new Thread(() =>
        {
            using (RandomStreamContext.Enter("single-writer", RandomStreamSystem.World))
            {
                workerValue = _random.Random(100);
            }
        });
        worker.Start();
        worker.Join();

        Assert.InRange(workerValue, 0, 99);
        RandomStreamMetricsSnapshot metrics = RandomStreamRuntime.GetMetrics();
        Assert.Equal(1, metrics.CrossThreadRejections);
        Assert.Equal(1, metrics.LegacyFallbacks);
    }

    [Fact]
    public void ShadowObservesWithoutBecomingAuthority()
    {
        RandomStreamRuntime.Configure(new RandomStreamOptions(RandomStreamRolloutMode.Shadow, 654UL, 16));
        using (RandomStreamContext.Enter("shadow-map", RandomStreamSystem.Combat))
        {
            for (int index = 0; index < 20; index++)
            {
                Assert.InRange(_random.Random(7), 0, 6);
            }
        }

        RandomStreamMetricsSnapshot metrics = RandomStreamRuntime.GetMetrics();
        Assert.Equal(20, metrics.ShadowChecks);
        Assert.Equal(0, metrics.ShadowMismatches);
        Assert.Equal(20, metrics.Draws);
    }

    [Fact]
    public void CompatibilityBoundsMatchExistingFacadeContract()
    {
        ConfigureAuthority(111UL);
        using (RandomStreamContext.EnterGlobal(RandomStreamSystem.Utility))
        {
            Assert.Equal(0, _random.Random(0));
            Assert.Equal(5, _random.Random(5, 5));
            Assert.Equal(int.MinValue, _random.GetRandomNumber(int.MinValue, int.MinValue));
            Assert.Throws<ArgumentOutOfRangeException>(() => _random.Random(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => _random.Random(2, 1));
            for (int index = 0; index < 100; index++)
            {
                Assert.InRange(_random.GetRandomNumber(-3, 3), -3, 3);
            }
        }
    }

    [Fact]
    public void AuthoritySteadyStateDrawsAllocateNothingOnCurrentThread()
    {
        ConfigureAuthority(999UL);
        using (RandomStreamContext.Enter("allocation-map", RandomStreamSystem.Ai))
        {
            for (int index = 0; index < 32; index++)
            {
                _random.Random(1000);
            }
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int index = 0; index < 1000; index++)
            {
                _random.Random(1000);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();
            Assert.Equal(0, after - before);
        }
    }

    [Fact]
    public void StableHashIsIndependentOfRuntimeStringHashing()
    {
        Assert.Equal(0x09F2F708B504812DUL, RandomStreamContext.StableHash("map-a"));
        Assert.Equal(RandomStreamContext.StableHash("地图-一"), RandomStreamContext.StableHash("地图-一"));
        Assert.NotEqual(RandomStreamContext.StableHash("map-a"), RandomStreamContext.StableHash("map-b"));
    }

    [Fact]
    public void EnterSystemKeepsCurrentShardIdentity()
    {
        ConfigureAuthority(8181UL);
        int nested;
        using (RandomStreamContext.Enter("scope-map", RandomStreamSystem.World))
        {
            using (RandomStreamContext.EnterSystem(RandomStreamSystem.Combat))
            {
                nested = _random.Random(100000);
            }
        }

        ConfigureAuthority(8181UL);
        using (RandomStreamContext.Enter("scope-map", RandomStreamSystem.Combat))
        {
            Assert.Equal(nested, _random.Random(100000));
        }
    }

    [Fact]
    public void EnvironmentOptionsAreBoundedAndInvalidSeedKeepsDefault()
    {
        string? oldMode = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_STREAM_MODE");
        string? oldSeed = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_ROOT_SEED");
        string? oldCapacity = Environment.GetEnvironmentVariable("LYOMIR_RANDOM_MAX_STREAMS");
        try
        {
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_STREAM_MODE", "Authority");
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_ROOT_SEED", "not-a-seed");
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_MAX_STREAMS", "999999");
            RandomStreamOptions invalid = RandomStreamOptions.FromEnvironment();
            Assert.Equal(RandomStreamRolloutMode.Authority, invalid.Mode);
            Assert.Equal(RandomStreamOptions.DefaultRootSeed, invalid.RootSeed);
            Assert.Equal(RandomStreamOptions.DefaultCapacity, invalid.Capacity);

            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_ROOT_SEED", "0x1234ABCD");
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_MAX_STREAMS", "17");
            RandomStreamOptions valid = RandomStreamOptions.FromEnvironment();
            Assert.Equal(0x1234ABCDUL, valid.RootSeed);
            Assert.Equal(32, valid.Capacity);
        }
        finally
        {
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_STREAM_MODE", oldMode);
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_ROOT_SEED", oldSeed);
            Environment.SetEnvironmentVariable("LYOMIR_RANDOM_MAX_STREAMS", oldCapacity);
        }
    }

    private void ConfigureAuthority(ulong seed)
    {
        RandomStreamRuntime.Configure(new RandomStreamOptions(RandomStreamRolloutMode.Authority, seed, 64));
    }

    private int[] Draw(string shard, RandomStreamSystem system, int count)
    {
        using (RandomStreamContext.Enter(shard, system))
        {
            return DrawCurrent(count);
        }
    }

    private int[] DrawCurrent(int count)
    {
        var values = new int[count];
        for (int index = 0; index < count; index++)
        {
            values[index] = _random.Random(1_000_000);
        }
        return values;
    }
}
