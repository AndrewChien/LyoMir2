using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum MonsterPathfindingRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record MonsterPathfindingOptions(
    MonsterPathfindingRolloutMode Mode,
    int RequestCapacity,
    int ResultCapacity,
    int BatchSize,
    int CacheCapacity,
    int MaxExpandedNodes,
    int MaxMapSnapshots,
    int RequestTimeoutMilliseconds,
    bool StartWorker = true)
{
    public static MonsterPathfindingOptions Disabled { get; } = new(
        MonsterPathfindingRolloutMode.Disabled, 2_048, 2_048, 64, 2_048, 4_096, 256, 1_000, false);

    public static MonsterPathfindingOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_MONSTER_PATHFINDING_MODE") ?? string.Empty;
        MonsterPathfindingRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => MonsterPathfindingRolloutMode.Shadow,
            "AUTHORITY" => MonsterPathfindingRolloutMode.Authority,
            _ => MonsterPathfindingRolloutMode.Disabled
        };

        int requests = ReadBoundedInt("LYOMIR_MONSTER_PATH_REQUEST_CAPACITY", 2_048, 16, 65_536);
        int results = ReadBoundedInt("LYOMIR_MONSTER_PATH_RESULT_CAPACITY", 2_048, 16, 65_536);
        return new MonsterPathfindingOptions(
            mode,
            requests,
            results,
            ReadBoundedInt("LYOMIR_MONSTER_PATH_BATCH_SIZE", 64, 1, Math.Min(1_024, requests)),
            ReadBoundedInt("LYOMIR_MONSTER_PATH_CACHE_CAPACITY", 2_048, 16, 65_536),
            ReadBoundedInt("LYOMIR_MONSTER_PATH_MAX_EXPANDED_NODES", 4_096, 64, 65_536),
            ReadBoundedInt("LYOMIR_MONSTER_PATH_MAX_MAP_SNAPSHOTS", 256, 1, 4_096),
            ReadBoundedInt("LYOMIR_MONSTER_PATH_TIMEOUT_MS", 1_000, 50, 30_000));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct MonsterPathfindingMetrics(
    long RequestsAccepted,
    long RequestsRejected,
    long BatchesProcessed,
    long Searches,
    long CacheHits,
    long PathsFound,
    long PathsNotFound,
    long ResultsDropped,
    long NodesExpanded,
    long AuthorityApplied,
    long AuthorityWaits,
    long LegacyFallbacks,
    long GenerationRejects,
    long MapVersionRejects,
    long PositionRejects,
    long Timeouts,
    long SnapshotRebuilds,
    long SnapshotRejections);

internal sealed partial class VisibilityGridShadowHost
{
    private MonsterPathfindingOptions _pathfindingOptions = MonsterPathfindingOptions.Disabled;
    private BoundedPathfindingService _pathfindingService;
    private Dictionary<Envirnoment, NavigationMapCache> _navigationMaps;
    private PathActorState[] _pathActorStates = Array.Empty<PathActorState>();
    private uint _nextPathRequestId;
    private long _pathAuthorityApplied;
    private long _pathAuthorityWaits;
    private long _pathLegacyFallbacks;
    private long _pathGenerationRejects;
    private long _pathMapVersionRejects;
    private long _pathPositionRejects;
    private long _pathTimeouts;
    private long _pathSnapshotRebuilds;
    private long _pathSnapshotRejections;

    internal MonsterPathfindingRolloutMode PathfindingMode => _pathfindingOptions.Mode;

    internal MonsterPathfindingMetrics PathfindingMetrics
    {
        get
        {
            BoundedPathfindingMetrics service = _pathfindingService?.Metrics ?? default;
            return new MonsterPathfindingMetrics(
                service.RequestsAccepted,
                service.RequestsRejected,
                service.BatchesProcessed,
                service.Searches,
                service.CacheHits,
                service.PathsFound,
                service.PathsNotFound,
                service.ResultsDropped,
                service.NodesExpanded,
                Interlocked.Read(ref _pathAuthorityApplied),
                Interlocked.Read(ref _pathAuthorityWaits),
                Interlocked.Read(ref _pathLegacyFallbacks),
                Interlocked.Read(ref _pathGenerationRejects),
                Interlocked.Read(ref _pathMapVersionRejects),
                Interlocked.Read(ref _pathPositionRejects),
                Interlocked.Read(ref _pathTimeouts),
                Interlocked.Read(ref _pathSnapshotRebuilds),
                Interlocked.Read(ref _pathSnapshotRejections));
        }
    }

