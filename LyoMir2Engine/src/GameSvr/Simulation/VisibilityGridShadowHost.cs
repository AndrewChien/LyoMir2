using SystemModule;
using System.Buffers;
using GameSvr.Simulation;

namespace GameSvr;

internal enum VisibilityGridRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record VisibilityGridOptions(
    VisibilityGridRolloutMode Mode,
    int MaxEntities,
    int MaxPendingDeltasPerObserver)
{
    private const int DefaultMaxEntities = 131_072;
    private const int DefaultMaxPendingDeltas = 128;

    public static VisibilityGridOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_VISIBILITY_GRID_MODE") ?? string.Empty;
        VisibilityGridRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => VisibilityGridRolloutMode.Shadow,
            "AUTHORITY" => VisibilityGridRolloutMode.Authority,
            _ => VisibilityGridRolloutMode.Disabled
        };

        return new VisibilityGridOptions(
            mode,
            ReadBoundedInt("LYOMIR_VISIBILITY_GRID_MAX_ENTITIES", DefaultMaxEntities, 1_024, 1_048_576),
            ReadBoundedInt("LYOMIR_VISIBILITY_GRID_MAX_PENDING_DELTAS", DefaultMaxPendingDeltas, 8, 4_096));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct VisibilityGridMetrics(
    long ObserverSyncs,
    long Entered,
    long Left,
    long Changed,
    long Resyncs,
    long ActorMismatches,
    long ItemMismatches,
    long EventMismatches,
    long Rejections,
    long AuthorityApplies,
    long AuthorityFallbacks,
    long AuthorityResyncs);

internal sealed partial class VisibilityGridShadowHost : IDisposable
{
    private readonly object _sync = new();
    private readonly VisibilityGridOptions _options;
    private readonly EntityRegistry _registry;
    private readonly ObserverGrid _grid;
    private readonly Dictionary<object, EntityId> _handles;
    private readonly Dictionary<Envirnoment, int> _mapIds;
    private readonly TrackedVisibilityObject[] _tracked;
    private readonly bool[] _pendingRemoval;
    private readonly int[] _pendingRemovalIndices;
    private readonly uint[] _expectedStamps;
    private readonly SpatialEntry[] _snapshot;
    private readonly long[] _actorOrderKeys;
    private readonly VisibilityDelta[] _deltaBuffer;
    private int _pendingRemovalCount;
    private int _nextMapId = 1;
    private uint _expectedStamp;
    private long _observerSyncs;
    private long _entered;
    private long _left;
    private long _changed;
    private long _resyncs;
    private long _actorMismatches;
    private long _itemMismatches;
    private long _eventMismatches;
    private long _rejections;
    private long _authorityApplies;
    private long _authorityFallbacks;
    private long _authorityResyncs;
    private bool _authorityDegraded;
    private bool _disposed;

