using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum SpatialActorQueryKind : byte
{
    SpawnedMonster = 1,
    Player = 2,
    Merchant = 3,
    QuestNpc = 4
}

[Flags]
internal enum SpatialActorQueryFilter : byte
{
    None = 0,
    ExcludeDeath = 1 << 0,
    ExcludeGhost = 1 << 1,
    StrictRange = 1 << 2,
    Default = ExcludeDeath | ExcludeGhost
}

internal readonly record struct UnifiedActorSpatialMetrics(
    long Queries,
    long Candidates,
    long Results,
    long AuthorityApplies,
    long AuthorityFallbacks,
    long ShadowChecks,
    long ShadowMismatches);

internal sealed partial class VisibilityGridShadowHost
{
    private const int MaximumUnifiedActorQueryRange = 4_096;
    private long _nextTrackingOrder;
    private long _actorSpatialQueries;
    private long _actorSpatialCandidates;
    private long _actorSpatialResults;
    private long _actorSpatialAuthorityApplies;
    private long _actorSpatialAuthorityFallbacks;
    private long _actorSpatialShadowChecks;
    private long _actorSpatialShadowMismatches;

    internal UnifiedActorSpatialMetrics ActorSpatialMetrics => new(
        Interlocked.Read(ref _actorSpatialQueries),
        Interlocked.Read(ref _actorSpatialCandidates),
        Interlocked.Read(ref _actorSpatialResults),
        Interlocked.Read(ref _actorSpatialAuthorityApplies),
        Interlocked.Read(ref _actorSpatialAuthorityFallbacks),
        Interlocked.Read(ref _actorSpatialShadowChecks),
        Interlocked.Read(ref _actorSpatialShadowMismatches));

    private bool QueryActorsLocked(
        SpatialActorQueryKind kind,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> actors,
        int legacyStart,
        int legacyCount,
        out int resultCount,
        SpatialActorQueryFilter filters,
        ISpatialActorMembership membership)
    {
        resultCount = 0;
        bool authority = legacyCount < 0;
        if (_disposed ||
            (authority && _options.Mode != VisibilityGridRolloutMode.Authority) ||
            (!authority && _options.Mode != VisibilityGridRolloutMode.Shadow))
        {
            return false;
        }

        Interlocked.Increment(ref _actorSpatialQueries);
        if (!TryBuildActorQueryLocked(
                kind, environment, centerX, centerY, range, filters, membership, out resultCount))
        {
            if (authority)
            {
                Interlocked.Increment(ref _actorSpatialAuthorityFallbacks);
            }
            else
            {
                Interlocked.Increment(ref _actorSpatialShadowChecks);
                Interlocked.Increment(ref _actorSpatialShadowMismatches);
            }
            PublishActorSpatialMetrics();
            return false;
        }

        if (authority)
        {
            if (actors != null)
            {
                for (var index = 0; index < resultCount; index++)
                {
                    if (!TryResolve(_snapshot[index].Entity, out object value) || value is not TBaseObject actor)
                    {
                        Interlocked.Increment(ref _actorSpatialAuthorityFallbacks);
                        PublishActorSpatialMetrics();
                        return false;
                    }
                    actors.Add(actor);
                }
            }
            Interlocked.Increment(ref _actorSpatialAuthorityApplies);
            Interlocked.Add(ref _actorSpatialResults, resultCount);
            PublishActorSpatialMetrics();
            return true;
        }

        Interlocked.Increment(ref _actorSpatialShadowChecks);
        bool mismatch = legacyCount != resultCount;
        if (!mismatch && actors != null)
        {
            if (legacyStart < 0 || legacyStart > actors.Count - legacyCount)
            {
                mismatch = true;
            }
            else
            {
                for (var index = 0; index < resultCount; index++)
                {
                    if (!TryResolve(_snapshot[index].Entity, out object value) ||
                        value is not TBaseObject actor ||
                        !ReferenceEquals(actor, actors[legacyStart + index]))
                    {
                        mismatch = true;
                        break;
                    }
                }
            }
        }
        if (mismatch) Interlocked.Increment(ref _actorSpatialShadowMismatches);
        Interlocked.Add(ref _actorSpatialResults, resultCount);
        PublishActorSpatialMetrics();
        return false;
    }

