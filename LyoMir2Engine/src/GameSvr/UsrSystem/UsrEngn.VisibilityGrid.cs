namespace GameSvr;

using GameSvr.Simulation;

public partial class UserEngine
{
    private readonly VisibilityGridOptions _visibilityGridOptions = VisibilityGridOptions.FromEnvironment();
    private readonly MonsterTargetSearchOptions _monsterTargetSearchOptions = MonsterTargetSearchOptions.FromEnvironment();
    private readonly MonsterPathfindingOptions _monsterPathfindingOptions = MonsterPathfindingOptions.FromEnvironment();
    private readonly CombatPipelineOptions _combatPipelineOptions = CombatPipelineOptions.FromEnvironment();
    private readonly AoeSpatialOptions _aoeSpatialOptions = AoeSpatialOptions.FromEnvironment();
    private readonly CombatDomainEventOptions _combatDomainEventOptions = CombatDomainEventOptions.FromEnvironment();
    private readonly ProjectileAuthorityOptions _projectileAuthorityOptions = ProjectileAuthorityOptions.FromEnvironment();
    private VisibilityGridShadowHost _visibilityGridHost;
    private readonly int _visibilityMapMaintenanceCellsPerTick = ReadVisibilityMapMaintenanceBudget();
    private readonly List<TBaseObject> _unifiedActorBroadcastBuffer = new(256);
    private int _unifiedActorBroadcastBufferInUse;

    internal VisibilityGridMetrics VisibilityMetrics => _visibilityGridHost?.Metrics ?? default;

    internal UnifiedActorSpatialMetrics UnifiedActorSpatialMetrics =>
        _visibilityGridHost?.ActorSpatialMetrics ?? default;

    internal MonsterTargetSearchMetrics MonsterTargetMetrics =>
        _visibilityGridHost?.TargetSearchMetrics ?? default;

    internal MonsterPathfindingMetrics MonsterPathfindingMetrics =>
        _visibilityGridHost?.PathfindingMetrics ?? default;

    internal CombatPipelineMetrics CombatPipelineMetrics =>
        _visibilityGridHost?.CombatMetrics ?? default;

    internal AoeSpatialMetrics AoeSpatialMetrics =>
        _visibilityGridHost?.AoeMetrics ?? default;

    internal CombatDomainEventMetrics CombatDomainEventMetrics =>
        _visibilityGridHost?.CombatDomainMetrics ?? default;

    internal ProjectileAuthorityMetrics ProjectileMetrics =>
        _visibilityGridHost?.ProjectileMetrics ?? default;

    private void InitializeVisibilityGrid()
    {
        if (_visibilityGridOptions.Mode == VisibilityGridRolloutMode.Disabled &&
            _monsterTargetSearchOptions.Mode == MonsterTargetSearchRolloutMode.Disabled &&
            _monsterPathfindingOptions.Mode == MonsterPathfindingRolloutMode.Disabled &&
            _combatPipelineOptions.Mode == CombatPipelineRolloutMode.Disabled &&
            _aoeSpatialOptions.Mode == AoeSpatialRolloutMode.Disabled &&
            _combatDomainEventOptions.Mode == CombatDomainEventRolloutMode.Disabled &&
            _projectileAuthorityOptions.Mode == ProjectileAuthorityMode.Disabled)
        {
            return;
        }

        _visibilityGridHost = new VisibilityGridShadowHost(
            _visibilityGridOptions,
            _monsterTargetSearchOptions,
            _monsterPathfindingOptions,
            _combatPipelineOptions,
            _aoeSpatialOptions,
            _combatDomainEventOptions,
            _projectileAuthorityOptions);
        VisibilityGridBridge.Install(_visibilityGridHost);
        MonsterTargetSearchBridge.Install(_visibilityGridHost);
        MonsterPathfindingBridge.Install(_visibilityGridHost);
        CombatPipelineBridge.Install(_visibilityGridHost);
        AoeSpatialBridge.Install(_visibilityGridHost);
        CombatDomainEventBridge.Install(_visibilityGridHost);
        ProjectileAuthorityBridge.Install(_visibilityGridHost);
    }

    private void DrainCombatPipeline()
    {
        _visibilityGridHost?.DrainCombatPipelineBoundary();
        _visibilityGridHost?.DrainCombatDomainEventBoundary();
    }

    private void AdvanceProjectileAuthority(ProjectileExecutionPhase phase)
    {
        _visibilityGridHost?.AdvanceProjectileAuthority(
            phase,
            WorldTickSnapshotContext.Current.TickCount);
    }