    public VisibilityGridShadowHost(
        VisibilityGridOptions options,
        MonsterTargetSearchOptions targetSearchOptions = null,
        MonsterPathfindingOptions pathfindingOptions = null,
        CombatPipelineOptions combatOptions = null,
        AoeSpatialOptions aoeOptions = null,
        CombatDomainEventOptions combatDomainEventOptions = null,
        ProjectileAuthorityOptions projectileOptions = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _targetSearchOptions = targetSearchOptions ?? MonsterTargetSearchOptions.Disabled;
        _registry = new EntityRegistry(options.MaxEntities);
        _grid = new ObserverGrid(
            options.MaxEntities,
            options.MaxEntities,
            options.MaxPendingDeltasPerObserver);
        _handles = new Dictionary<object, EntityId>(Math.Min(options.MaxEntities, 16_384), ReferenceEqualityComparer.Instance);
        _mapIds = new Dictionary<Envirnoment, int>(256, ReferenceEqualityComparer.Instance);
        _tracked = new TrackedVisibilityObject[options.MaxEntities];
        _pendingRemoval = new bool[options.MaxEntities];
        _pendingRemovalIndices = new int[options.MaxEntities];
        _expectedStamps = new uint[options.MaxEntities];
        _snapshot = new SpatialEntry[options.MaxEntities];
        _actorOrderKeys = new long[options.MaxEntities];
        _deltaBuffer = new VisibilityDelta[options.MaxPendingDeltasPerObserver];
        _targetCandidates = new SpatialEntry[Math.Min(options.MaxEntities, _targetSearchOptions.MaxCandidates)];
        _resolvedTargetCandidates = new TargetCandidate[_targetCandidates.Length];
        InitializeMonsterPathfinding(pathfindingOptions ?? MonsterPathfindingOptions.Disabled, options.MaxEntities);
        InitializeCombatPipeline(combatOptions ?? CombatPipelineOptions.Disabled);
        InitializeAoeSpatial(aoeOptions ?? AoeSpatialOptions.Disabled);
        InitializeCombatDomainEvents(combatDomainEventOptions ?? CombatDomainEventOptions.Disabled);
        InitializeProjectileAuthority(projectileOptions ?? ProjectileAuthorityOptions.Disabled);
    }

    public VisibilityGridRolloutMode Mode => _options.Mode;

    public VisibilityGridMetrics Metrics => new(
        Interlocked.Read(ref _observerSyncs),
        Interlocked.Read(ref _entered),
        Interlocked.Read(ref _left),
        Interlocked.Read(ref _changed),
        Interlocked.Read(ref _resyncs),
        Interlocked.Read(ref _actorMismatches),
        Interlocked.Read(ref _itemMismatches),
        Interlocked.Read(ref _eventMismatches),
        Interlocked.Read(ref _rejections),
        Interlocked.Read(ref _authorityApplies),
        Interlocked.Read(ref _authorityFallbacks),
        Interlocked.Read(ref _authorityResyncs));

