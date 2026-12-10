using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum MonsterTargetSearchRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal static class MonsterTargetFaction
{
    public const uint Player = 1u << 0;
    public const uint PlayerOwned = 1u << 1;
    public const uint Creature = 1u << 2;
    public const uint PassiveNpc = 1u << 3;
}

internal sealed record MonsterTargetSearchOptions(
    MonsterTargetSearchRolloutMode Mode,
    int MaxCandidates)
{
    private const int DefaultMaxCandidates = 512;

    public static MonsterTargetSearchOptions Disabled { get; } =
        new(MonsterTargetSearchRolloutMode.Disabled, DefaultMaxCandidates);

    public static MonsterTargetSearchOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_MONSTER_TARGET_SEARCH_MODE") ?? string.Empty;
        MonsterTargetSearchRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => MonsterTargetSearchRolloutMode.Shadow,
            "AUTHORITY" => MonsterTargetSearchRolloutMode.Authority,
            _ => MonsterTargetSearchRolloutMode.Disabled
        };

        return new MonsterTargetSearchOptions(
            mode,
            ReadBoundedInt(
                "LYOMIR_MONSTER_TARGET_SEARCH_MAX_CANDIDATES",
                DefaultMaxCandidates,
                16,
                8_192));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct MonsterTargetSearchMetrics(
    long Queries,
    long SpatialCandidates,
    long StaticCandidates,
    long ProperTargetChecks,
    long FactionFilteredQueries,
    long AuthoritySelections,
    long AuthorityNoTargets,
    long AuthorityFallbacks,
    long Truncations,
    long ShadowChecks,
    long ShadowMismatches);

internal sealed partial class VisibilityGridShadowHost
{
    private readonly MonsterTargetSearchOptions _targetSearchOptions;
    private readonly SpatialEntry[] _targetCandidates;
    private readonly TargetCandidate[] _resolvedTargetCandidates;
    private long _targetQueries;
    private long _targetSpatialCandidates;
    private long _targetStaticCandidates;
    private long _targetProperChecks;
    private long _targetFactionFilteredQueries;
    private long _targetAuthoritySelections;
    private long _targetAuthorityNoTargets;
    private long _targetAuthorityFallbacks;
    private long _targetTruncations;
    private long _targetShadowChecks;
    private long _targetShadowMismatches;

    internal MonsterTargetSearchRolloutMode TargetSearchMode => _targetSearchOptions.Mode;

    internal MonsterTargetSearchMetrics TargetSearchMetrics => new(
        Interlocked.Read(ref _targetQueries),
        Interlocked.Read(ref _targetSpatialCandidates),
        Interlocked.Read(ref _targetStaticCandidates),
        Interlocked.Read(ref _targetProperChecks),
        Interlocked.Read(ref _targetFactionFilteredQueries),
        Interlocked.Read(ref _targetAuthoritySelections),
        Interlocked.Read(ref _targetAuthorityNoTargets),
        Interlocked.Read(ref _targetAuthorityFallbacks),
        Interlocked.Read(ref _targetTruncations),
        Interlocked.Read(ref _targetShadowChecks),
        Interlocked.Read(ref _targetShadowMismatches));

