using System.Diagnostics.Metrics;
using System.Reflection;
using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class Phase3MapSimulationThrottleCollection
{
    public const string Name = "Phase3MapSimulationThrottle";
}

[Collection(Phase3MapSimulationThrottleCollection.Name)]
public sealed class Phase3MapSimulationThrottleTests
{
    private static readonly MethodInfo ShouldRunProductionMonster = typeof(UserEngine).GetMethod(
        "ShouldRunMonsterForMapActivity",
        BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Map simulation throttle production entry was not found.");
    private static readonly FieldInfo MapHumanCount = typeof(Envirnoment).GetField(
        "m_nHumCount",
        BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Map human count field was not found.");
    private static readonly FieldInfo MapMonsterCount = typeof(Envirnoment).GetField(
        "m_nMonCount",
        BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Map monster count field was not found.");

    [Fact]
    public void EmptyMapTakesPrecedenceAndOverloadedThresholdIsInclusive()
    {
        var policy = CreatePolicy(overloadedThreshold: 10, emptyCadence: 1_000, overloadedCadence: 500);

        MapSimulationThrottleDecision empty = policy.Decide(0, 100, critical: false);
        MapSimulationThrottleDecision overloaded = policy.Decide(1, 10, critical: false);
        MapSimulationThrottleDecision active = policy.Decide(1, 9, critical: false);

        Assert.Equal(MapSimulationActivity.Empty, empty.Activity);
        Assert.Equal(1_000, empty.MinimumCadenceMilliseconds);
        Assert.Equal(MapSimulationActivity.Overloaded, overloaded.Activity);
        Assert.Equal(500, overloaded.MinimumCadenceMilliseconds);
        Assert.False(active.IsThrottled);
    }

    [Fact]
    public void NonCriticalWorkRunsAtCadenceAcrossTickCountOverflow()
    {
        var policy = CreatePolicy(overloadedThreshold: 10, emptyCadence: 100, overloadedCadence: 50);
        int lastRun = int.MaxValue - 50;

        Assert.False(policy.ShouldRun(0, 1, false, int.MaxValue, ref lastRun, out _));
        Assert.True(policy.ShouldRun(0, 1, false, unchecked(int.MinValue + 49), ref lastRun, out _));
        Assert.False(policy.ShouldRun(0, 1, false, unchecked(int.MinValue + 50), ref lastRun, out _));

        MapSimulationThrottleMetrics metrics = policy.GetMetrics();
        Assert.Equal(2, metrics.EmptyMapDeferrals);
        Assert.Equal(1, metrics.EmptyMapRuns);
    }

    [Fact]
    public void CriticalCombatAndLifecycleWorkAlwaysBypassesThrottle()
    {
        var policy = CreatePolicy(overloadedThreshold: 1, emptyCadence: 1_000, overloadedCadence: 500);
        int lastRun = 123;

        Assert.True(policy.ShouldRun(0, 100, true, 124, ref lastRun, out var empty));
        Assert.True(policy.ShouldRun(1, 100, true, 125, ref lastRun, out var overloaded));

        Assert.True(empty.CriticalBypass);
        Assert.True(overloaded.CriticalBypass);
        Assert.Equal(123, lastRun);
        Assert.Equal(2, policy.GetMetrics().CriticalBypasses);
    }

    [Fact]
    public void DisabledPolicyRestoresEveryTickBehavior()
    {
        var policy = new MapSimulationThrottlePolicy(new MapSimulationThrottleOptions(
            false,
            1,
            1_000,
            500));
        int lastRun = int.MinValue;

        Assert.True(policy.ShouldRun(0, 100, false, 1, ref lastRun, out var decision));
        Assert.False(decision.IsThrottled);
        Assert.Equal(int.MinValue, lastRun);
        Assert.Equal(default, policy.GetMetrics());
    }

    [Fact]
    public void EnvironmentConfigurationIsBoundedAndEnabledByDefault()
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [MapSimulationThrottleOptions.OverloadedMonsterThresholdEnvironmentVariable] = "2048",
            [MapSimulationThrottleOptions.EmptyMapCadenceEnvironmentVariable] = "2500",
            [MapSimulationThrottleOptions.OverloadedMapCadenceEnvironmentVariable] = "750"
        };
        MapSimulationThrottleOptions configured = MapSimulationThrottleOptions.FromEnvironment(
            name => values.GetValueOrDefault(name));

        Assert.True(configured.Enabled);
        Assert.Equal(2_048, configured.OverloadedMonsterThreshold);
        Assert.Equal(2_500, configured.EmptyMapCadenceMilliseconds);
        Assert.Equal(750, configured.OverloadedMapCadenceMilliseconds);

        values[MapSimulationThrottleOptions.EnabledEnvironmentVariable] = "disabled";
        values[MapSimulationThrottleOptions.EmptyMapCadenceEnvironmentVariable] = "1";
        MapSimulationThrottleOptions disabled = MapSimulationThrottleOptions.FromEnvironment(
            name => values.GetValueOrDefault(name));
        Assert.False(disabled.Enabled);
        Assert.Equal(1_000, disabled.EmptyMapCadenceMilliseconds);
    }

    [Fact]
    public void ProductionEntryDefersIdleEmptyMapMonsterButNotTargetedMonster()
    {
        WithEnvironment(() =>
        {
            var engine = new UserEngine();
            var map = new Envirnoment { sMapName = "EMPTY-THROTTLE" };
            var monster = new AnimalObject { m_PEnvir = map };

            Assert.True(ShouldRun(engine, monster, 1_000));
            Assert.False(ShouldRun(engine, monster, 1_500));
            Assert.True(ShouldRun(engine, monster, 2_000));

            monster.m_TargetCret = new AnimalObject();
            Assert.True(ShouldRun(engine, monster, 2_001));
            MapSimulationThrottleMetrics metrics = engine.MapSimulationThrottleMetrics;
            Assert.Equal(1, metrics.EmptyMapDeferrals);
            Assert.Equal(2, metrics.EmptyMapRuns);
            Assert.Equal(1, metrics.CriticalBypasses);
        });
    }

    [Fact]
    public void ProductionEntryUsesOverloadedMapCadence()
    {
        WithEnvironment(() =>
        {
            var engine = new UserEngine();
            var map = new Envirnoment { sMapName = "OVERLOADED-THROTTLE" };
            MapHumanCount.SetValue(map, 1);
            MapMonsterCount.SetValue(map, 2);
            var monster = new AnimalObject { m_PEnvir = map };

            Assert.True(ShouldRun(engine, monster, 1_000));
            Assert.False(ShouldRun(engine, monster, 1_499));
            Assert.True(ShouldRun(engine, monster, 1_500));

            MapSimulationThrottleMetrics metrics = engine.MapSimulationThrottleMetrics;
            Assert.Equal(1, metrics.OverloadedMapDeferrals);
            Assert.Equal(2, metrics.OverloadedMapRuns);
        });
    }

    [Fact]
    public void TenSecondsOfTwentyMillisecondTicksReduceOnlyNonCriticalExecutions()
    {
        var policy = CreatePolicy(overloadedThreshold: 10, emptyCadence: 1_000, overloadedCadence: 500);
        int emptyLastRun = int.MinValue;
        int overloadedLastRun = int.MinValue;
        int criticalLastRun = int.MinValue;
        int emptyRuns = 0;
        int overloadedRuns = 0;
        int criticalRuns = 0;

        for (int tick = 20; tick <= 10_000; tick += 20)
        {
            if (policy.ShouldRun(0, 100, false, tick, ref emptyLastRun, out _)) emptyRuns++;
            if (policy.ShouldRun(1, 100, false, tick, ref overloadedLastRun, out _)) overloadedRuns++;
            if (policy.ShouldRun(0, 100, true, tick, ref criticalLastRun, out _)) criticalRuns++;
        }

        Assert.Equal(10, emptyRuns);
        Assert.Equal(20, overloadedRuns);
        Assert.Equal(500, criticalRuns);
    }

    [Fact]
    public void MetricsUseOnlyBoundedActivityTags()
    {
        var observed = new List<(string Name, string State)>();
        using var listener = new MeterListener
        {
            InstrumentPublished = (instrument, activeListener) =>
            {
                if (instrument.Meter.Name == GameServerMetrics.MeterName
                    && instrument.Name.StartsWith("lyomir2.world.maps.throttle.", StringComparison.Ordinal))
                {
                    activeListener.EnableMeasurementEvents(instrument);
                }
            }
        };
        listener.SetMeasurementEventCallback<long>((instrument, _, tags, _) =>
        {
            Assert.Equal(1, tags.Length);
            Assert.Equal("state", tags[0].Key);
            observed.Add((instrument.Name, Assert.IsType<string>(tags[0].Value)));
        });
        listener.Start();

        GameServerMetrics.MapSimulationThrottleObserved(MapSimulationActivity.Empty, ran: false);
        GameServerMetrics.MapSimulationThrottleObserved(MapSimulationActivity.Overloaded, ran: true);
        GameServerMetrics.MapSimulationCriticalBypassed(MapSimulationActivity.Empty);

        Assert.Equal(3, observed.Count);
        Assert.All(observed, item => Assert.Contains(item.State, new[] { "empty", "overloaded" }));
    }

    [Fact]
    public void SteadyStatePolicyChecksDoNotAllocate()
    {
        var policy = CreatePolicy(overloadedThreshold: 10, emptyCadence: 1_000, overloadedCadence: 500);
        int lastRun = 1;
        for (int index = 0; index < 1_000; index++)
        {
            policy.ShouldRun(0, 100, false, index + 2, ref lastRun, out _);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 100_000; index++)
        {
            policy.ShouldRun(0, 100, false, index + 2_000, ref lastRun, out _);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    [Fact]
    public void BothLegacyAndScheduledMonsterPathsUseTheSharedPolicy()
    {
        string root = FindRepositoryRoot();
        string legacy = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string scheduler = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.MonsterAiScheduler.cs"));
        string metrics = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Diagnostics", "GameServerMetrics.cs"));

        Assert.Contains("ShouldRunMonsterForMapActivity(Monster, dwCurrentTick)", legacy, StringComparison.Ordinal);
        Assert.Contains("GetMinimumMonsterAiCadenceForMap(monster)", scheduler, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_MAP_SIMULATION_THROTTLE", File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Simulation", "MapSimulationThrottlePolicy.cs")), StringComparison.Ordinal);
        Assert.DoesNotContain("new KeyValuePair<string, object>(\"map\"", metrics, StringComparison.Ordinal);
    }

    private static MapSimulationThrottlePolicy CreatePolicy(
        int overloadedThreshold,
        int emptyCadence,
        int overloadedCadence) => new(new MapSimulationThrottleOptions(
            true,
            overloadedThreshold,
            emptyCadence,
            overloadedCadence));

    private static bool ShouldRun(UserEngine engine, AnimalObject monster, int currentTick)
    {
        return (bool)(ShouldRunProductionMonster.Invoke(engine, new object[] { monster, currentTick }) ?? false);
    }

    private static void WithEnvironment(Action action)
    {
        string enabledName = MapSimulationThrottleOptions.EnabledEnvironmentVariable;
        string emptyName = MapSimulationThrottleOptions.EmptyMapCadenceEnvironmentVariable;
        string thresholdName = MapSimulationThrottleOptions.OverloadedMonsterThresholdEnvironmentVariable;
        string overloadedName = MapSimulationThrottleOptions.OverloadedMapCadenceEnvironmentVariable;
        string? previousEnabled = Environment.GetEnvironmentVariable(enabledName);
        string? previousEmpty = Environment.GetEnvironmentVariable(emptyName);
        string? previousThreshold = Environment.GetEnvironmentVariable(thresholdName);
        string? previousOverloaded = Environment.GetEnvironmentVariable(overloadedName);
        try
        {
            Environment.SetEnvironmentVariable(enabledName, "true");
            Environment.SetEnvironmentVariable(emptyName, "1000");
            Environment.SetEnvironmentVariable(thresholdName, "2");
            Environment.SetEnvironmentVariable(overloadedName, "500");
            action();
        }
        finally
        {
            Environment.SetEnvironmentVariable(enabledName, previousEnabled);
            Environment.SetEnvironmentVariable(emptyName, previousEmpty);
            Environment.SetEnvironmentVariable(thresholdName, previousThreshold);
            Environment.SetEnvironmentVariable(overloadedName, previousOverloaded);
        }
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