    internal bool TryGetHandle(object value, out EntityId entity)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return _handles.TryGetValue(value, out entity) && _registry.IsAlive(entity);
            }
        }
    }

    internal bool QueryActors(
        SpatialActorQueryKind kind,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> actors,
        int legacyStart,
        int legacyCount,
        out int resultCount,
        SpatialActorQueryFilter filters = SpatialActorQueryFilter.Default,
        ISpatialActorMembership membership = null)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return QueryActorsLocked(
                    kind,
                    environment,
                    centerX,
                    centerY,
                    range,
                    actors,
                    legacyStart,
                    legacyCount,
                    out resultCount,
                    filters,
                    membership);
            }
        }
    }

    internal bool TrySubmitDelayedMagicProjectile(
        TBaseObject receiver,
        TBaseObject caster,
        int power,
        int packedTarget,
        int range,
        int targetObjectId,
        int scriptMagicId,
        int delayMilliseconds)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                return TrySubmitProjectileLocked(
                    receiver,
                    caster,
                    power,
                    packedTarget,
                    range,
                    targetObjectId,
                    scriptMagicId,
                    delayMilliseconds);
            }
        }
    }

    internal void AdvanceProjectileAuthority(ProjectileExecutionPhase phase, int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed) return;
                AdvanceProjectilesLocked(phase, currentTick);
            }
        }
    }

    public void NotifyUpsert(Envirnoment environment, int x, int y, CellType type, object value)
    {
        if (_disposed || !IsTrackedType(type) || environment == null || value == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_handles.TryGetValue(value, out EntityId handle))
                {
                    ref TrackedVisibilityObject tracked = ref _tracked[handle.Index];
                    tracked.Environment = environment;
                    tracked.X = x;
                    tracked.Y = y;
                    tracked.Type = type;
                    tracked.Active = true;
                    SpatialLayer layer = GetLayer(type, value);
                    uint factionMask = GetFactionMask(type, value);
                    bool updated = _grid.TryGetEntity(handle, out _)
                        ? _grid.TryUpdateEntity(handle, GetMapId(environment), x, y, layer, factionMask)
                        : _grid.TryAddEntity(ToEntry(handle, environment, x, y, type, value));
                    if (!updated)
                    {
                        RejectTracking();
                    }

                    return;
                }

                if (_registry.AliveCount >= _options.MaxEntities)
                {
                    RejectTracking();
                    return;
                }

                EntityId entity = _registry.Create();
                if ((uint)entity.Index >= (uint)_tracked.Length)
                {
                    _registry.Destroy(entity);
                    RejectTracking();
                    return;
                }

                _handles.Add(value, entity);
                _tracked[entity.Index] = new TrackedVisibilityObject(
                    value, environment, x, y, type, true, _nextTrackingOrder++);
                if (!_grid.TryAddEntity(ToEntry(entity, environment, x, y, type, value)))
                {
                    _handles.Remove(value);
                    _tracked[entity.Index] = default;
                    _registry.Destroy(entity);
                    RejectTracking();
                }
            }
        }
    }

    public void NotifyDelete(Envirnoment environment, int x, int y, CellType type, object value)
    {
        if (_disposed || !IsTrackedType(type) || value == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_handles.TryGetValue(value, out EntityId handle) ||
                    !_registry.IsAlive(handle))
                {
                    return;
                }

                ref TrackedVisibilityObject tracked = ref _tracked[handle.Index];
                if (tracked.Active)
                {
                    _grid.TryRemoveEntity(handle);
                    _grid.TryRemoveObserver(handle);
                    tracked.Active = false;
                }

                if (!_pendingRemoval[handle.Index])
                {
                    _pendingRemoval[handle.Index] = true;
                    _pendingRemovalIndices[_pendingRemovalCount++] = handle.Index;
                }
            }
        }
    }

    public void NotifySemanticChanged(TBaseObject actor)
    {
        if (_disposed || actor == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_handles.TryGetValue(actor, out EntityId handle) || !_registry.IsAlive(handle))
                {
                    return;
                }

                if (_grid.TryGetEntity(handle, out SpatialEntry entry))
                {
                    SpatialLayer layer = GetLayer(CellType.OS_MOVINGOBJECT, actor);
                    uint factionMask = GetFactionMask(CellType.OS_MOVINGOBJECT, actor);
                    if (entry.Layer != layer || entry.FactionMask != factionMask)
                    {
                        _grid.TryUpdateEntity(handle, entry.MapId, entry.X, entry.Y, layer, factionMask);
                    }
                    _grid.TryTouchEntity(handle);
                }
                _grid.TryTouchObserver(handle);
            }
        }
    }

    public bool TryApplyAuthority(TBaseObject observer, bool includeItems, bool includeEvents, bool excludeDeath)
    {
        if (_disposed || _options.Mode != VisibilityGridRolloutMode.Authority || observer?.m_PEnvir == null)
        {
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_authorityDegraded)
                {
                    Interlocked.Increment(ref _authorityFallbacks);
                    GameServerMetrics.PublishVisibilityGrid(Metrics);
                    return false;
                }

                SweepInactive();
                if (!TrySynchronizeObserver(observer, out EntityId observerHandle))
                {
                    Interlocked.Increment(ref _authorityFallbacks);
                    Reject();
                    return false;
                }

                bool requiresResync = false;
                while (true)
                {
                    VisibilityDeltaDrainResult result = _grid.Drain(observerHandle, _deltaBuffer);
                    for (int i = 0; i < result.WrittenCount; i++)
                    {
                        VisibilityDelta delta = _deltaBuffer[i];
                        CountDelta(delta.Kind);
                        object value = ResolveDeltaValue(delta);
                        if (value != null)
                        {
                            observer.ApplyVisibilityGridDelta(delta.Kind, value, delta.Entry, includeItems, includeEvents, excludeDeath);
                        }
                        _deltaBuffer[i] = default;
                    }

                    requiresResync |= result.RequiresResync;
                    if (result.RemainingCount == 0)
                    {
                        break;
                    }
                }

                if (requiresResync && !TryResynchronizeAuthority(observer, observerHandle, includeItems, includeEvents, excludeDeath))
                {
                    Interlocked.Increment(ref _authorityFallbacks);
                    Reject();
                    return false;
                }

                SweepInactive();
                Interlocked.Increment(ref _observerSyncs);
                Interlocked.Increment(ref _authorityApplies);
                GameServerMetrics.PublishVisibilityGrid(Metrics);
                return true;
            }
        }
    }

    public void CompareLegacy(TBaseObject observer, bool includeItems, bool includeEvents, bool excludeDeath)
    {
        if (_disposed || observer?.m_PEnvir == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                SweepInactive();
                if (!TrySynchronizeObserver(observer, out EntityId observerHandle))
                {
                    Reject();
                    return;
                }

                DrainObserver(observerHandle);
                VisibilitySnapshotResult result = _grid.CopyVisible(observerHandle, _snapshot);
                if (result.Truncated)
                {
                    Reject();
                    return;
                }

                Interlocked.Increment(ref _observerSyncs);
                CompareActors(observer, excludeDeath, result.WrittenCount);
                if (includeItems)
                {
                    CompareItems(observer, result.WrittenCount);
                }
                if (includeEvents)
                {
                    CompareEvents(observer, result.WrittenCount);
                }
                GameServerMetrics.PublishVisibilityGrid(Metrics);
            }
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        VisibilityGridBridge.Uninstall(this);
        MonsterTargetSearchBridge.Uninstall(this);
        DisposeMonsterPathfinding();
        DisposeCombatPipeline();
        DisposeAoeSpatial();
        DisposeCombatDomainEvents();
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 68, "GameSvr/Simulation/VisibilityGridShadowHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                DisposeProjectileAuthorityLocked();
                _disposed = true;
                _handles.Clear();
                _mapIds.Clear();
                GameServerMetrics.PublishVisibilityGrid(default);
                GameServerMetrics.PublishMonsterTargetSearch(default);
            }
        }
    }

    private void RejectTracking()
    {
        if (_options.Mode == VisibilityGridRolloutMode.Authority ||
            _targetSearchOptions.Mode == MonsterTargetSearchRolloutMode.Authority ||
            _pathfindingOptions.Mode == MonsterPathfindingRolloutMode.Authority)
        {
            _authorityDegraded = true;
        }
        if (_combatOptions.Mode == CombatPipelineRolloutMode.Authority)
        {
            _combatAuthorityDegraded = true;
        }
        if (_combatDomainEventOptions.Mode == CombatDomainEventRolloutMode.Authority)
        {
            _combatDomainEventAuthorityDegraded = true;
        }
        Reject();
    }

    private void Reject()
    {
        Interlocked.Increment(ref _rejections);
        GameServerMetrics.PublishVisibilityGrid(Metrics);
    }

    private void DrainObserver(EntityId observer)
    {
        while (true)
        {
            VisibilityDeltaDrainResult result = _grid.Drain(observer, _deltaBuffer);
            for (int i = 0; i < result.WrittenCount; i++)
            {
                CountDelta(_deltaBuffer[i].Kind);
                _deltaBuffer[i] = default;
            }

            if (result.RequiresResync)
            {
                Interlocked.Increment(ref _resyncs);
                _grid.AcknowledgeResync(observer);
                break;
            }

            if (result.RemainingCount == 0)
            {
                break;
            }
        }
    }

    private void CountDelta(VisibilityDeltaKind kind)
    {
        switch (kind)
        {
            case VisibilityDeltaKind.Entered:
                Interlocked.Increment(ref _entered);
                break;
            case VisibilityDeltaKind.Left:
                Interlocked.Increment(ref _left);
                break;
            case VisibilityDeltaKind.Changed:
                Interlocked.Increment(ref _changed);
                break;
        }
    }

    private bool TrySynchronizeObserver(TBaseObject observer, out EntityId observerHandle)
    {
        if (!_handles.TryGetValue(observer, out observerHandle) ||
            !_registry.IsAlive(observerHandle) ||
            !_tracked[observerHandle.Index].Active)
        {
            return false;
        }

        var registration = new ObserverRegistration(
            observerHandle,
            GetMapId(observer.m_PEnvir),
            observer.m_nCurrX,
            observer.m_nCurrY,
            observer.m_nViewRange,
            SpatialLayer.Monster | SpatialLayer.Player | SpatialLayer.GroundItem | SpatialLayer.MagicEffect);
        return _grid.TryGetObserver(observerHandle, out _)
            ? _grid.TryUpdateObserver(registration)
            : _grid.TryAddObserver(registration);
    }

    private object ResolveDeltaValue(in VisibilityDelta delta)
    {
        if (delta.Kind != VisibilityDeltaKind.Left && TryResolve(delta.Entry.Entity, out object active))
        {
            return active;
        }

        int index = delta.Entry.Entity.Index;
        return (uint)index < (uint)_tracked.Length ? _tracked[index].Value : null;
    }

    private bool TryResynchronizeAuthority(
        TBaseObject observer,
        EntityId observerHandle,
        bool includeItems,
        bool includeEvents,
        bool excludeDeath)
    {
        VisibilitySnapshotResult result = _grid.CopyVisible(observerHandle, _snapshot);
        if (result.Truncated)
        {
            return false;
        }

        observer.BeginVisibilityGridResync(includeItems, includeEvents);
        for (int i = 0; i < result.WrittenCount; i++)
        {
            SpatialEntry entry = _snapshot[i];
            if (TryResolve(entry.Entity, out object value))
            {
                observer.ApplyVisibilityGridDelta(VisibilityDeltaKind.Changed, value, entry, includeItems, includeEvents, excludeDeath);
            }
        }
        observer.CompleteVisibilityGridResync(includeItems, includeEvents);
        _grid.AcknowledgeResync(observerHandle);
        Interlocked.Increment(ref _resyncs);
        Interlocked.Increment(ref _authorityResyncs);
        return true;
    }

    private void CompareActors(TBaseObject observer, bool excludeDeath, int snapshotCount)
    {
        uint stamp = BeginExpectedPass();
        int expectedCount = 0;
        for (int i = 0; i < observer.m_VisibleActors.Count; i++)
        {
            TBaseObject value = observer.m_VisibleActors[i]?.BaseObject;
            if (value == null)
            {
                continue;
            }

            expectedCount++;
            if (_handles.TryGetValue(value, out EntityId handle))
            {
                _expectedStamps[handle.Index] = stamp;
            }
        }

        int actualCount = 0;
        int matchedCount = 0;
        for (int i = 0; i < snapshotCount; i++)
        {
            SpatialEntry entry = _snapshot[i];
            if (!TryResolve(entry.Entity, out object value) ||
                value is not TBaseObject candidate ||
                !IsActorCandidate(observer, candidate, excludeDeath))
            {
                continue;
            }

            actualCount++;
            if (_expectedStamps[entry.Entity.Index] == stamp)
            {
                matchedCount++;
            }
        }

        if (expectedCount != actualCount || matchedCount != actualCount)
        {
            Interlocked.Increment(ref _actorMismatches);
        }
    }

    private void CompareItems(TBaseObject observer, int snapshotCount)
    {
        uint stamp = BeginExpectedPass();
        int expectedCount = 0;
        for (int i = 0; i < observer.m_VisibleItems.Count; i++)
        {
            MapItem value = observer.m_VisibleItems[i]?.MapItem;
            if (value == null)
            {
                continue;
            }

            expectedCount++;
            if (_handles.TryGetValue(value, out EntityId handle))
            {
                _expectedStamps[handle.Index] = stamp;
            }
        }

        int actualCount = 0;
        int matchedCount = 0;
        for (int i = 0; i < snapshotCount; i++)
        {
            SpatialEntry entry = _snapshot[i];
            if (!TryResolve(entry.Entity, out object value) || value is not MapItem)
            {
                continue;
            }

            actualCount++;
            if (_expectedStamps[entry.Entity.Index] == stamp)
            {
                matchedCount++;
            }
        }

        if (expectedCount != actualCount || matchedCount != actualCount)
        {
            Interlocked.Increment(ref _itemMismatches);
        }
    }

    private void CompareEvents(TBaseObject observer, int snapshotCount)
    {
        uint stamp = BeginExpectedPass();
        int expectedCount = 0;
        for (int i = 0; i < observer.m_VisibleEvents.Count; i++)
        {
            Event value = observer.m_VisibleEvents[i];
            if (value == null)
            {
                continue;
            }

            expectedCount++;
            if (_handles.TryGetValue(value, out EntityId handle))
            {
                _expectedStamps[handle.Index] = stamp;
            }
        }

        int actualCount = 0;
        int matchedCount = 0;
        for (int i = 0; i < snapshotCount; i++)
        {
            SpatialEntry entry = _snapshot[i];
            if (!TryResolve(entry.Entity, out object value) || value is not Event)
            {
                continue;
            }

            actualCount++;
            if (_expectedStamps[entry.Entity.Index] == stamp)
            {
                matchedCount++;
            }
        }

        if (expectedCount != actualCount || matchedCount != actualCount)
        {
            Interlocked.Increment(ref _eventMismatches);
        }
    }

    private static bool IsActorCandidate(TBaseObject observer, TBaseObject candidate, bool excludeDeath) =>
        observer.IsVisibilityGridActorCandidate(candidate, excludeDeath);

    private bool TryResolve(EntityId entity, out object value)
    {
        if (_registry.IsAlive(entity) &&
            (uint)entity.Index < (uint)_tracked.Length &&
            _tracked[entity.Index].Active &&
            _tracked[entity.Index].Value != null)
        {
            value = _tracked[entity.Index].Value;
            return true;
        }

        value = null;
        return false;
    }

    private void SweepInactive()
    {
        int removalCount = _pendingRemovalCount;
        _pendingRemovalCount = 0;
        for (int i = 0; i < removalCount; i++)
        {
            int index = _pendingRemovalIndices[i];
            _pendingRemoval[index] = false;
            ref TrackedVisibilityObject tracked = ref _tracked[index];
            if (tracked.Active || tracked.Value == null)
            {
                continue;
            }

            EntityId handle = _handles.GetValueOrDefault(tracked.Value);
            if (handle.IsValid && handle.Index == index && _grid.IsEntityReferenced(handle))
            {
                _pendingRemoval[index] = true;
                _pendingRemovalIndices[_pendingRemovalCount++] = index;
                continue;
            }

            if (handle.IsValid && handle.Index == index)
            {
                _handles.Remove(tracked.Value);
                _registry.Destroy(handle);
            }
            tracked = default;
        }

    }

    private uint BeginExpectedPass()
    {
        _expectedStamp++;
        if (_expectedStamp != 0)
        {
            return _expectedStamp;
        }

        Array.Clear(_expectedStamps);
        _expectedStamp = 1;
        return _expectedStamp;
    }

    internal int GetMapId(Envirnoment environment)
    {
        if (_mapIds.TryGetValue(environment, out int mapId))
        {
            return mapId;
        }

        mapId = _nextMapId++;
        _mapIds.Add(environment, mapId);
        return mapId;
    }

    private SpatialEntry ToEntry(
        EntityId entity,
        Envirnoment environment,
        int x,
        int y,
        CellType type,
        object value) =>
        new(
            entity,
            GetExternalObjectId(value),
            GetMapId(environment),
            x,
            y,
            GetLayer(type, value),
            GetFactionMask(type, value));

    private static SpatialLayer GetLayer(CellType type, object value) => type switch
    {
        CellType.OS_MOVINGOBJECT when value is TBaseObject actor && actor.m_btRaceServer == Grobal2.RC_PLAYOBJECT => SpatialLayer.Player,
        CellType.OS_MOVINGOBJECT => SpatialLayer.Monster,
        CellType.OS_ITEMOBJECT => SpatialLayer.GroundItem,
        CellType.OS_EVENTOBJECT => SpatialLayer.MagicEffect,
        _ => SpatialLayer.DynamicObstacle
    };

    private static uint GetFactionMask(CellType type, object value)
    {
        if (type != CellType.OS_MOVINGOBJECT || value is not TBaseObject actor)
        {
            return 0;
        }

        if (actor.m_btRaceServer == Grobal2.RC_PLAYOBJECT)
        {
            return MonsterTargetFaction.Player;
        }

        if (actor.m_btRaceServer >= Grobal2.RC_NPC &&
            actor.m_btRaceServer <= Grobal2.RC_PEACENPC)
        {
            return MonsterTargetFaction.PassiveNpc;
        }

        return actor.m_Master != null
            ? MonsterTargetFaction.PlayerOwned
            : MonsterTargetFaction.Creature;
    }

    private static int GetExternalObjectId(object value) => value switch
    {
        TBaseObject actor => actor.ObjectId,
        MapItem item => item.Id,
        Event mapEvent => mapEvent.Id,
        _ => 0
    };

    private static bool IsTrackedType(CellType type) =>
        type is CellType.OS_MOVINGOBJECT or CellType.OS_ITEMOBJECT or CellType.OS_EVENTOBJECT;

    private struct TrackedVisibilityObject
    {
        public TrackedVisibilityObject(
            object value,
            Envirnoment environment,
            int x,
            int y,
            CellType type,
            bool active,
            long trackingOrder)
        {
            Value = value;
            Environment = environment;
            X = x;
            Y = y;
            Type = type;
            Active = active;
            TrackingOrder = trackingOrder;
        }

        public object Value;
        public Envirnoment Environment;
        public int X;
        public int Y;
        public CellType Type;
        public bool Active;
        public long TrackingOrder;
    }
}

