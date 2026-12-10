using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CombatDomainEventProductionTests
{
    [Fact]
    public void AuthorityBuffersDeathBeforeFixedStageConsumersAndKeepsSynchronousContract()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatDomainEventRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-events-authority");
        AnimalObject target = CreateActor(environment, 2, 2);
        AddActor(environment, target);

        target.Die();

        Assert.True(target.m_boDeath);
        Assert.True(target.m_dwDeathTick > 0);
        Assert.Equal(1, host.CombatDomainMetrics.Submitted);
        Assert.Equal(1, host.CombatDomainMetrics.Processed);
        Assert.Equal(BoundedCombatDomainEventBuffer.StageCount, host.CombatDomainMetrics.StagesProcessed);
        Assert.Equal(1, host.CombatDomainMetrics.AuthorityApplied);
        Assert.Equal(0, host.CombatDomainMetrics.LegacyFallbacks);
    }

    [Fact]
    public void ShadowConsumesObservationStagesWithoutReplayingDeathSideEffects()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatDomainEventRolloutMode.Shadow);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-events-shadow");
        AnimalObject target = CreateActor(environment, 2, 2);
        AddActor(environment, target);

        target.Die();

        Assert.True(target.m_boDeath);
        Assert.Equal(1, host.CombatDomainMetrics.ShadowChecks);
        Assert.Equal(0, host.CombatDomainMetrics.ShadowMismatches);
        Assert.Equal(BoundedCombatDomainEventBuffer.StageCount, host.CombatDomainMetrics.StagesProcessed);
        Assert.Equal(0, host.CombatDomainMetrics.AuthorityApplied);
    }

    [Fact]
    public void UntrackedAuthorityDeathFallsBackToCompleteLegacyPath()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatDomainEventRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-events-fallback");
        AnimalObject target = CreateActor(environment, 2, 2);

        target.Die();

        Assert.True(target.m_boDeath);
        Assert.Equal(1, host.CombatDomainMetrics.LegacyFallbacks);
        Assert.Equal(0, host.CombatDomainMetrics.Submitted);
    }

    [Fact]
    public void CapacityFailureOccursBeforeStateAndRunsCurrentDeathOnceThroughLegacy()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatDomainEventRolloutMode.Authority, capacity: 1);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-events-capacity");
        AnimalObject reserved = CreateActor(environment, 1, 1);
        AnimalObject target = CreateActor(environment, 2, 2);
        AddActor(environment, reserved);
        AddActor(environment, target);
        Assert.True(host.EnqueueCombatDomainDeathForTests(reserved));

        target.Die();

        Assert.True(target.m_boDeath);
        Assert.Equal(1, host.CombatDomainMetrics.CapacityRejections);
        Assert.Equal(1, host.CombatDomainMetrics.LegacyFallbacks);
        Assert.Equal(0, host.CombatDomainMetrics.AuthorityApplied);
    }

    [Fact]
    public void QueuedDeathRejectsDestroyedGenerationBeforeAnyStage()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatDomainEventRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-events-generation");
        AnimalObject target = CreateActor(environment, 2, 2);
        AnimalObject observer = CreateActor(environment, 3, 2);
        AddActor(environment, target);
        AddActor(environment, observer);
        Assert.True(host.EnqueueCombatDomainDeathForTests(target));

        Assert.Equal(1, environment.DeleteFromMap(2, 2, CellType.OS_MOVINGOBJECT, target));
        host.CompareLegacy(observer, includeItems: false, includeEvents: false, excludeDeath: false);
        AnimalObject replacement = CreateActor(environment, 2, 2);
        AddActor(environment, replacement);
        host.DrainCombatDomainEventBoundary();

        Assert.False(replacement.m_boDeath);
        Assert.Equal(1, host.CombatDomainMetrics.GenerationRejections);
        Assert.Equal(0, host.CombatDomainMetrics.StagesProcessed);
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        string[] names =
        {
            "LYOMIR_COMBAT_EVENTS_MODE",
            "LYOMIR_COMBAT_EVENTS_CAPACITY",
            "LYOMIR_COMBAT_EVENTS_MAX_DRAIN"
        };
        string?[] previous = names.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            Environment.SetEnvironmentVariable(names[0], "authority");
            Environment.SetEnvironmentVariable(names[1], "128");
            Environment.SetEnvironmentVariable(names[2], "256");
            CombatDomainEventOptions options = CombatDomainEventOptions.FromEnvironment();
            Assert.Equal(CombatDomainEventRolloutMode.Authority, options.Mode);
            Assert.Equal(128, options.Capacity);
            Assert.Equal(256, options.MaxEventsPerDrain);

            Environment.SetEnvironmentVariable(names[1], "1");
            Environment.SetEnvironmentVariable(names[2], "9999999");
            options = CombatDomainEventOptions.FromEnvironment();
            Assert.Equal(2_048, options.Capacity);
            Assert.Equal(8_192, options.MaxEventsPerDrain);
        }
        finally
        {
            for (int i = 0; i < names.Length; i++)
            {
                Environment.SetEnvironmentVariable(names[i], previous[i]);
            }
        }
    }

    private static VisibilityGridShadowHost CreateHost(
        CombatDomainEventRolloutMode mode,
        int capacity = 8) =>
        new(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, 32, 8),
            MonsterTargetSearchOptions.Disabled,
            MonsterPathfindingOptions.Disabled,
            CombatPipelineOptions.Disabled,
            AoeSpatialOptions.Disabled,
            new CombatDomainEventOptions(mode, capacity, 64));

    private static void Install(VisibilityGridShadowHost host)
    {
        VisibilityGridBridge.Install(host);
        CombatDomainEventBridge.Install(host);
    }

    private static AnimalObject CreateActor(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_btRaceServer = Grobal2.RC_ANIMAL
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor) =>
        Assert.Same(actor, environment.AddToMap(actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor));

    private static Envirnoment CreateEnvironment(string name)
    {
        const short width = 6;
        const short height = 6;
        var environment = new Envirnoment
        {
            sMapName = name,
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
        typeof(Envirnoment).GetProperty(nameof(Envirnoment.SpatialLayers), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(environment, layers);
        return environment;
    }
}