    internal bool TryFindMonsterTarget(
        AnimalObject searcher,
        bool excludeHidden,
        out TBaseObject target)
    {
        target = null;
        if (_targetSearchOptions.Mode != MonsterTargetSearchRolloutMode.Authority ||
            _disposed ||
            searcher?.m_PEnvir == null)
        {
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 67, "GameSvr/Simulation/MonsterTargetSearchBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Interlocked.Increment(ref _targetQueries);
                if (_authorityDegraded ||
                    !_handles.TryGetValue(searcher, out EntityId searcherEntity) ||
                    !_registry.IsAlive(searcherEntity) ||
                    !_mapIds.TryGetValue(searcher.m_PEnvir, out int mapId))
                {
                    TargetFallback();
                    return false;
                }

                int viewRange = Math.Max(0, searcher.m_nViewRange);
                int queryRadius = GetCircumscribedRadius(viewRange);
                uint excludedFactionMask = GetExcludedFactionMask(searcher);
                if (excludedFactionMask != 0)
                {
                    Interlocked.Increment(ref _targetFactionFilteredQueries);
                }

                SpatialQuery query = new(
                    mapId,
                    searcher.m_nCurrX,
                    searcher.m_nCurrY,
                    queryRadius,
                    SpatialLayer.Player | SpatialLayer.Monster,
                    searcherEntity,
                    excludedFactionMask);
                SpatialQueryResult result = _grid.QueryEntities(query, _targetCandidates);
                Interlocked.Add(ref _targetSpatialCandidates, result.MatchedCount);
                if (result.Truncated)
                {
                    Interlocked.Increment(ref _targetTruncations);
                    TargetFallback();
                    return false;
                }

                int candidateCount = 0;
                for (int i = 0; i < result.WrittenCount; i++)
                {
                    SpatialEntry entry = _targetCandidates[i];
                    if (!TryResolve(entry.Entity, out object value) || value is not TBaseObject candidate)
                    {
                        TargetFallback();
                        return false;
                    }

                    if (!ReferenceEquals(candidate.m_PEnvir, searcher.m_PEnvir) ||
                        candidate.m_nCurrX != entry.X ||
                        candidate.m_nCurrY != entry.Y)
                    {
                        TargetFallback();
                        return false;
                    }

                    int deltaX = candidate.m_nCurrX - searcher.m_nCurrX;
                    int deltaY = candidate.m_nCurrY - searcher.m_nCurrY;
                    if (Math.Abs(deltaX) > viewRange ||
                        Math.Abs(deltaY) > viewRange ||
                        !searcher.IsVisibilityGridActorCandidate(candidate, excludeDeath: true) ||
                        excludeHidden && candidate.m_boHideMode && !searcher.m_boCoolEye)
                    {
                        continue;
                    }

                    _resolvedTargetCandidates[candidateCount++] = new TargetCandidate(
                        entry.Entity,
                        candidate,
                        deltaX,
                        deltaY);
                }

                Interlocked.Add(ref _targetStaticCandidates, candidateCount);
                SortTargetCandidates(candidateCount);

                int nearestDistance = int.MaxValue;
                for (int i = 0; i < candidateCount; i++)
                {
                    ref readonly TargetCandidate candidate = ref _resolvedTargetCandidates[i];
                    Interlocked.Increment(ref _targetProperChecks);
                    if (!searcher.IsProperTarget(candidate.Actor))
                    {
                        continue;
                    }

                    int distance = Math.Abs(candidate.DeltaX) + Math.Abs(candidate.DeltaY);
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        target = candidate.Actor;
                    }
                }

                if (target == null)
                {
                    Interlocked.Increment(ref _targetAuthorityNoTargets);
                }
                else
                {
                    Interlocked.Increment(ref _targetAuthoritySelections);
                }
                PublishTargetMetrics();
                return true;
            }
        }
    }

    internal void CompareLegacyMonsterTarget(
        AnimalObject searcher,
        TBaseObject legacyTarget,
        bool excludeHidden)
    {
        if (_targetSearchOptions.Mode != MonsterTargetSearchRolloutMode.Shadow ||
            _disposed ||
            searcher?.m_PEnvir == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 67, "GameSvr/Simulation/MonsterTargetSearchBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Interlocked.Increment(ref _targetShadowChecks);
                bool matched = legacyTarget == null || ContainsStaticTarget(searcher, legacyTarget, excludeHidden);
                if (!matched)
                {
                    Interlocked.Increment(ref _targetShadowMismatches);
                }
                PublishTargetMetrics();
            }
        }
    }

    private bool ContainsStaticTarget(AnimalObject searcher, TBaseObject legacyTarget, bool excludeHidden)
    {
        if (_authorityDegraded ||
            !_handles.TryGetValue(searcher, out EntityId searcherEntity) ||
            !_registry.IsAlive(searcherEntity) ||
            !_mapIds.TryGetValue(searcher.m_PEnvir, out int mapId))
        {
            return false;
        }

        int viewRange = Math.Max(0, searcher.m_nViewRange);
        SpatialQuery query = new(
            mapId,
            searcher.m_nCurrX,
            searcher.m_nCurrY,
            GetCircumscribedRadius(viewRange),
            SpatialLayer.Player | SpatialLayer.Monster,
            searcherEntity,
            GetExcludedFactionMask(searcher));
        SpatialQueryResult result = _grid.QueryEntities(query, _targetCandidates);
        Interlocked.Add(ref _targetSpatialCandidates, result.MatchedCount);
        if (result.Truncated)
        {
            Interlocked.Increment(ref _targetTruncations);
            return false;
        }

        for (int i = 0; i < result.WrittenCount; i++)
        {
            SpatialEntry entry = _targetCandidates[i];
            if (!TryResolve(entry.Entity, out object value) || !ReferenceEquals(value, legacyTarget))
            {
                continue;
            }

            int deltaX = legacyTarget.m_nCurrX - searcher.m_nCurrX;
            int deltaY = legacyTarget.m_nCurrY - searcher.m_nCurrY;
            return ReferenceEquals(legacyTarget.m_PEnvir, searcher.m_PEnvir) &&
                   legacyTarget.m_nCurrX == entry.X &&
                   legacyTarget.m_nCurrY == entry.Y &&
                   Math.Abs(deltaX) <= viewRange &&
                   Math.Abs(deltaY) <= viewRange &&
                   searcher.IsVisibilityGridActorCandidate(legacyTarget, excludeDeath: true) &&
                   (!excludeHidden || !legacyTarget.m_boHideMode || searcher.m_boCoolEye);
        }

        return false;
    }

    private void SortTargetCandidates(int count)
    {
        for (int i = 1; i < count; i++)
        {
            TargetCandidate value = _resolvedTargetCandidates[i];
            int index = i - 1;
            while (index >= 0 && CompareTargetOrder(_resolvedTargetCandidates[index], value) > 0)
            {
                _resolvedTargetCandidates[index + 1] = _resolvedTargetCandidates[index];
                index--;
            }
            _resolvedTargetCandidates[index + 1] = value;
        }
    }

    private static int CompareTargetOrder(in TargetCandidate left, in TargetCandidate right)
    {
        int generation = left.Entity.Generation.CompareTo(right.Entity.Generation);
        return generation != 0
            ? generation
            : left.Entity.Index.CompareTo(right.Entity.Index);
    }

    private static int GetCircumscribedRadius(int viewRange)
    {
        long squared = 2L * viewRange * viewRange;
        return squared == 0
            ? 0
            : checked((int)Math.Ceiling(Math.Sqrt(squared)));
    }

    private static uint GetExcludedFactionMask(AnimalObject searcher)
    {
        return searcher.m_btRaceServer >= Grobal2.RC_ANIMAL &&
               searcher.m_Master == null &&
               !searcher.m_boCrazyMode &&
               !searcher.m_boNastyMode &&
               !searcher.m_boWantRefMsg
            ? MonsterTargetFaction.PassiveNpc
            : 0;
    }

    private void TargetFallback()
    {
        Interlocked.Increment(ref _targetAuthorityFallbacks);
        PublishTargetMetrics();
    }

    private void PublishTargetMetrics() =>
        GameServerMetrics.PublishMonsterTargetSearch(TargetSearchMetrics);

    private readonly record struct TargetCandidate(
        EntityId Entity,
        TBaseObject Actor,
        int DeltaX,
        int DeltaY);
}

internal static class MonsterTargetSearchBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryFindTarget(
        AnimalObject searcher,
        bool excludeHidden,
        out TBaseObject target)
    {
        VisibilityGridShadowHost host = Volatile.Read(ref _host);
        if (host != null)
        {
            return host.TryFindMonsterTarget(searcher, excludeHidden, out target);
        }

        target = null;
        return false;
    }

    public static void CompareLegacy(
        AnimalObject searcher,
        TBaseObject legacyTarget,
        bool excludeHidden) =>
        Volatile.Read(ref _host)?.CompareLegacyMonsterTarget(searcher, legacyTarget, excludeHidden);
}
