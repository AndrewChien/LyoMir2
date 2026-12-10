using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class CombatPipelineProductionTests
{
    [Fact]
    public void AuthorityAppliesDamageSynchronouslyThroughDataStage()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-damage");
        AnimalObject target = CreateActor(environment, 2, 2);
        target.m_WAbil.MaxHP = 100;
        target.m_WAbil.HP = 100;
        AddActor(environment, target);

        target.StruckDamage(25);

        Assert.Equal((ushort)75, target.m_WAbil.HP);
        Assert.Equal(1, host.CombatMetrics.DamagesSubmitted);
        Assert.Equal(1, host.CombatMetrics.DamagesProcessed);
        Assert.Equal(1, host.CombatMetrics.AuthorityApplied);
        Assert.Equal(0, host.CombatMetrics.LegacyFallbacks);
    }

    [Fact]
    public void AuthorityRoutesHitReactionWithGenerationSafeSource()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-hit");
        AnimalObject target = CreateActor(environment, 2, 2);
        AnimalObject source = CreateActor(environment, 3, 2);
        AddActor(environment, target);
        AddActor(environment, source);
        int before = target.m_dwStruckTick;

        target.Struck(source);

        Assert.NotEqual(before, target.m_dwStruckTick);
        Assert.Equal(1, host.CombatMetrics.HitsSubmitted);
        Assert.Equal(1, host.CombatMetrics.HitsProcessed);
        Assert.Equal(0, host.CombatMetrics.GenerationRejections);
    }

    [Fact]
    public void AuthorityRoutesDeathAndPreservesImmediatePublicContract()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-death");
        AnimalObject target = CreateActor(environment, 2, 2);
        AddActor(environment, target);

        target.Die();

        Assert.True(target.m_boDeath);
        Assert.True(target.m_dwDeathTick > 0);
        Assert.Equal(1, host.CombatMetrics.DeathsSubmitted);
        Assert.Equal(1, host.CombatMetrics.DeathsProcessed);
    }

    [Fact]
    public void QueuedDamageRejectsDestroyedGenerationBeforeStageCommit()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-generation");
        AnimalObject target = CreateActor(environment, 2, 2);
        AnimalObject observer = CreateActor(environment, 3, 2);
        target.m_WAbil.MaxHP = 100;
        target.m_WAbil.HP = 100;
        AddActor(environment, target);
        AddActor(environment, observer);
        Assert.True(host.EnqueueCombatDamageForTests(target, 25));

        Assert.Equal(1, environment.DeleteFromMap(2, 2, CellType.OS_MOVINGOBJECT, target));
        host.CompareLegacy(observer, includeItems: false, includeEvents: false, excludeDeath: false);
        AnimalObject replacement = CreateActor(environment, 2, 2);
        replacement.m_WAbil.MaxHP = 100;
        replacement.m_WAbil.HP = 100;
        AddActor(environment, replacement);
        host.DrainCombatPipelineBoundary();

        Assert.Equal((ushort)100, replacement.m_WAbil.HP);
        Assert.Equal(1, host.CombatMetrics.GenerationRejections);
    }

    [Fact]
    public void ShadowKeepsLegacyAuthorityAndValidatesObservedState()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Shadow);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-shadow");
        AnimalObject target = CreateActor(environment, 2, 2);
        target.m_WAbil.MaxHP = 80;
        target.m_WAbil.HP = 80;
        AddActor(environment, target);

        target.StruckDamage(11);

        Assert.Equal((ushort)69, target.m_WAbil.HP);
        Assert.Equal(1, host.CombatMetrics.ShadowChecks);
        Assert.Equal(0, host.CombatMetrics.ShadowMismatches);
        Assert.Equal(0, host.CombatMetrics.AuthorityApplied);
    }

    [Fact]
    public void UntrackedAuthorityTargetFallsBackToLegacyWithoutDroppingDamage()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-fallback");
        AnimalObject target = CreateActor(environment, 2, 2);
        target.m_WAbil.MaxHP = 50;
        target.m_WAbil.HP = 50;

        target.StruckDamage(9);

        Assert.Equal((ushort)41, target.m_WAbil.HP);
        Assert.Equal(1, host.CombatMetrics.LegacyFallbacks);
        Assert.Equal(0, host.CombatMetrics.DamagesSubmitted);
    }

    [Fact]
    public void AuthorityResolvesPhysicalAndMagicHitCalculationsThroughHitStage()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-hit-calculation");
        AnimalObject target = CreateActor(environment, 2, 2);
        AnimalObject source = CreateActor(environment, 3, 2);
        target.m_WAbil.AC = 0;
        target.m_WAbil.MAC = 0;
        AddActor(environment, target);
        AddActor(environment, source);

        ushort physical = target.GetHitStruckDamage(source, 20);
        int magic = target.GetMagStruckDamage(source, 17);

        Assert.Equal((ushort)20, physical);
        Assert.Equal(17, magic);
        Assert.Equal(2, host.CombatMetrics.HitsSubmitted);
        Assert.Equal(2, host.CombatMetrics.HitsProcessed);
        Assert.Equal(2, host.CombatMetrics.AuthorityApplied);
        Assert.Equal(0, host.CombatMetrics.LegacyFallbacks);
    }

    [Fact]
    public void ShadowObservesPhysicalAndMagicHitResultsWithoutReplayingSideEffects()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Shadow);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-hit-shadow");
        AnimalObject target = CreateActor(environment, 2, 2);
        AnimalObject source = CreateActor(environment, 3, 2);
        target.m_WAbil.AC = 0;
        target.m_WAbil.MAC = 0;
        AddActor(environment, target);
        AddActor(environment, source);

        Assert.Equal((ushort)14, target.GetHitStruckDamage(source, 14));
        Assert.Equal(9, target.GetMagStruckDamage(source, 9));

        Assert.Equal(2, host.CombatMetrics.ShadowChecks);
        Assert.Equal(0, host.CombatMetrics.ShadowMismatches);
        Assert.Equal(0, host.CombatMetrics.AuthorityApplied);
    }

    [Fact]
    public void AuthorityPreservesNestedReflectHitAndDamageOrdering()
    {
        using VisibilityGridShadowHost host = CreateHost(CombatPipelineRolloutMode.Authority);
        Install(host);
        Envirnoment environment = CreateEnvironment("combat-hit-reflect");
        AnimalObject defender = CreateActor(environment, 2, 2);
        AnimalObject attacker = CreateActor(environment, 3, 2);
        defender.m_WAbil.AC = 0;
        attacker.m_WAbil.AC = 0;
        defender.m_nReflect = 100;
        attacker.m_WAbil.MaxHP = 100;
        attacker.m_WAbil.HP = 100;
        AddActor(environment, defender);
        AddActor(environment, attacker);

        ushort result = defender.GetHitStruckDamage(attacker, 20);

        Assert.Equal((ushort)0, result);
        Assert.Equal((ushort)80, attacker.m_WAbil.HP);
        Assert.Equal(2, host.CombatMetrics.HitsSubmitted);
        Assert.Equal(2, host.CombatMetrics.HitsProcessed);
        Assert.Equal(1, host.CombatMetrics.DamagesSubmitted);
        Assert.Equal(1, host.CombatMetrics.DamagesProcessed);
        Assert.Equal(0, host.CombatMetrics.LegacyFallbacks);
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        string[] names =
        {
            "LYOMIR_COMBAT_PIPELINE_MODE",
            "LYOMIR_COMBAT_PIPELINE_DAMAGE_CAPACITY",
            "LYOMIR_COMBAT_PIPELINE_MAX_DRAIN"
        };
        string?[] previous = names.Select(Environment.GetEnvironmentVariable).ToArray();
        try
        {
            Environment.SetEnvironmentVariable(names[0], "authority");
            Environment.SetEnvironmentVariable(names[1], "128");
            Environment.SetEnvironmentVariable(names[2], "256");
            CombatPipelineOptions options = CombatPipelineOptions.FromEnvironment();
            Assert.Equal(CombatPipelineRolloutMode.Authority, options.Mode);
            Assert.Equal(128, options.DamageCapacity);
            Assert.Equal(256, options.MaxCommandsPerDrain);

            Environment.SetEnvironmentVariable(names[1], "1");
            Environment.SetEnvironmentVariable(names[2], "9999999");
            options = CombatPipelineOptions.FromEnvironment();
            Assert.Equal(8_192, options.DamageCapacity);
            Assert.Equal(32_768, options.MaxCommandsPerDrain);
        }
        finally
        {
            for (int i = 0; i < names.Length; i++)
            {
                Environment.SetEnvironmentVariable(names[i], previous[i]);
            }
        }
    }

    private static VisibilityGridShadowHost CreateHost(CombatPipelineRolloutMode mode) =>
        new(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, 32, 8),
            MonsterTargetSearchOptions.Disabled,
            MonsterPathfindingOptions.Disabled,
            new CombatPipelineOptions(mode, 16, 16, 8, 64));

    private static void Install(VisibilityGridShadowHost host)
    {
        VisibilityGridBridge.Install(host);
        CombatPipelineBridge.Install(host);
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
