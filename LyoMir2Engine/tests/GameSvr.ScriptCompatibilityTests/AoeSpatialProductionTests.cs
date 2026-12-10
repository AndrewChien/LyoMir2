using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class AoeSpatialProductionTests
{
    [Fact]
    public void AuthorityUsesSquareEnvelopeAndPreservesLegacyCellOrder()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, maxEntities: 32, maxCandidates: 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-order", 12, 12);
        AnimalObject source = CreateActor(environment, 5, 5);
        AnimalObject firstSameCell = CreateActor(environment, 4, 5);
        AnimalObject secondSameCell = CreateActor(environment, 4, 5);
        AnimalObject corner = CreateActor(environment, 7, 7);
        AnimalObject outside = CreateActor(environment, 8, 5);
        AddActor(environment, source);
        AddActor(environment, firstSameCell);
        AddActor(environment, secondSameCell);
        AddActor(environment, corner);
        AddActor(environment, outside);
        var legacy = new List<TBaseObject>();
        source.GetMapBaseObjects(environment, 5, 5, 2, legacy);
        var batch = new AoeTargetBatch(64);

        Assert.True(host.TryCollectAoeAuthority(source, environment, 5, 5, 2, batch));

        Assert.Equal(legacy.Count, batch.Count);
        for (int i = 0; i < legacy.Count; i++) Assert.Same(legacy[i], batch[i]);
        Assert.Contains(corner, Enumerable.Range(0, batch.Count).Select(i => batch[i]));
        Assert.DoesNotContain(outside, Enumerable.Range(0, batch.Count).Select(i => batch[i]));
        Assert.True(Array.IndexOf(legacy.ToArray(), firstSameCell) < Array.IndexOf(legacy.ToArray(), secondSameCell));
        Assert.Equal(1, host.AoeMetrics.AuthorityApplies);
    }

    [Fact]
    public void AuthorityExcludesDeadAndGhostTargetsAndStoresHotComponents()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-components", 8, 8);
        AnimalObject source = CreateActor(environment, 3, 3);
        AnimalObject alive = CreateActor(environment, 4, 3);
        alive.m_WAbil.HP = 70;
        alive.m_WAbil.MaxHP = 90;
        alive.m_WAbil.AC = 11;
        alive.m_WAbil.MAC = 13;
        alive.m_btLifeAttrib = Grobal2.LA_UNDEAD;
        AnimalObject dead = CreateActor(environment, 3, 4);
        AnimalObject ghost = CreateActor(environment, 4, 4);
        AddActor(environment, source);
        AddActor(environment, alive);
        AddActor(environment, dead);
        AddActor(environment, ghost);
        dead.m_boDeath = true;
        ghost.m_boGhost = true;
        var batch = new AoeTargetBatch(64);

        Assert.True(host.TryCollectAoeAuthority(source, environment, 3, 3, 1, batch));

        int aliveIndex = Find(batch, alive);
        Assert.True(aliveIndex >= 0);
        Assert.Equal(70, batch.Components.CurrentHealth[aliveIndex]);
        Assert.Equal(90, batch.Components.MaximumHealth[aliveIndex]);
        Assert.Equal(11, batch.Components.PhysicalDefense[aliveIndex]);
        Assert.Equal(13, batch.Components.MagicDefense[aliveIndex]);
        Assert.Equal(Grobal2.LA_UNDEAD, batch.Components.LifeAttribute[aliveIndex]);
        Assert.Equal(-1, Find(batch, dead));
        Assert.Equal(-1, Find(batch, ghost));
    }

    [Fact]
    public void UntrackedObjectForcesWholeBatchLegacyFallback()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-untracked", 8, 8);
        AnimalObject source = CreateActor(environment, 3, 3);
        AddActor(environment, source);
        VisibilityGridBridge.Uninstall(host);
        AnimalObject untracked = CreateActor(environment, 4, 3);
        AddActor(environment, untracked);
        VisibilityGridBridge.Install(host);
        var batch = new AoeTargetBatch(64);

        Assert.False(host.TryCollectAoeAuthority(source, environment, 3, 3, 1, batch));
        Assert.Equal(0, batch.Count);
        Assert.Equal(1, host.AoeMetrics.LegacyFallbacks);
        Assert.True(host.AoeMetrics.GenerationRejections >= 1);
    }

    [Fact]
    public void TruncatedSpatialQueryForcesWholeBatchFallback()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 128, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-capacity", 10, 10);
        AnimalObject source = CreateActor(environment, 5, 5);
        AddActor(environment, source);
        for (int i = 0; i < 65; i++) AddActor(environment, CreateActor(environment, 5, 5));
        var batch = new AoeTargetBatch(64);

        Assert.False(host.TryCollectAoeAuthority(source, environment, 5, 5, 1, batch));

        Assert.Equal(0, batch.Count);
        Assert.Equal(1, host.AoeMetrics.CapacityRejections);
        Assert.Equal(1, host.AoeMetrics.LegacyFallbacks);
    }

    [Fact]
    public void ShadowComparesExactLegacyOrderWithoutReplayingEffects()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Shadow, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-shadow", 8, 8);
        AnimalObject source = CreateActor(environment, 3, 3);
        AddActor(environment, source);
        AddActor(environment, CreateActor(environment, 2, 3));
        AddActor(environment, CreateActor(environment, 4, 3));
        var legacy = new List<TBaseObject>();
        source.GetMapBaseObjects(environment, 3, 3, 1, legacy);

        host.ObserveAoeLegacy(environment, 3, 3, 1, legacy);

        Assert.Equal(1, host.AoeMetrics.ShadowChecks);
        Assert.Equal(0, host.AoeMetrics.ShadowMismatches);
        Assert.Equal(0, host.AoeMetrics.AuthorityApplies);
    }

    [Fact]
    public void AuthorityBatchComputesUniformAndUndeadScaledPowers()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-power", 8, 8);
        AnimalObject source = CreateActor(environment, 3, 3);
        AnimalObject living = CreateActor(environment, 4, 3);
        AnimalObject undead = CreateActor(environment, 3, 4);
        undead.m_btLifeAttrib = Grobal2.LA_UNDEAD;
        AddActor(environment, source);
        AddActor(environment, living);
        AddActor(environment, undead);
        var batch = new AoeTargetBatch(64);
        Assert.True(host.TryCollectAoeAuthority(source, environment, 3, 3, 1, batch));

        batch.Components.PrepareUniformPower(50);
        Assert.All(batch.Components.ComputedPower.ToArray(), value => Assert.Equal(50, value));
        batch.Components.PrepareUndeadScaledPower(50, Grobal2.LA_UNDEAD, 10);

        Assert.Equal(5, batch.Components.ComputedPower[Find(batch, living)]);
        Assert.Equal(50, batch.Components.ComputedPower[Find(batch, undead)]);
    }

    [Fact]
    public void AuthoritySteadyStateCollectionAllocatesZeroBytesOnCurrentThread()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-allocation", 8, 8);
        AnimalObject source = CreateActor(environment, 3, 3);
        AddActor(environment, source);
        AddActor(environment, CreateActor(environment, 4, 3));
        var batch = new AoeTargetBatch(64);
        for (int i = 0; i < 16; i++) Assert.True(host.TryCollectAoeAuthority(source, environment, 3, 3, 1, batch));

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            if (!host.TryCollectAoeAuthority(source, environment, 3, 3, 1, batch)) throw new InvalidOperationException();
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void RealMagicManagerAreaSkillUsesAuthorityBatch()
    {
        using VisibilityGridShadowHost host = CreateHost(AoeSpatialRolloutMode.Authority, 16, 64);
        Install(host);
        Envirnoment environment = CreateEnvironment("aoe-magic", 24, 24);
        AnimalObject source = CreateActor(environment, 10, 10);
        AnimalObject monster = CreateActor(environment, 11, 10);
        monster.m_TargetCret = source;
        AddActor(environment, source);
        AddActor(environment, monster);
        var manager = new MagicManager();

        Assert.True(manager.MagMakePrivateTransparent(source, 10));

        Assert.True(source.m_boTransparent);
        Assert.Equal(1, host.AoeMetrics.AuthorityApplies);
        Assert.Equal(0, host.AoeMetrics.LegacyFallbacks);
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        const string modeName = "LYOMIR_AOE_SPATIAL_MODE";
        const string capacityName = "LYOMIR_AOE_MAX_CANDIDATES";
        string? previousMode = Environment.GetEnvironmentVariable(modeName);
        string? previousCapacity = Environment.GetEnvironmentVariable(capacityName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, null);
            Environment.SetEnvironmentVariable(capacityName, null);
            Assert.Equal(AoeSpatialRolloutMode.Disabled, AoeSpatialOptions.FromEnvironment().Mode);

            Environment.SetEnvironmentVariable(modeName, "authority");
            Environment.SetEnvironmentVariable(capacityName, "64");
            AoeSpatialOptions options = AoeSpatialOptions.FromEnvironment();
            Assert.Equal(AoeSpatialRolloutMode.Authority, options.Mode);
            Assert.Equal(64, options.MaxCandidates);

            Environment.SetEnvironmentVariable(modeName, "unknown");
            Environment.SetEnvironmentVariable(capacityName, "1");
            options = AoeSpatialOptions.FromEnvironment();
            Assert.Equal(AoeSpatialRolloutMode.Disabled, options.Mode);
            Assert.Equal(AoeSpatialOptions.DefaultMaxCandidates, options.MaxCandidates);
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previousMode);
            Environment.SetEnvironmentVariable(capacityName, previousCapacity);
        }
    }

    private static int Find(AoeTargetBatch batch, TBaseObject target)
    {
        for (int i = 0; i < batch.Count; i++)
        {
            if (ReferenceEquals(batch[i], target)) return i;
        }
        return -1;
    }

    private static VisibilityGridShadowHost CreateHost(
        AoeSpatialRolloutMode mode,
        int maxEntities,
        int maxCandidates) =>
        new(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, maxEntities, 8),
            MonsterTargetSearchOptions.Disabled,
            MonsterPathfindingOptions.Disabled,
            CombatPipelineOptions.Disabled,
            new AoeSpatialOptions(mode, maxCandidates));

    private static void Install(VisibilityGridShadowHost host)
    {
        VisibilityGridBridge.Install(host);
        AoeSpatialBridge.Install(host);
    }

    private static AnimalObject CreateActor(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_nViewRange = 10,
        m_btRaceServer = Grobal2.RC_ANIMAL
    };

    private static void AddActor(Envirnoment environment, TBaseObject actor) =>
        Assert.Same(actor, environment.AddToMap(actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor));

    private static Envirnoment CreateEnvironment(string name, short width, short height)
    {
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
