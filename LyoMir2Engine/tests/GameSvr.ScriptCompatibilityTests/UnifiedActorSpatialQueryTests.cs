using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class UnifiedActorSpatialQueryTests
{
    [Fact]
    public void AuthorityCollectsOnlyLiveSpawnedMonstersInStableObjectOrder()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-monsters");
        var spawn = new MonGenInfo { Envir = environment };
        AnimalObject first = CreateMonster(environment, 6, 5, spawn);
        AnimalObject second = CreateMonster(environment, 4, 5, spawn);
        AnimalObject dead = CreateMonster(environment, 5, 6, spawn);
        dead.m_boDeath = true;
        AnimalObject ghost = CreateMonster(environment, 5, 4, spawn);
        ghost.m_boGhost = true;
        AnimalObject summon = CreateMonster(environment, 5, 5, null);
        AnimalObject outside = CreateMonster(environment, 8, 5, spawn);
        TBaseObject player = CreatePlayer(environment, 5, 5);
        spawn.SpatialLegacyOrder = 0;
        spawn.CertList.Add(first);
        spawn.CertList.Add(second);
        foreach (TBaseObject actor in new TBaseObject[] { second, first, dead, ghost, summon, outside, player })
        {
            host.NotifyUpsert(environment, actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor);
        }

        var result = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.SpawnedMonster,
            environment,
            5,
            5,
            1,
            result,
            0,
            -1,
            out int count));

        Assert.Equal(2, count);
        Assert.Equal(new[] { first, second }, result);
        Assert.Equal(1, host.ActorSpatialMetrics.AuthorityApplies);
        Assert.Equal(2, host.ActorSpatialMetrics.Results);
    }

    [Fact]
    public void AuthorityCollectsOnlyLivePlayersAndSupportsCountOnlyQueries()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-players");
        TBaseObject alive = CreatePlayer(environment, 2, 2);
        TBaseObject dead = CreatePlayer(environment, 3, 2);
        dead.m_boDeath = true;
        TBaseObject ghost = CreatePlayer(environment, 2, 3);
        ghost.m_boGhost = true;
        TBaseObject monster = CreateMonster(environment, 2, 2, new MonGenInfo { Envir = environment });
        foreach (TBaseObject actor in new[] { alive, dead, ghost, monster })
        {
            host.NotifyUpsert(environment, actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor);
        }

        Assert.True(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            2,
            2,
            1,
            null,
            0,
            -1,
            out int count));

        Assert.Equal(1, count);
        Assert.Equal(1, host.ActorSpatialMetrics.Results);
    }

    [Fact]
    public void ShadowComparesCountReferenceAndOrderWithoutApplyingResults()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Shadow, 16);
        Envirnoment environment = CreateEnvironment("actor-shadow");
        TBaseObject first = CreatePlayer(environment, 2, 2);
        TBaseObject second = CreatePlayer(environment, 3, 2);
        host.NotifyUpsert(environment, 2, 2, CellType.OS_MOVINGOBJECT, first);
        host.NotifyUpsert(environment, 3, 2, CellType.OS_MOVINGOBJECT, second);
        var legacy = new List<TBaseObject> { first, second };

        Assert.False(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            2,
            2,
            1,
            legacy,
            0,
            legacy.Count,
            out _));
        Assert.Equal(1, host.ActorSpatialMetrics.ShadowChecks);
        Assert.Equal(0, host.ActorSpatialMetrics.ShadowMismatches);

        legacy[0] = second;
        legacy[1] = first;
        Assert.False(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            2,
            2,
            1,
            legacy,
            0,
            legacy.Count,
            out _));
        Assert.Equal(2, host.ActorSpatialMetrics.ShadowChecks);
        Assert.Equal(1, host.ActorSpatialMetrics.ShadowMismatches);
    }

    [Fact]
    public void CapacityDegradationFallsBackAndDeletedGenerationCannotLeak()
    {
        Envirnoment environment = CreateEnvironment("actor-generation");
        using (VisibilityGridShadowHost degraded = CreateHost(VisibilityGridRolloutMode.Authority, 1))
        {
            degraded.NotifyUpsert(environment, 1, 1, CellType.OS_MOVINGOBJECT, CreatePlayer(environment, 1, 1));
            degraded.NotifyUpsert(environment, 2, 1, CellType.OS_MOVINGOBJECT, CreatePlayer(environment, 2, 1));
            Assert.False(degraded.QueryActors(
                SpatialActorQueryKind.Player,
                environment,
                1,
                1,
                2,
                null,
                0,
                -1,
                out _));
            Assert.Equal(1, degraded.ActorSpatialMetrics.AuthorityFallbacks);
        }

        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 2);
        TBaseObject removed = CreatePlayer(environment, 1, 1);
        host.NotifyUpsert(environment, 1, 1, CellType.OS_MOVINGOBJECT, removed);
        Assert.True(host.TryGetHandle(removed, out EntityId oldHandle));
        host.NotifyDelete(environment, 1, 1, CellType.OS_MOVINGOBJECT, removed);
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            1,
            1,
            1,
            null,
            0,
            -1,
            out int emptyCount));
        Assert.Equal(0, emptyCount);

        TBaseObject replacement = CreatePlayer(environment, 1, 1);
        host.NotifyUpsert(environment, 1, 1, CellType.OS_MOVINGOBJECT, replacement);
        Assert.True(host.TryGetHandle(replacement, out EntityId newHandle));
        Assert.Equal(oldHandle.Index, newHandle.Index);
        Assert.NotEqual(oldHandle.Generation, newHandle.Generation);
        var result = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            1,
            1,
            1,
            result,
            0,
            -1,
            out int count));
        Assert.Equal(1, count);
        Assert.Same(replacement, Assert.Single(result));
    }

    [Fact]
    public void AuthorityCountOnlySteadyStateAllocatesZeroBytesOnCurrentThread()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-allocation");
        host.NotifyUpsert(environment, 2, 2, CellType.OS_MOVINGOBJECT, CreatePlayer(environment, 2, 2));
        for (int index = 0; index < 16; index++)
        {
            Assert.True(host.QueryActors(
                SpatialActorQueryKind.Player, environment, 2, 2, 1, null, 0, -1, out int warmup));
            Assert.Equal(1, warmup);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 1_000; index++)
        {
            if (!host.QueryActors(
                    SpatialActorQueryKind.Player, environment, 2, 2, 1, null, 0, -1, out int count) || count != 1)
            {
                throw new InvalidOperationException("Unified actor spatial query failed during allocation measurement.");
            }
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void MembershipListsKeepMerchantAndQuestNpcQueriesExact()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-npc-membership");
        var merchant = new Merchant
        {
            m_PEnvir = environment,
            m_sMapName = environment.sMapName,
            m_nCurrX = 5,
            m_nCurrY = 5
        };
        var questMerchant = new Merchant
        {
            m_PEnvir = environment,
            m_sMapName = environment.sMapName,
            m_nCurrX = 5,
            m_nCurrY = 5
        };
        var merchants = new SpatialMembershipList<Merchant> { merchant };
        var questNpcs = new SpatialMembershipList<NormNpc> { questMerchant };
        host.NotifyUpsert(environment, 5, 5, CellType.OS_MOVINGOBJECT, merchant);
        host.NotifyUpsert(environment, 5, 5, CellType.OS_MOVINGOBJECT, questMerchant);

        var merchantResult = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.Merchant,
            environment,
            5,
            5,
            1,
            merchantResult,
            0,
            -1,
            out int merchantCount,
            SpatialActorQueryFilter.None,
            merchants));
        Assert.Equal(1, merchantCount);
        Assert.Same(merchant, Assert.Single(merchantResult));

        var questResult = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.QuestNpc,
            environment,
            5,
            5,
            1,
            questResult,
            0,
            -1,
            out int questCount,
            SpatialActorQueryFilter.None,
            questNpcs));
        Assert.Equal(1, questCount);
        Assert.Same(questMerchant, Assert.Single(questResult));
    }

    [Fact]
    public void StrictRangeAndFilterFlagsPreserveLegacyBoundarySemantics()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-filter-flags");
        TBaseObject center = CreatePlayer(environment, 5, 5);
        TBaseObject boundary = CreatePlayer(environment, 6, 5);
        TBaseObject dead = CreatePlayer(environment, 5, 5);
        dead.m_boDeath = true;
        TBaseObject ghost = CreatePlayer(environment, 5, 5);
        ghost.m_boGhost = true;
        foreach (TBaseObject actor in new[] { center, boundary, dead, ghost })
        {
            host.NotifyUpsert(environment, actor.m_nCurrX, actor.m_nCurrY, CellType.OS_MOVINGOBJECT, actor);
        }

        var result = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.Player,
            environment,
            5,
            5,
            1,
            result,
            0,
            -1,
            out int count,
            SpatialActorQueryFilter.ExcludeGhost | SpatialActorQueryFilter.StrictRange));

        Assert.Equal(2, count);
        Assert.Contains(center, result);
        Assert.Contains(dead, result);
        Assert.DoesNotContain(boundary, result);
        Assert.DoesNotContain(ghost, result);
    }

    [Fact]
    public void LegacyMonsterOrderTracksInsertRemoveAndMembershipInvalidation()
    {
        using VisibilityGridShadowHost host = CreateHost(VisibilityGridRolloutMode.Authority, 16);
        Envirnoment environment = CreateEnvironment("actor-monster-order");
        var firstSpawn = new MonGenInfo { Envir = environment };
        var secondSpawn = new MonGenInfo { Envir = environment };
        var spawns = new LegacySpatialOrderList<MonGenInfo>(LegacySpatialOrder.SetSpawn)
        {
            secondSpawn,
            firstSpawn
        };
        AnimalObject first = CreateMonster(environment, 5, 5, firstSpawn);
        AnimalObject second = CreateMonster(environment, 5, 5, secondSpawn);
        firstSpawn.CertList.Add(first);
        secondSpawn.CertList.Add(second);
        host.NotifyUpsert(environment, 5, 5, CellType.OS_MOVINGOBJECT, first);
        host.NotifyUpsert(environment, 5, 5, CellType.OS_MOVINGOBJECT, second);

        var result = new List<TBaseObject>();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.SpawnedMonster,
            environment,
            5,
            5,
            1,
            result,
            0,
            -1,
            out _,
            SpatialActorQueryFilter.Default,
            null));
        Assert.Equal(new TBaseObject[] { second, first }, result);

        spawns.RemoveAt(0);
        result.Clear();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.SpawnedMonster,
            environment,
            5,
            5,
            1,
            result,
            0,
            -1,
            out _,
            SpatialActorQueryFilter.Default,
            null));
        Assert.Same(first, Assert.Single(result));

        firstSpawn.CertList.Remove(first);
        result.Clear();
        Assert.True(host.QueryActors(
            SpatialActorQueryKind.SpawnedMonster,
            environment,
            5,
            5,
            1,
            result,
            0,
            -1,
            out int empty,
            SpatialActorQueryFilter.Default,
            null));
        Assert.Equal(0, empty);
        Assert.Empty(result);
    }

    [Fact]
    public void ProductionRangeEntrypointsAreGatedByUnifiedSpatialQuery()
    {
        string root = FindSolutionRoot();
        string userEngine = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string visibility = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.VisibilityGrid.cs"));
        string scriptApi = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Scripting", "ScriptApi.cs"));
        string unified = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "UnifiedActorSpatialQuery.cs"));
        string target = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "MonsterTargetSearchBridge.cs"));
        string aoe = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "AoeSpatialBridge.cs"));
        string host = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Simulation", "VisibilityGridShadowHost.cs"));
        string effects = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.EnvironmentEffects.cs"));
        string actions = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "Npcs", "NormNpc.Action.cs"));

        AssertGatedBeforeLegacyLoop(userEngine, "GetMapOfRangeHumanCount", "m_PlayObjectList.Count");
        AssertGatedBeforeLegacyLoop(userEngine, "GetMapRangeMonster", "m_MonGenList.Count");
        AssertGatedBeforeLegacyLoop(userEngine, "GetMerchantList", "m_MerchantList.Count");
        AssertGatedBeforeLegacyLoop(userEngine, "GetNpcList", "QuestNPCList.Count");
        AssertGatedBeforeLegacyLoop(userEngine, "GetMapRageHuman", "m_PlayObjectList.Count");
        Assert.Contains("TryProcessCryCrySpatial", ExtractMethod(userEngine, "CryCry"), StringComparison.Ordinal);
        Assert.Contains("TryCollectActors", ExtractMethod(visibility, "TryProcessCryCrySpatial"), StringComparison.Ordinal);
        Assert.Contains("GetMapRageHuman", ExtractMethod(scriptApi, "MapMessageCore"), StringComparison.Ordinal);
        Assert.Contains("GetMapRageHuman", ExtractMethod(effects, "ResolveEffectTargets"), StringComparison.Ordinal);
        Assert.Contains("GetMapRageHuman", ExtractMethod(actions, "GetGotoLabelRangePlayers"), StringComparison.Ordinal);
        Assert.Contains("GetMapRangeMonster", ExtractMethod(actions, "ActionOfChangeMonAbility"), StringComparison.Ordinal);
        Assert.Contains("GetMapRangeMonster", ExtractMethod(actions, "ActionOfRecalcMonAbility"), StringComparison.Ordinal);
        Assert.Contains("GetMapRangeMonster", ExtractMethod(actions, "ActionOfChangeMapMonAppr"), StringComparison.Ordinal);
        Assert.Contains(
            "GetMapRangePlayersForSpatialAction",
            ExtractMethod(actions, "SendNewLineMsgByType"),
            StringComparison.Ordinal);
        Assert.Contains("GetMapRangeMonster", ExtractMethod(actions, "ActionOfDoTaunt"), StringComparison.Ordinal);
        Assert.Contains("_grid.QueryEntities", unified, StringComparison.Ordinal);
        Assert.Contains("_grid.QueryEntities", target, StringComparison.Ordinal);
        Assert.Contains("_grid.QueryEntities", aoe, StringComparison.Ordinal);
        Assert.Contains("new ObserverGrid(", host, StringComparison.Ordinal);
        Assert.DoesNotContain("new UniformGridSpatialIndex", unified, StringComparison.Ordinal);
    }

    private static void AssertGatedBeforeLegacyLoop(string source, string methodName, string legacyLoop)
    {
        string method = ExtractMethod(source, methodName);
        int bridge = method.IndexOf("TryCollectActors", StringComparison.Ordinal);
        int loop = method.IndexOf(legacyLoop, StringComparison.Ordinal);
        Assert.True(bridge >= 0, $"{methodName} must call TryCollectActors.");
        Assert.True(loop < 0 || bridge < loop, $"{methodName} must query the spatial index before its fallback loop.");
    }

    private static string ExtractMethod(string source, string methodName)
    {
        int name = source.LastIndexOf(methodName + "(", StringComparison.Ordinal);
        Assert.True(name >= 0, $"Method {methodName} was not found.");
        int open = source.IndexOf('{', name);
        Assert.True(open >= 0, $"Method {methodName} has no body.");
        int depth = 0;
        for (int index = open; index < source.Length; index++)
        {
            if (source[index] == '{') depth++;
            if (source[index] != '}') continue;
            depth--;
            if (depth == 0) return source.Substring(open, index - open + 1);
        }
        throw new InvalidOperationException($"Method {methodName} body is incomplete.");
    }

    private static string FindSolutionRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }
        return directory?.FullName ?? throw new DirectoryNotFoundException("LyoMir2.sln was not found.");
    }

    private static VisibilityGridShadowHost CreateHost(VisibilityGridRolloutMode mode, int maxEntities) =>
        new(new VisibilityGridOptions(mode, maxEntities, 8));

    private static TBaseObject CreatePlayer(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_btRaceServer = Grobal2.RC_PLAYOBJECT
    };

    private static AnimalObject CreateMonster(
        Envirnoment environment,
        short x,
        short y,
        MonGenInfo? spawn) => new()
        {
            m_PEnvir = environment,
            m_sMapName = environment.sMapName,
            m_nCurrX = x,
            m_nCurrY = y,
            m_btRaceServer = Grobal2.RC_ANIMAL,
            m_pMonGen = spawn
        };

    private static Envirnoment CreateEnvironment(string name)
    {
        var environment = new Envirnoment
        {
            sMapName = name,
            wWidth = 16,
            wHeight = 16
        };
        var cells = new MapCellinfo[16 * 16];
        for (int index = 0; index < cells.Length; index++) cells[index] = new MapCellinfo();
        typeof(Envirnoment).GetField("MapCellArray", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(environment, cells);
        return environment;
    }
}