    private bool TryBuildActorQueryLocked(
        SpatialActorQueryKind kind,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        SpatialActorQueryFilter filters,
        ISpatialActorMembership membership,
        out int resultCount)
    {
        resultCount = 0;
        if (_authorityDegraded || environment == null || range < 0 || range > MaximumUnifiedActorQueryRange ||
            !_mapIds.TryGetValue(environment, out int mapId))
        {
            return false;
        }

        SpatialLayer layers = kind switch
        {
            SpatialActorQueryKind.SpawnedMonster => SpatialLayer.Monster,
            SpatialActorQueryKind.Player => SpatialLayer.Player,
            SpatialActorQueryKind.Merchant or SpatialActorQueryKind.QuestNpc => SpatialLayer.Monster,
            _ => SpatialLayer.None
        };
        if (layers == SpatialLayer.None ||
            (kind is SpatialActorQueryKind.Merchant or SpatialActorQueryKind.QuestNpc && membership == null))
        {
            return false;
        }

        SweepInactive();
        int queryRadius = range == 0
            ? 0
            : checked((int)Math.Ceiling(range * Math.Sqrt(2d)));
        SpatialQueryResult query = _grid.QueryEntities(
            new SpatialQuery(mapId, centerX, centerY, queryRadius, layers),
            _snapshot);
        Interlocked.Add(ref _actorSpatialCandidates, query.MatchedCount);
        if (query.Truncated) return false;

        int written = 0;
        for (var index = 0; index < query.WrittenCount; index++)
        {
            SpatialEntry entry = _snapshot[index];
            long deltaX = Math.Abs((long)entry.X - centerX);
            long deltaY = Math.Abs((long)entry.Y - centerY);
            bool outside = (filters & SpatialActorQueryFilter.StrictRange) != 0
                ? deltaX >= range || deltaY >= range
                : deltaX > range || deltaY > range;
            if (outside)
            {
                continue;
            }
            if (!_registry.IsAlive(entry.Entity) || !TryResolve(entry.Entity, out object value) ||
                value is not TBaseObject actor || !ReferenceEquals(actor.m_PEnvir, environment) ||
                actor.m_nCurrX != entry.X || actor.m_nCurrY != entry.Y)
            {
                return false;
            }
            if (((filters & SpatialActorQueryFilter.ExcludeDeath) != 0 && actor.m_boDeath) ||
                ((filters & SpatialActorQueryFilter.ExcludeGhost) != 0 && actor.m_boGhost) ||
                !MatchesActorKind(kind, actor, membership))
            {
                continue;
            }
            _actorOrderKeys[written] = GetActorOrderKey(kind, actor, membership, entry);
            _snapshot[written++] = entry;
        }

        Array.Sort(_actorOrderKeys, _snapshot, 0, written);
        resultCount = written;
        return true;
    }

    private static bool MatchesActorKind(
        SpatialActorQueryKind kind,
        TBaseObject actor,
        ISpatialActorMembership membership) => kind switch
    {
        SpatialActorQueryKind.SpawnedMonster => actor.m_pMonGen?.SpatialLegacyOrder >= 0 &&
                                                actor.SpatialLegacyOrder >= 0,
        SpatialActorQueryKind.Player => actor.m_btRaceServer == Grobal2.RC_PLAYOBJECT &&
                                        (membership == null || membership.Contains(actor)),
        SpatialActorQueryKind.Merchant => actor is Merchant && membership.Contains(actor),
        SpatialActorQueryKind.QuestNpc => actor is NormNpc && membership.Contains(actor),
        _ => false
    };

    private void PublishActorSpatialMetrics() =>
        GameServerMetrics.PublishUnifiedActorSpatial(ActorSpatialMetrics);

    private long GetActorOrderKey(
        SpatialActorQueryKind kind,
        TBaseObject actor,
        ISpatialActorMembership membership,
        in SpatialEntry entry)
    {
        if (kind == SpatialActorQueryKind.SpawnedMonster &&
            actor.m_pMonGen?.SpatialLegacyOrder >= 0 && actor.SpatialLegacyOrder >= 0)
        {
            return ((long)actor.m_pMonGen.SpatialLegacyOrder << 32) | (uint)actor.SpatialLegacyOrder;
        }

        if (membership?.TryGetOrder(actor, out int order) == true) return order;
        return _tracked[entry.Entity.Index].TrackingOrder;
    }
}

internal static partial class VisibilityGridBridge
{
    public static bool TryCollectActors(
        SpatialActorQueryKind kind,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> destination,
        out int resultCount,
        SpatialActorQueryFilter filters = SpatialActorQueryFilter.Default,
        ISpatialActorMembership membership = null)
    {
        VisibilityGridShadowHost host = Volatile.Read(ref _host);
        if (host != null)
        {
            return host.QueryActors(
                kind,
                environment,
                centerX,
                centerY,
                range,
                destination,
                0,
                -1,
                out resultCount,
                filters,
                membership);
        }
        resultCount = 0;
        return false;
    }

    public static void ObserveActors(
        SpatialActorQueryKind kind,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> legacy,
        int legacyStart,
        int legacyCount,
        SpatialActorQueryFilter filters = SpatialActorQueryFilter.Default,
        ISpatialActorMembership membership = null)
    {
        Volatile.Read(ref _host)?.QueryActors(
            kind,
            environment,
            centerX,
            centerY,
            range,
            legacy,
            legacyStart,
            legacyCount,
            out _,
            filters,
            membership);
    }
}
