using System.Reflection;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class VisibilityGridShadowHostTests
{
    [Fact]
    public void LegacySearchAndMapMoveStayMatchedAndProduceChangedDelta()
    {
        using var host = CreateHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-move");
        TBaseObject observer = CreateActor(environment, 2, 2, Grobal2.RC_PLAYOBJECT);
        TBaseObject candidate = CreateActor(environment, 3, 3, Grobal2.RC_ANIMAL);

        AddActor(environment, observer);
        AddActor(environment, candidate);
        observer.SearchViewRange();

        VisibilityGridMetrics initial = host.Metrics;
        Assert.Equal(1, initial.ObserverSyncs);
        Assert.Equal(0, initial.ActorMismatches);
        Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));

        Assert.Equal(1, environment.DeleteFromMap(3, 3, CellType.OS_MOVINGOBJECT, candidate));
        candidate.m_nCurrX = 4;
        candidate.m_nCurrY = 3;
        Assert.Same(candidate, environment.AddToMap(4, 3, CellType.OS_MOVINGOBJECT, candidate));
        observer.SearchViewRange();

        VisibilityGridMetrics moved = host.Metrics;
        Assert.Equal(2, moved.ObserverSyncs);
        Assert.True(moved.Changed >= 1);
        Assert.Equal(0, moved.ActorMismatches);
        Assert.True(host.TryGetHandle(observer, out EntityId observerBeforeMapChange));
        Assert.True(host.TryGetHandle(candidate, out EntityId candidateBeforeMapChange));

        Envirnoment destination = CreateEnvironment("visibility-destination");
        Assert.Equal(1, environment.DeleteFromMap(2, 2, CellType.OS_MOVINGOBJECT, observer));
        Assert.Equal(1, environment.DeleteFromMap(4, 3, CellType.OS_MOVINGOBJECT, candidate));
        MoveActorTo(observer, destination, 5, 5);
        MoveActorTo(candidate, destination, 6, 5);
        AddActor(destination, observer);
        AddActor(destination, candidate);
        observer.SearchViewRange();

        Assert.True(host.TryGetHandle(observer, out EntityId observerAfterMapChange));
        Assert.True(host.TryGetHandle(candidate, out EntityId candidateAfterMapChange));
        Assert.Equal(observerBeforeMapChange, observerAfterMapChange);
        Assert.Equal(candidateBeforeMapChange, candidateAfterMapChange);
        Assert.Equal(0, host.Metrics.ActorMismatches);
    }

    [Fact]
    public void ActorFiltersMatchDeathHideAndPetDistanceRules()
    {
        using var host = CreateHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-filters");
        TBaseObject observer = CreateActor(environment, 3, 3, Grobal2.RC_ANIMAL);
        TBaseObject owner = CreateActor(environment, 0, 0, Grobal2.RC_PLAYOBJECT);
        TBaseObject nearbyPet = CreateActor(environment, 5, 5, Grobal2.RC_ANIMAL);
        nearbyPet.m_Master = owner;
        TBaseObject distantPet = CreateActor(environment, 7, 7, Grobal2.RC_ANIMAL);
        distantPet.m_Master = owner;
        TBaseObject invisiblePlayer = CreateActor(environment, 4, 3, Grobal2.RC_PLAYOBJECT);
        invisiblePlayer.m_boInvisible = true;
        TBaseObject deadPlayer = CreateActor(environment, 3, 4, Grobal2.RC_PLAYOBJECT);
        deadPlayer.m_boDeath = true;

        foreach (TBaseObject actor in new[] { observer, owner, nearbyPet, distantPet, invisiblePlayer, deadPlayer })
        {
            AddActor(environment, actor);
        }

        observer.SearchViewRange();

        Assert.Equal(0, host.Metrics.ActorMismatches);
        Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, nearbyPet));
        Assert.DoesNotContain(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, distantPet));
        Assert.DoesNotContain(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, invisiblePlayer));
        Assert.DoesNotContain(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, deadPlayer));
    }

    [Fact]
    public void PlayerStyleComparisonIncludesDeadActorsItemsAndEvents()
    {
        using var host = CreateHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-player");
        TBaseObject observer = CreateActor(environment, 2, 2, Grobal2.RC_PLAYOBJECT);
        TBaseObject deadActor = CreateActor(environment, 3, 2, Grobal2.RC_PLAYOBJECT);
        deadActor.m_boDeath = true;
        var item = new MapItem { Name = "GridItem", Looks = 12, Count = 1 };

        AddActor(environment, observer);
        AddActor(environment, deadActor);
        Assert.Same(item, environment.AddToMap(2, 3, CellType.OS_ITEMOBJECT, item));
        var mapEvent = new Event(environment, 3, 3, 7, 5000, true);

        observer.m_VisibleActors.Add(new TVisibleBaseObject { BaseObject = observer, nVisibleFlag = 1 });
        observer.m_VisibleActors.Add(new TVisibleBaseObject { BaseObject = deadActor, nVisibleFlag = 1 });
        observer.m_VisibleItems.Add(new VisibleMapItem { MapItem = item, nX = 2, nY = 3, nVisibleFlag = 1 });
        observer.m_VisibleEvents.Add(mapEvent);
        host.CompareLegacy(observer, includeItems: true, includeEvents: true, excludeDeath: false);

        VisibilityGridMetrics metrics = host.Metrics;
        Assert.Equal(0, metrics.ActorMismatches);
        Assert.Equal(0, metrics.ItemMismatches);
        Assert.Equal(0, metrics.EventMismatches);

        observer.m_VisibleItems.Add(new VisibleMapItem { MapItem = new MapItem { Name = "Untracked" } });
        host.CompareLegacy(observer, includeItems: true, includeEvents: true, excludeDeath: false);
        Assert.Equal(1, host.Metrics.ItemMismatches);
    }

    [Fact]
    public void DeleteSweepRecyclesIndexWithNewGeneration()
    {
        using var host = CreateHost(maxEntities: 2);
        Envirnoment environment = CreateEnvironment("visibility-generation");
        TBaseObject observer = CreateActor(environment, 2, 2, Grobal2.RC_PLAYOBJECT);
        TBaseObject removed = CreateActor(environment, 3, 2, Grobal2.RC_PLAYOBJECT);
        host.NotifyUpsert(environment, 2, 2, CellType.OS_MOVINGOBJECT, observer);
        host.NotifyUpsert(environment, 3, 2, CellType.OS_MOVINGOBJECT, removed);
        Assert.True(host.TryGetHandle(removed, out EntityId oldHandle));

        host.NotifyDelete(environment, 3, 2, CellType.OS_MOVINGOBJECT, removed);
        observer.m_VisibleActors.Add(new TVisibleBaseObject { BaseObject = observer, nVisibleFlag = 1 });
        host.CompareLegacy(observer, includeItems: false, includeEvents: false, excludeDeath: false);

        TBaseObject replacement = CreateActor(environment, 4, 2, Grobal2.RC_PLAYOBJECT);
        host.NotifyUpsert(environment, 4, 2, CellType.OS_MOVINGOBJECT, replacement);
        Assert.True(host.TryGetHandle(replacement, out EntityId newHandle));
        Assert.Equal(oldHandle.Index, newHandle.Index);
        Assert.NotEqual(oldHandle.Generation, newHandle.Generation);
    }

    [Fact]
    public void AuthorityConsumesActorSemanticDeltasWithoutLegacyCellScan()
    {
        using var host = CreateAuthorityHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-actor");
        TBaseObject observer = CreateActor(environment, 2, 2, Grobal2.RC_ANIMAL);
        observer.m_boWantRefMsg = true;
        TBaseObject candidate = CreatePlayer(environment, 3, 2);
        AddActor(environment, observer);
        AddActor(environment, candidate);

        observer.SearchViewRange();
        Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));
        Assert.Equal(1, host.Metrics.AuthorityApplies);

        candidate.m_boInvisible = true;
        observer.SearchViewRange();
        Assert.DoesNotContain(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));

        candidate.m_boInvisible = false;
        observer.SearchViewRange();
        Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));
        Assert.True(host.Metrics.Changed >= 2);
    }

    [Fact]
    public void AuthorityMaintainsItemsEventsAndRemovedGeneration()
    {
        using var host = CreateAuthorityHost(maxEntities: 8);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-content");
        TBaseObject observer = CreateActor(environment, 2, 2, Grobal2.RC_PLAYOBJECT);
        TBaseObject candidate = CreateActor(environment, 3, 2, Grobal2.RC_PLAYOBJECT);
        var item = new MapItem { Name = "AuthorityItem", Looks = 5, Count = 1 };
        AddActor(environment, observer);
        AddActor(environment, candidate);
        Assert.Same(item, environment.AddToMap(2, 3, CellType.OS_ITEMOBJECT, item));
        var mapEvent = new Event(environment, 3, 3, 7, 5000, true);

        Assert.True(host.TryApplyAuthority(observer, includeItems: true, includeEvents: true, excludeDeath: false));
        Assert.Contains(observer.m_VisibleItems, visible => ReferenceEquals(visible.MapItem, item));
        Assert.Contains(mapEvent, observer.m_VisibleEvents);
        Assert.True(host.TryGetHandle(candidate, out EntityId removedHandle));

        Assert.Equal(1, environment.DeleteFromMap(3, 2, CellType.OS_MOVINGOBJECT, candidate));
        Assert.Equal(1, environment.DeleteFromMap(2, 3, CellType.OS_ITEMOBJECT, item));
        mapEvent.Close();
        Assert.True(host.TryApplyAuthority(observer, includeItems: true, includeEvents: true, excludeDeath: false));
        Assert.DoesNotContain(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));
        Assert.DoesNotContain(observer.m_VisibleItems, visible => ReferenceEquals(visible.MapItem, item));
        Assert.DoesNotContain(mapEvent, observer.m_VisibleEvents);

        TBaseObject replacement = CreateActor(environment, 4, 2, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, replacement);
        Assert.True(host.TryGetHandle(replacement, out EntityId replacementHandle));
        Assert.NotEqual(removedHandle, replacementHandle);
        Assert.False(host.TryGetHandle(candidate, out _));
    }

    [Fact]
    public void AuthorityOverflowUsesBoundedSnapshotResyncAndMissingObserverFallsBack()
    {
        using var host = CreateAuthorityHost(maxEntities: 32, maxPendingDeltas: 8);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-resync");
        TBaseObject observer = CreateActor(environment, 5, 5, Grobal2.RC_PLAYOBJECT);
        AddActor(environment, observer);
        var candidates = new List<TBaseObject>();
        for (short i = 0; i < 12; i++)
        {
            TBaseObject candidate = CreateActor(environment, (short)(i % 6), (short)(i / 6), Grobal2.RC_PLAYOBJECT);
            candidates.Add(candidate);
            AddActor(environment, candidate);
        }

        Assert.True(host.TryApplyAuthority(observer, includeItems: false, includeEvents: false, excludeDeath: false));
        foreach (TBaseObject candidate in candidates)
        {
            Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));
        }
        Assert.Equal(1, host.Metrics.AuthorityResyncs);

        TBaseObject missing = CreateActor(environment, 1, 1, Grobal2.RC_PLAYOBJECT);
        Assert.False(host.TryApplyAuthority(missing, includeItems: false, includeEvents: false, excludeDeath: false));
        Assert.Equal(1, host.Metrics.AuthorityFallbacks);

        using var degraded = CreateAuthorityHost(maxEntities: 1);
        TBaseObject onlyObserver = CreateActor(environment, 1, 1, Grobal2.RC_PLAYOBJECT);
        degraded.NotifyUpsert(environment, 1, 1, CellType.OS_MOVINGOBJECT, onlyObserver);
        degraded.NotifyUpsert(environment, 2, 1, CellType.OS_MOVINGOBJECT, CreateActor(environment, 2, 1, Grobal2.RC_PLAYOBJECT));
        Assert.False(degraded.TryApplyAuthority(onlyObserver, includeItems: false, includeEvents: false, excludeDeath: false));
        Assert.Equal(1, degraded.Metrics.AuthorityFallbacks);
    }

    [Fact]
    public void AuthorityEmitsLegacyPlayerProtocolForActorItemAndEventDeltas()
    {
        using var host = CreateAuthorityHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-protocol");
        TPlayObject observer = CreatePlayer(environment, 2, 2);
        TBaseObject alive = CreatePlayer(environment, 3, 2);
        TBaseObject dead = CreatePlayer(environment, 2, 3);
        dead.m_boDeath = true;
        dead.m_boSkeleton = true;
        var item = new MapItem { Name = "ProtocolItem", Looks = 9, Count = 1 };
        AddActor(environment, observer);
        AddActor(environment, alive);
        AddActor(environment, dead);
        Assert.Same(item, environment.AddToMap(3, 3, CellType.OS_ITEMOBJECT, item));
        var mapEvent = new Event(environment, 1, 2, 11, 5000, true);

        observer.SearchViewRange();
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_TURN && ReferenceEquals(message.BaseObject, alive));
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_SKELETON && ReferenceEquals(message.BaseObject, dead));
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_ITEMSHOW && message.nParam1 == item.Id);
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_SHOWEVENT && message.nParam1 == mapEvent.Id);

        observer.m_MsgList.Clear();
        alive.m_boInvisible = true;
        observer.SearchViewRange();
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_DISAPPEAR && ReferenceEquals(message.BaseObject, alive));

        observer.m_MsgList.Clear();
        alive.m_boInvisible = false;
        observer.SearchViewRange();
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_TURN && ReferenceEquals(message.BaseObject, alive));

        observer.m_MsgList.Clear();
        Assert.Equal(1, environment.DeleteFromMap(3, 3, CellType.OS_ITEMOBJECT, item));
        mapEvent.Close();
        observer.SearchViewRange();
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_ITEMHIDE && message.nParam1 == item.Id);
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_HIDEEVENT && message.nParam1 == mapEvent.Id);
    }

    [Fact]
    public void AuthorityPathAlsoDrivesRobotPlayObjectVisibility()
    {
        using var host = CreateAuthorityHost(maxEntities: 8);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-robot");
        var observer = new RobotPlayObject
        {
            m_PEnvir = environment,
            m_sMapName = environment.sMapName,
            m_nCurrX = 2,
            m_nCurrY = 2,
            m_nViewRange = 5,
            m_btRaceServer = Grobal2.RC_PLAYOBJECT
        };
        observer.m_boGhost = false;
        observer.m_boFixedHideMode = false;
        observer.m_btPermission = 9;
        TBaseObject candidate = CreatePlayer(environment, 3, 2);
        AddActor(environment, observer);
        AddActor(environment, candidate);

        observer.SearchViewRange();
        Assert.Contains(observer.m_VisibleActors, visible => ReferenceEquals(visible.BaseObject, candidate));
        Assert.Contains(observer.m_MsgList, message => message.wIdent == Grobal2.RM_TURN && ReferenceEquals(message.BaseObject, candidate));
    }

    [Fact]
    public void AuthorityReplayMatchesLegacyVisibilityAndProtocolAcrossDeterministicMutations()
    {
        using var authority = CreateAuthorityHost(maxEntities: 128, maxPendingDeltas: 16);
        Envirnoment legacyEnvironment = CreateEnvironment("visibility-replay-legacy", 30, 30);
        Envirnoment authorityEnvironment = CreateEnvironment("visibility-replay-authority", 30, 30);
        TPlayObject legacyObserver = CreatePlayer(legacyEnvironment, 15, 15);
        TPlayObject authorityObserver = CreatePlayer(authorityEnvironment, 15, 15);
        AddActor(legacyEnvironment, legacyObserver);
        AddActor(authorityEnvironment, authorityObserver);
        authority.NotifyUpsert(authorityEnvironment, 15, 15, CellType.OS_MOVINGOBJECT, authorityObserver);

        const int actorCount = 24;
        var legacyActors = new TPlayObject[actorCount];
        var authorityActors = new TPlayObject[actorCount];
        var legacyIndexes = new Dictionary<TBaseObject, int>(ReferenceEqualityComparer.Instance);
        var authorityIndexes = new Dictionary<TBaseObject, int>(ReferenceEqualityComparer.Instance);
        for (int i = 0; i < actorCount; i++)
        {
            short x = (short)(4 + i % 12);
            short y = (short)(4 + i / 12);
            legacyActors[i] = CreatePlayer(legacyEnvironment, x, y);
            authorityActors[i] = CreatePlayer(authorityEnvironment, x, y);
            legacyIndexes.Add(legacyActors[i], i);
            authorityIndexes.Add(authorityActors[i], i);
            AddActor(legacyEnvironment, legacyActors[i]);
            AddActor(authorityEnvironment, authorityActors[i]);
            authority.NotifyUpsert(authorityEnvironment, x, y, CellType.OS_MOVINGOBJECT, authorityActors[i]);
        }

        legacyObserver.SearchViewRange();
        Assert.True(authority.TryApplyAuthority(authorityObserver, includeItems: true, includeEvents: true, excludeDeath: false));
        Assert.Equal(GetVisibleIndexes(legacyObserver, legacyIndexes), GetVisibleIndexes(authorityObserver, authorityIndexes));
        legacyObserver.m_MsgList.Clear();
        authorityObserver.m_MsgList.Clear();

        var random = new Random(0x5A17);
        for (int step = 0; step < 400; step++)
        {
            int index = random.Next(actorCount);
            TPlayObject legacy = legacyActors[index];
            TPlayObject current = authorityActors[index];
            switch (random.Next(6))
            {
                case 0:
                    MoveReplayActor(legacyEnvironment, legacy, (short)random.Next(30), (short)random.Next(30), null);
                    MoveReplayActor(authorityEnvironment, current, legacy.m_nCurrX, legacy.m_nCurrY, authority);
                    break;
                case 1:
                    legacy.m_boInvisible = !legacy.m_boInvisible;
                    current.m_boInvisible = legacy.m_boInvisible;
                    authority.NotifySemanticChanged(current);
                    break;
                case 2:
                    legacy.m_boGhost = !legacy.m_boGhost;
                    current.m_boGhost = legacy.m_boGhost;
                    authority.NotifySemanticChanged(current);
                    break;
                case 3:
                    legacy.m_boFixedHideMode = !legacy.m_boFixedHideMode;
                    current.m_boFixedHideMode = legacy.m_boFixedHideMode;
                    authority.NotifySemanticChanged(current);
                    break;
                case 4:
                    legacy.m_boObMode = !legacy.m_boObMode;
                    current.m_boObMode = legacy.m_boObMode;
                    authority.NotifySemanticChanged(current);
                    break;
                default:
                    legacy.m_boDeath = !legacy.m_boDeath;
                    current.m_boDeath = legacy.m_boDeath;
                    authority.NotifySemanticChanged(current);
                    break;
            }

            legacyObserver.SearchViewRange();
            Assert.True(authority.TryApplyAuthority(authorityObserver, includeItems: true, includeEvents: true, excludeDeath: false));
            Assert.Equal(GetVisibleIndexes(legacyObserver, legacyIndexes), GetVisibleIndexes(authorityObserver, authorityIndexes));
            Assert.Equal(
                GetProtocolSignatures(legacyObserver, legacyIndexes),
                GetProtocolSignatures(authorityObserver, authorityIndexes));
            legacyObserver.m_MsgList.Clear();
            authorityObserver.m_MsgList.Clear();
        }
    }

    [Fact]
    public void AuthoritySteadyTickAllocatesZeroAndMapMaintenanceIsBounded()
    {
        using var host = CreateAuthorityHost(maxEntities: 16);
        VisibilityGridBridge.Install(host);
        Envirnoment environment = CreateEnvironment("visibility-authority-steady");
        TBaseObject observer = CreateActor(environment, 0, 0, Grobal2.RC_PLAYOBJECT);
        TBaseObject staleActor = CreateActor(environment, 0, 0, Grobal2.RC_PLAYOBJECT);
        var expiredItem = new MapItem { Name = "Expired", Looks = 1, Count = 1 };
        AddActor(environment, observer);
        AddActor(environment, staleActor);
        Assert.Same(expiredItem, environment.AddToMap(0, 5, CellType.OS_ITEMOBJECT, expiredItem));
        Assert.True(host.TryGetHandle(staleActor, out EntityId staleHandle));

        int now = HUtil32.GetTickCount();
        SetCellObjectAge(environment, 0, 0, staleActor, unchecked(now - 60_000));
        SetCellObjectAge(environment, 0, 5, expiredItem, unchecked(now - 10_001));
        MapCellMaintenanceResult first = environment.ProcessExpiredCellObjects(5, now, itemLifetime: 10_000);
        Assert.Equal(5, first.ProcessedCells);
        Assert.Equal(1, first.RemovedMovingEntries);
        Assert.Equal(0, first.RemovedExpiredItems);
        Assert.True(host.TryGetHandle(staleActor, out EntityId stillTracked));
        Assert.Equal(staleHandle, stillTracked);

        MapCellMaintenanceResult second = environment.ProcessExpiredCellObjects(1, now, itemLifetime: 10_000);
        Assert.Equal(1, second.ProcessedCells);
        Assert.Equal(1, second.RemovedExpiredItems);

        Assert.True(host.TryApplyAuthority(observer, includeItems: true, includeEvents: true, excludeDeath: false));
        for (int i = 0; i < 10; i++)
        {
            Assert.True(host.TryApplyAuthority(observer, includeItems: true, includeEvents: true, excludeDeath: false));
        }
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            Assert.True(host.TryApplyAuthority(observer, includeItems: true, includeEvents: true, excludeDeath: false));
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void CapacityAndEnvironmentModeAreExplicitAndBounded()
    {
        const string modeName = "LYOMIR_VISIBILITY_GRID_MODE";
        string? previous = Environment.GetEnvironmentVariable(modeName);
        try
        {
            Environment.SetEnvironmentVariable(modeName, null);
            Assert.Equal(VisibilityGridRolloutMode.Disabled, VisibilityGridOptions.FromEnvironment().Mode);
            Environment.SetEnvironmentVariable(modeName, "shadow");
            Assert.Equal(VisibilityGridRolloutMode.Shadow, VisibilityGridOptions.FromEnvironment().Mode);
        }
        finally
        {
            Environment.SetEnvironmentVariable(modeName, previous);
        }

        using var host = CreateHost(maxEntities: 1);
        Envirnoment environment = CreateEnvironment("visibility-capacity");
        host.NotifyUpsert(environment, 1, 1, CellType.OS_MOVINGOBJECT, CreateActor(environment, 1, 1, Grobal2.RC_PLAYOBJECT));
        host.NotifyUpsert(environment, 2, 2, CellType.OS_MOVINGOBJECT, CreateActor(environment, 2, 2, Grobal2.RC_PLAYOBJECT));
        Assert.Equal(1, host.Metrics.Rejections);
    }

    private static VisibilityGridShadowHost CreateHost(int maxEntities) =>
        new(new VisibilityGridOptions(VisibilityGridRolloutMode.Shadow, maxEntities, 8));

    private static VisibilityGridShadowHost CreateAuthorityHost(int maxEntities, int maxPendingDeltas = 8) =>
        new(new VisibilityGridOptions(VisibilityGridRolloutMode.Authority, maxEntities, maxPendingDeltas));

    private static TPlayObject CreatePlayer(Envirnoment environment, short x, short y) => new()
    {
        m_PEnvir = environment,
        m_sMapName = environment.sMapName,
        m_nCurrX = x,
        m_nCurrY = y,
        m_nViewRange = 5,
        m_btRaceServer = Grobal2.RC_PLAYOBJECT,
        m_btPermission = 9,
        m_boGhost = false,
        m_boFixedHideMode = false,
        m_boInvisible = false,
        m_boObMode = false,
        m_boDeath = false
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

    private static int[] GetVisibleIndexes(TBaseObject observer, Dictionary<TBaseObject, int> indexes) =>
        observer.m_VisibleActors
            .Select(visible => visible.BaseObject)
            .Where(indexes.ContainsKey)
            .Select(actor => indexes[actor])
            .OrderBy(index => index)
            .ToArray();

    private static string[] GetProtocolSignatures(TBaseObject observer, Dictionary<TBaseObject, int> indexes) =>
        observer.m_MsgList
            .Select(message => $"{message.wIdent}:{(message.BaseObject != null && indexes.TryGetValue(message.BaseObject, out int index) ? index : -1)}")
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();

    private static void MoveReplayActor(
        Envirnoment environment,
        TPlayObject actor,
        short x,
        short y,
        VisibilityGridShadowHost? host)
    {
        short previousX = actor.m_nCurrX;
        short previousY = actor.m_nCurrY;
        Assert.Equal(1, environment.DeleteFromMap(previousX, previousY, CellType.OS_MOVINGOBJECT, actor));
        host?.NotifyDelete(environment, previousX, previousY, CellType.OS_MOVINGOBJECT, actor);
        actor.m_nCurrX = x;
        actor.m_nCurrY = y;
        AddActor(environment, actor);
        host?.NotifyUpsert(environment, x, y, CellType.OS_MOVINGOBJECT, actor);
    }

    private static void SetCellObjectAge(Envirnoment environment, int x, int y, object value, int addTime)
    {
        bool found = false;
        MapCellinfo cell = environment.GetMapCellInfo(x, y, ref found);
        Assert.True(found);
        CellObject cellObject = Assert.Single(cell.ObjList, entry => ReferenceEquals(entry.CellObj, value));
        cellObject.dwAddTime = addTime;
    }

    private static void MoveActorTo(TBaseObject actor, Envirnoment environment, short x, short y)
    {
        actor.m_PEnvir = environment;
        actor.m_sMapName = environment.sMapName;
        actor.m_nCurrX = x;
        actor.m_nCurrY = y;
    }

    private static Envirnoment CreateEnvironment(string name, short width = 10, short height = 10)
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
}