internal static partial class VisibilityGridBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool IsAuthorityEnabled =>
        Volatile.Read(ref _host)?.Mode == VisibilityGridRolloutMode.Authority;

    public static bool IsShadowEnabled =>
        Volatile.Read(ref _host)?.Mode == VisibilityGridRolloutMode.Shadow;

    public static void NotifyUpsert(Envirnoment environment, int x, int y, CellType type, object value) =>
        Volatile.Read(ref _host)?.NotifyUpsert(environment, x, y, type, value);

    public static void NotifyDelete(Envirnoment environment, int x, int y, CellType type, object value) =>
        Volatile.Read(ref _host)?.NotifyDelete(environment, x, y, type, value);

    public static void NotifySemanticChanged(TBaseObject actor) =>
        Volatile.Read(ref _host)?.NotifySemanticChanged(actor);

    public static bool TryApplyAuthority(TBaseObject observer, bool includeItems, bool includeEvents, bool excludeDeath) =>
        Volatile.Read(ref _host)?.TryApplyAuthority(observer, includeItems, includeEvents, excludeDeath) == true;

    public static void CompareLegacy(TBaseObject observer, bool includeItems, bool includeEvents, bool excludeDeath) =>
        Volatile.Read(ref _host)?.CompareLegacy(observer, includeItems, includeEvents, excludeDeath);
}
