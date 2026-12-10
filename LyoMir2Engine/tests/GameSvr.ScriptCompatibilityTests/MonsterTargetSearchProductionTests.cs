using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class MonsterTargetSearchProductionTests
{
    [Fact]
    public void AuthorityUsesSpatialEnvelopeFactionMaskAndLegacySemanticFilters()
    {
        using VisibilityGridShadowHost host = CreateHost(
            MonsterTargetSearchRolloutMode.Authority,
            maxEntities: 32,
            maxCandidates: 16);
        VisibilityGridBridge.Install(host);
        MonsterTargetSearchBridge.Install(host);
        Envirnoment environment = CreateEnvironment("target-authority", 24, 24);
        TargetSearchAnimal searcher = CreateSearcher(environment, 10, 10);
        TBaseObject fartherPlayer = CreateActor(environment, 13, 10, Grobal2.RC_PLAYOBJECT);
        TBaseObject nearestPlayer = CreateActor(environment, 11, 10, Grobal2.RC_PLAYOBJECT);
        TBaseObject hiddenPlayer = CreateActor(environment, 10, 11, Grobal2.RC_PLAYOBJECT);
        hiddenPlayer.m_boHideMode = true;
        TBaseObject passiveNpc = CreateActor(environment, 10, 9, Grobal2.RC_NPC);

        AddActor(environment, searcher);
        AddActor(environment, fartherPlayer);
        AddActor(environment, nearestPlayer);
        AddActor(environment, hiddenPlayer);
        AddActor(environment, passiveNpc);

        searcher.RunSearchTarget();

        Assert.Same(nearestPlayer, searcher.m_TargetCret);
        MonsterTargetSearchMetrics metrics = host.TargetSearchMetrics;
        Assert.Equal(1, metrics.Queries);
        Assert.Equal(1, metrics.AuthoritySelections);
        Assert.Equal(1, metrics.FactionFilteredQueries);
        Assert.True(metrics.SpatialCandidates >= 3);
        Assert.True(metrics.ProperTargetChecks >= 2);
        Assert.Equal(0, metrics.AuthorityFallbacks);
    }

    [Fact]
    public void CircumscribedDistanceSquaredQueryPreservesLegacySquareCorners()
    {
        using VisibilityGridShadowHost host = CreateHost(
            MonsterTargetSearchRolloutMode.Authority,
            maxEntities: 16,
            maxCandidates: 8);
        VisibilityGridBridge.Install(host);
        MonsterTargetSearchBridge.Install(host);
        Envirnoment environment = CreateEnvironment("target-corner", 24, 24);
        TargetSearchAnimal searcher = CreateSearcher(environment, 10, 10, viewRange: 5);
        TBaseObject corner = CreateActor(environment, 15, 15, Grobal2.RC_PLAYOBJECT);
        TBaseObject outsideSquare = CreateActor(environment, 16, 10, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, searcher);
        AddActor(environment, corner);
        AddActor(environment, outsideSquare);

        searcher.RunSearchTarget();

        Assert.Same(corner, searcher.m_TargetCret);
        Assert.Equal(1, host.TargetSearchMetrics.AuthoritySelections);
    }

    [Fact]
    public void TruncationFallsBackBeforeSemanticChecksAndKeepsLegacyChoice()
    {
        using VisibilityGridShadowHost host = CreateHost(
            MonsterTargetSearchRolloutMode.Authority,
            maxEntities: 16,
            maxCandidates: 1);
        VisibilityGridBridge.Install(host);
        MonsterTargetSearchBridge.Install(host);
        Envirnoment environment = CreateEnvironment("target-truncation", 24, 24);
        TargetSearchAnimal searcher = CreateSearcher(environment, 10, 10);
        TBaseObject nearest = CreateActor(environment, 11, 10, Grobal2.RC_PLAYOBJECT);
        TBaseObject farther = CreateActor(environment, 12, 10, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, searcher);
        AddActor(environment, nearest);
        AddActor(environment, farther);
        searcher.SearchViewRange();

        searcher.RunSearchTarget();

        Assert.Same(nearest, searcher.m_TargetCret);
        MonsterTargetSearchMetrics metrics = host.TargetSearchMetrics;
        Assert.Equal(1, metrics.Truncations);
        Assert.Equal(1, metrics.AuthorityFallbacks);
        Assert.Equal(0, metrics.ProperTargetChecks);
    }

    [Fact]
    public void ShadowOnlyChecksSpatialEnvelopeAndDoesNotRepeatProperTargetEvaluation()
    {
        using VisibilityGridShadowHost host = CreateHost(
            MonsterTargetSearchRolloutMode.Shadow,
            maxEntities: 16,
            maxCandidates: 8);
        VisibilityGridBridge.Install(host);
        MonsterTargetSearchBridge.Install(host);
        Envirnoment environment = CreateEnvironment("target-shadow", 24, 24);
        TargetSearchAnimal searcher = CreateSearcher(environment, 10, 10);
        TBaseObject player = CreateActor(environment, 11, 10, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, searcher);
        AddActor(environment, player);
        searcher.SearchViewRange();

        searcher.RunSearchTarget();

        Assert.Same(player, searcher.m_TargetCret);
        MonsterTargetSearchMetrics metrics = host.TargetSearchMetrics;
        Assert.Equal(1, metrics.ShadowChecks);
        Assert.Equal(0, metrics.ShadowMismatches);
        Assert.Equal(0, metrics.ProperTargetChecks);
    }

    [Fact]
    public void AuthoritySteadyStateSearchAllocatesZeroBytesOnCurrentThread()
    {
        using VisibilityGridShadowHost host = CreateHost(
            MonsterTargetSearchRolloutMode.Authority,
            maxEntities: 16,
            maxCandidates: 8);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("target-allocation", 24, 24);
        TargetSearchAnimal searcher = CreateSearcher(environment, 10, 10);
        TBaseObject player = CreateActor(environment, 11, 10, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, searcher);
        AddActor(environment, player);

        for (int i = 0; i < 10; i++)
        {
            Assert.True(host.TryFindMonsterTarget(searcher, excludeHidden: true, out TBaseObject warmup));
            Assert.Same(player, warmup);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            Assert.True(host.TryFindMonsterTarget(searcher, excludeHidden: true, out TBaseObject selected));
            Assert.Same(player, selected);
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void EnvironmentOptionsAreExplicitAndBounded()
    {
        const string modeName = "LYOMIR_MONSTER_TARGET_SEARCH_MODE";
        const string capacityName = "LYOMIR_MONSTER_TARGET_SEARCH_MAX_CANDIDATES";
        string? previousMode = Environment.GetEnvironmentVariable(modeName);
        string? previousCapacity = Environment.GetEnvironmentVariable(capacityName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, null);
            Environment.SetEnvironmentVariable(capacityName, null);
            Assert.Equal(MonsterTargetSearchRolloutMode.Disabled, MonsterTargetSearchOptions.FromEnvironment().Mode);

            Environment.SetEnvironmentVariable(modeName, "authority");
            Environment.SetEnvironmentVariable(capacityName, "64");
            MonsterTargetSearchOptions options = MonsterTargetSearchOptions.FromEnvironment();
            Assert.Equal(MonsterTargetSearchRolloutMode.Authority, options.Mode);
            Assert.Equal(64, options.MaxCandidates);

            Environment.SetEnvironmentVariable(capacityName, "1");
            Assert.Equal(512, MonsterTargetSearchOptions.FromEnvironment().MaxCandidates);
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previousMode);
            Environment.SetEnvironmentVariable(capacityName, previousCapacity);
        }
    }

    private static VisibilityGridShadowHost CreateHost(
        MonsterTargetSearchRolloutMode mode,
        int maxEntities,
        int maxCandidates) =>
        new(
            new VisibilityGridOptions(VisibilityGridRolloutMode.Disabled, maxEntities, 8),
            new MonsterTargetSearchOptions(mode, maxCandidates));

    private static TargetSearchAnimal CreateSearcher(
        Envirnoment environment,
        short x,
        short y,
        int viewRange = 5) => new()
        {
            m_PEnvir = environment,
            m_sMapName = environment.sMapName,
            m_nCurrX = x,
            m_nCurrY = y,
            m_nViewRange = viewRange,
            m_btRaceServer = Grobal2.RC_ANIMAL
        };

    private static TBaseObject CreateActor(Envirnoment environment, short x, short y, int race) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_nViewRange = 5,
        m_btRaceServer = (byte)race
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
        var cells = new MapCellinfo[width * height];
        for (var index = 0; index < cells.Length; index++)
        {
            cells[index] = new MapCellinfo();
        }

        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(environment, cells);
        return environment;
    }

    private sealed class TargetSearchAnimal : AnimalObject
    {
        public void RunSearchTarget() => SearchTarget();
    }
}