    private void ProcessVisibilityMapMaintenance()
    {
        if (!VisibilityGridBridge.IsAuthorityEnabled || M2Share.MapManager == null)
        {
            return;
        }

        M2Share.MapManager.ProcessExpiredCellObjects(
            _visibilityMapMaintenanceCellsPerTick,
            WorldTickSnapshotContext.Current.TickCount,
            WorldTickSnapshotContext.Current.ClearDropOnFloorItemTime);
    }

    private bool TryProcessCryCrySpatial(
        short ident,
        Envirnoment environment,
        int x,
        int y,
        int range,
        byte foreground,
        byte background,
        string message)
    {
        if (environment == null || range < 0 ||
            (!VisibilityGridBridge.IsAuthorityEnabled && !VisibilityGridBridge.IsShadowEnabled) ||
            Interlocked.CompareExchange(ref _unifiedActorBroadcastBufferInUse, 1, 0) != 0)
        {
            return false;
        }

        List<TBaseObject> candidates = _unifiedActorBroadcastBuffer;
        candidates.Clear();
        try
        {
            SpatialActorQueryFilter filters =
                SpatialActorQueryFilter.ExcludeGhost | SpatialActorQueryFilter.StrictRange;
            if (VisibilityGridBridge.IsAuthorityEnabled)
            {
                if (!VisibilityGridBridge.TryCollectActors(
                        SpatialActorQueryKind.Player,
                        environment,
                        x,
                        y,
                        range,
                        candidates,
                        out _,
                        filters,
                        _playerSpatialMembers))
                {
                    return false;
                }

                for (int index = 0; index < candidates.Count; index++)
                {
                    TBaseObject actor = candidates[index];
                    if (actor.m_boBanShout)
                    {
                        actor.SendMsg(null, ident, 0, foreground, background, 0, message);
                    }
                }
                return true;
            }

            for (int index = 0; index < m_PlayObjectList.Count; index++)
            {
                TPlayObject player = m_PlayObjectList[index];
                if (!player.m_boGhost && player.m_PEnvir == environment &&
                    Math.Abs(player.m_nCurrX - x) < range && Math.Abs(player.m_nCurrY - y) < range)
                {
                    candidates.Add(player);
                    if (player.m_boBanShout)
                    {
                        player.SendMsg(null, ident, 0, foreground, background, 0, message);
                    }
                }
            }
            VisibilityGridBridge.ObserveActors(
                SpatialActorQueryKind.Player,
                environment,
                x,
                y,
                range,
                candidates,
                0,
                candidates.Count,
                filters,
                _playerSpatialMembers);
            return true;
        }
        finally
        {
            candidates.Clear();
            Volatile.Write(ref _unifiedActorBroadcastBufferInUse, 0);
        }
    }

    internal int GetMapRangePlayersForSpatialAction(
        Envirnoment environment,
        int x,
        int y,
        int range,
        IList<TBaseObject> destination,
        SpatialActorQueryFilter filters)
    {
        if (environment == null || range < 0) return 0;
        if (VisibilityGridBridge.TryCollectActors(
                SpatialActorQueryKind.Player,
                environment,
                x,
                y,
                range,
                destination,
                out int spatialResult,
                filters,
                _playerSpatialMembers))
        {
            return spatialResult;
        }

        int start = destination?.Count ?? 0;
        int result = 0;
        bool strict = (filters & SpatialActorQueryFilter.StrictRange) != 0;
        for (int index = 0; index < m_PlayObjectList.Count; index++)
        {
            TPlayObject player = m_PlayObjectList[index];
            if (player.m_PEnvir != environment ||
                ((filters & SpatialActorQueryFilter.ExcludeDeath) != 0 && player.m_boDeath) ||
                ((filters & SpatialActorQueryFilter.ExcludeGhost) != 0 && player.m_boGhost))
            {
                continue;
            }

            int deltaX = Math.Abs(player.m_nCurrX - x);
            int deltaY = Math.Abs(player.m_nCurrY - y);
            if (strict ? deltaX >= range || deltaY >= range : deltaX > range || deltaY > range) continue;
            destination?.Add(player);
            result++;
        }
        VisibilityGridBridge.ObserveActors(
            SpatialActorQueryKind.Player,
            environment,
            x,
            y,
            range,
            destination,
            start,
            result,
            filters,
            _playerSpatialMembers);
        return result;
    }

    private static int ReadVisibilityMapMaintenanceBudget()
    {
        const int fallback = 2_048;
        string value = Environment.GetEnvironmentVariable("LYOMIR_VISIBILITY_MAP_MAINTENANCE_CELLS_PER_TICK");
        return int.TryParse(value, out int parsed) && parsed >= 64 && parsed <= 65_536
            ? parsed
            : fallback;
    }

    private void DisposeVisibilityGrid()
    {
        _visibilityGridHost?.Dispose();
        _visibilityGridHost = null;
    }
}