    private void InitializeMonsterPathfinding(MonsterPathfindingOptions options, int maxEntities)
    {
        _pathfindingOptions = options ?? MonsterPathfindingOptions.Disabled;
        _pathActorStates = new PathActorState[maxEntities];
        _navigationMaps = new Dictionary<Envirnoment, NavigationMapCache>(
            Math.Min(_pathfindingOptions.MaxMapSnapshots, 256),
            ReferenceEqualityComparer.Instance);
        if (_pathfindingOptions.Mode != MonsterPathfindingRolloutMode.Disabled)
        {
            _pathfindingService = new BoundedPathfindingService(
                _pathfindingOptions.RequestCapacity,
                _pathfindingOptions.ResultCapacity,
                _pathfindingOptions.BatchSize,
                _pathfindingOptions.CacheCapacity,
                _pathfindingOptions.MaxExpandedNodes,
                _pathfindingOptions.StartWorker);
        }
    }

    internal bool TryMoveMonsterWithPathfinding(AnimalObject monster, int targetX, int targetY)
    {
        if (_pathfindingOptions.Mode == MonsterPathfindingRolloutMode.Disabled || _disposed ||
            monster?.m_PEnvir?.SpatialLayers == null || _pathfindingService == null)
        {
            return false;
        }

        byte direction = 0;
        bool apply = false;
        bool handled = false;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 65, "GameSvr/Simulation/MonsterPathfindingBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                DrainPathfindingResults();
                if (_authorityDegraded || !_handles.TryGetValue(monster, out EntityId entity) || !_registry.IsAlive(entity) ||
                    !_mapIds.TryGetValue(monster.m_PEnvir, out int mapId))
                {
                    PathFallback();
                    return false;
                }

                ref PathActorState state = ref _pathActorStates[entity.Index];
                int now = HUtil32.GetTickCount();
                if (state.Pending && unchecked(now - state.SubmittedTick) >= _pathfindingOptions.RequestTimeoutMilliseconds)
                {
                    state = default;
                    Interlocked.Increment(ref _pathTimeouts);
                }

                long mapVersion = monster.m_PEnvir.SpatialLayers.NavigationVersion;
                if (state.HasResult)
                {
                    if (Matches(state, entity, monster.m_PEnvir, mapId, mapVersion,
                        monster.m_nCurrX, monster.m_nCurrY, targetX, targetY))
                    {
                        bool found = state.Result.Found;
                        direction = state.Result.Direction;
                        state = default;
                        if (found && _pathfindingOptions.Mode == MonsterPathfindingRolloutMode.Authority)
                        {
                            apply = true;
                            handled = true;
                        }
                        else if (!found)
                        {
                            PathFallback();
                        }
                    }
                    else
                    {
                        state = default;
                        Interlocked.Increment(ref _pathPositionRejects);
                    }
                }

                if (!apply)
                {
                    if (state.Pending && Matches(state, entity, monster.m_PEnvir, mapId, mapVersion,
                        monster.m_nCurrX, monster.m_nCurrY, targetX, targetY))
                    {
                        if (_pathfindingOptions.Mode == MonsterPathfindingRolloutMode.Authority)
                        {
                            Interlocked.Increment(ref _pathAuthorityWaits);
                            handled = true;
                        }
                    }
                    else
                    {
                        if (state.Pending) state = default;
                        if (TryGetNavigationSnapshot(monster.m_PEnvir, mapId, out PathNavigationSnapshot navigation))
                        {
                            uint requestId = NextPathRequestId();
                            var request = new PathfindingRequest(
                                entity,
                                requestId,
                                navigation,
                                monster.m_nCurrX,
                                monster.m_nCurrY,
                                targetX,
                                targetY);
                            if (_pathfindingService.TryEnqueue(request))
                            {
                                state = new PathActorState(
                                    entity,
                                    requestId,
                                    monster.m_PEnvir,
                                    mapId,
                                    navigation.MapVersion,
                                    monster.m_nCurrX,
                                    monster.m_nCurrY,
                                    targetX,
                                    targetY,
                                    now,
                                    true,
                                    false,
                                    default);
                                if (_pathfindingOptions.Mode == MonsterPathfindingRolloutMode.Authority)
                                {
                                    Interlocked.Increment(ref _pathAuthorityWaits);
                                    handled = true;
                                }
                            }
                            else
                            {
                                PathFallback();
                            }
                        }
                        else
                        {
                            PathFallback();
                        }
                    }
                }
                PublishPathfindingMetrics();
            }
        }

        if (apply)
        {
            monster.WalkTo(direction, false);
            Interlocked.Increment(ref _pathAuthorityApplied);
            PublishPathfindingMetrics();
        }
        return handled;
    }

    internal int ProcessPathfindingBatchForTests() => _pathfindingService?.ProcessBatchForTests() ?? 0;

    private void DrainPathfindingResults()
    {
        while (_pathfindingService.TryDequeueResult(out PathfindingResult result))
        {
            if ((uint)result.Entity.Index >= (uint)_pathActorStates.Length ||
                !_registry.IsAlive(result.Entity) ||
                !TryResolve(result.Entity, out object value) ||
                value is not AnimalObject monster)
            {
                Interlocked.Increment(ref _pathGenerationRejects);
                continue;
            }

            ref PathActorState state = ref _pathActorStates[result.Entity.Index];
            if (!state.Pending || state.Entity != result.Entity || state.RequestId != result.RequestId)
            {
                Interlocked.Increment(ref _pathGenerationRejects);
                continue;
            }
            if (!ReferenceEquals(monster.m_PEnvir, state.Environment) ||
                result.MapId != state.MapId ||
                monster.m_PEnvir?.SpatialLayers == null ||
                monster.m_PEnvir.SpatialLayers.NavigationVersion != result.MapVersion)
            {
                state = default;
                Interlocked.Increment(ref _pathMapVersionRejects);
                continue;
            }
            if (monster.m_nCurrX != result.StartX || monster.m_nCurrY != result.StartY ||
                state.TargetX != result.TargetX || state.TargetY != result.TargetY)
            {
                state = default;
                Interlocked.Increment(ref _pathPositionRejects);
                continue;
            }

            state.Pending = false;
            state.HasResult = true;
            state.Result = result;
        }
    }

    private bool TryGetNavigationSnapshot(
        Envirnoment environment,
        int mapId,
        out PathNavigationSnapshot snapshot)
    {
        LayeredSpatialCellIndex layers = environment.SpatialLayers;
        long requestedVersion = layers.NavigationVersion;
        if (_navigationMaps.TryGetValue(environment, out NavigationMapCache cached) &&
            cached.Snapshot.MapVersion == requestedVersion)
        {
            snapshot = cached.Snapshot;
            return true;
        }
        if (cached == null && _navigationMaps.Count >= _pathfindingOptions.MaxMapSnapshots)
        {
            Interlocked.Increment(ref _pathSnapshotRejections);
            snapshot = default;
            return false;
        }

        byte[] walkability = new byte[layers.CellCount];
        if (!layers.TryCopyNavigationWalkability(walkability, out long copiedVersion))
        {
            Interlocked.Increment(ref _pathSnapshotRejections);
            snapshot = default;
            return false;
        }

        snapshot = new PathNavigationSnapshot(
            mapId,
            copiedVersion,
            layers.Width,
            layers.Height,
            walkability);
        _navigationMaps[environment] = new NavigationMapCache(snapshot);
        Interlocked.Increment(ref _pathSnapshotRebuilds);
        return true;
    }

    private uint NextPathRequestId()
    {
        _nextPathRequestId++;
        if (_nextPathRequestId == 0) _nextPathRequestId = 1;
        return _nextPathRequestId;
    }

    private static bool Matches(
        in PathActorState state,
        EntityId entity,
        Envirnoment environment,
        int mapId,
        long mapVersion,
        int startX,
        int startY,
        int targetX,
        int targetY) =>
        state.Entity == entity && ReferenceEquals(state.Environment, environment) &&
        state.MapId == mapId && state.MapVersion == mapVersion &&
        state.StartX == startX && state.StartY == startY &&
        state.TargetX == targetX && state.TargetY == targetY;

    private void PathFallback()
    {
        Interlocked.Increment(ref _pathLegacyFallbacks);
        PublishPathfindingMetrics();
    }

    private void PublishPathfindingMetrics() =>
        GameServerMetrics.PublishMonsterPathfinding(PathfindingMetrics);

    private void DisposeMonsterPathfinding()
    {
        MonsterPathfindingBridge.Uninstall(this);
        BoundedPathfindingService service = _pathfindingService;
        _pathfindingService = null;
        service?.Dispose();
        _navigationMaps?.Clear();
        GameServerMetrics.PublishMonsterPathfinding(default);
    }

    private sealed record NavigationMapCache(PathNavigationSnapshot Snapshot);

    private struct PathActorState
    {
        public PathActorState(
            EntityId entity,
            uint requestId,
            Envirnoment environment,
            int mapId,
            long mapVersion,
            int startX,
            int startY,
            int targetX,
            int targetY,
            int submittedTick,
            bool pending,
            bool hasResult,
            PathfindingResult result)
        {
            Entity = entity;
            RequestId = requestId;
            Environment = environment;
            MapId = mapId;
            MapVersion = mapVersion;
            StartX = startX;
            StartY = startY;
            TargetX = targetX;
            TargetY = targetY;
            SubmittedTick = submittedTick;
            Pending = pending;
            HasResult = hasResult;
            Result = result;
        }

        public EntityId Entity;
        public uint RequestId;
        public Envirnoment Environment;
        public int MapId;
        public long MapVersion;
        public int StartX;
        public int StartY;
        public int TargetX;
        public int TargetY;
        public int SubmittedTick;
        public bool Pending;
        public bool HasResult;
        public PathfindingResult Result;
    }
}

internal static class MonsterPathfindingBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryMove(AnimalObject monster, int targetX, int targetY) =>
        Volatile.Read(ref _host)?.TryMoveMonsterWithPathfinding(monster, targetX, targetY) ?? false;
}
