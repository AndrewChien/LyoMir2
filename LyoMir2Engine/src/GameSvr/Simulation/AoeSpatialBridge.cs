using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum AoeSpatialRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record AoeSpatialOptions(AoeSpatialRolloutMode Mode, int MaxCandidates)
{
    public const int DefaultMaxCandidates = 2_048;
    public const int MaximumCandidates = 8_192;

    public static AoeSpatialOptions Disabled { get; } = new(AoeSpatialRolloutMode.Disabled, DefaultMaxCandidates);

    public static AoeSpatialOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_AOE_SPATIAL_MODE") ?? string.Empty;
        AoeSpatialRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => AoeSpatialRolloutMode.Shadow,
            "AUTHORITY" => AoeSpatialRolloutMode.Authority,
            _ => AoeSpatialRolloutMode.Disabled
        };
        string capacityValue = Environment.GetEnvironmentVariable("LYOMIR_AOE_MAX_CANDIDATES");
        int capacity = int.TryParse(capacityValue, out int parsed) && parsed >= 64 && parsed <= MaximumCandidates
            ? parsed
            : DefaultMaxCandidates;
        return new AoeSpatialOptions(mode, capacity);
    }
}

internal readonly record struct AoeSpatialMetrics(
    long Queries,
    long SpatialCandidates,
    long TargetsWritten,
    long ComponentBatches,
    long AuthorityApplies,
    long LegacyFallbacks,
    long CapacityRejections,
    long GenerationRejections,
    long ShadowChecks,
    long ShadowMismatches);

internal sealed class AoeTargetBatch
{
    private readonly TBaseObject[] _targets;

    public AoeTargetBatch(int capacity)
    {
        Components = new BoundedAoeComponentBatch(capacity);
        _targets = new TBaseObject[capacity];
    }

    public int Capacity => _targets.Length;
    public int Count => Components.Count;
    public BoundedAoeComponentBatch Components { get; }
    public TBaseObject this[int index] => (uint)index < (uint)Count
        ? _targets[index]
        : throw new ArgumentOutOfRangeException(nameof(index));

    public bool TryAdd(TBaseObject target, in AoeComponentSnapshot snapshot)
    {
        int index = Count;
        if (target == null || !Components.TryAdd(snapshot)) return false;
        _targets[index] = target;
        return true;
    }

    public void Clear()
    {
        _targets.AsSpan(0, Count).Clear();
        Components.Clear();
    }
}

internal sealed class AoeTargetBatchPool
{
    private const int StateMask = 3;
    private const int FreeState = 0;
    private const int LeasedState = 1;
    private const int ReleasingState = 2;

    private readonly AoeTargetBatch[] _batches;
    private readonly int[] _leaseStates;

    public AoeTargetBatchPool(int lanes, int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(lanes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _batches = new AoeTargetBatch[lanes];
        _leaseStates = new int[lanes];
        for (int i = 0; i < lanes; i++) _batches[i] = new AoeTargetBatch(capacity);
    }

    public int Capacity => _batches.Length;

    public int AvailableCount
    {
        get
        {
            int available = 0;
            for (int i = 0; i < _leaseStates.Length; i++)
            {
                if ((Volatile.Read(ref _leaseStates[i]) & StateMask) == FreeState) available++;
            }
            return available;
        }
    }

    public AoeTargetBatchLease Rent()
    {
        for (int i = 0; i < _batches.Length; i++)
        {
            int state = Volatile.Read(ref _leaseStates[i]);
            if ((state & StateMask) != FreeState) continue;
            int leaseToken = unchecked(state + LeasedState);
            if (Interlocked.CompareExchange(ref _leaseStates[i], leaseToken, state) == state)
            {
                _batches[i].Clear();
                return new AoeTargetBatchLease(this, i, leaseToken, _batches[i]);
            }
        }
        return default;
    }

    internal bool Release(int index, int leaseToken)
    {
        if ((uint)index >= (uint)_batches.Length || (leaseToken & StateMask) != LeasedState)
        {
            return false;
        }

        int releasing = unchecked(leaseToken + 1);
        if ((releasing & StateMask) != ReleasingState
            || Interlocked.CompareExchange(ref _leaseStates[index], releasing, leaseToken) != leaseToken)
        {
            return false;
        }

        _batches[index].Clear();
        Volatile.Write(ref _leaseStates[index], unchecked(leaseToken + 3));
        return true;
    }
}

internal readonly struct AoeTargetBatchLease : IDisposable
{
    private readonly AoeTargetBatchPool _owner;
    private readonly int _index;
    private readonly int _leaseToken;

    internal AoeTargetBatchLease(AoeTargetBatchPool owner, int index, int leaseToken, AoeTargetBatch batch)
    {
        _owner = owner;
        _index = index;
        _leaseToken = leaseToken;
        Batch = batch;
    }

    public AoeTargetBatch Batch { get; }
    public bool IsAvailable => Batch != null;

    public void Dispose()
    {
        _owner?.Release(_index, _leaseToken);
    }
}

internal sealed partial class VisibilityGridShadowHost
{
    private AoeSpatialOptions _aoeOptions = AoeSpatialOptions.Disabled;
    private SpatialEntry[] _aoeCandidates = Array.Empty<SpatialEntry>();
    private uint[] _aoeExpectedStamps = Array.Empty<uint>();
    private uint _aoeExpectedStamp;
    private long _aoeQueries;
    private long _aoeSpatialCandidates;
    private long _aoeTargetsWritten;
    private long _aoeComponentBatches;
    private long _aoeAuthorityApplies;
    private long _aoeLegacyFallbacks;
    private long _aoeCapacityRejections;
    private long _aoeGenerationRejections;
    private long _aoeShadowChecks;
    private long _aoeShadowMismatches;

    internal AoeSpatialMetrics AoeMetrics => new(
        Interlocked.Read(ref _aoeQueries),
        Interlocked.Read(ref _aoeSpatialCandidates),
        Interlocked.Read(ref _aoeTargetsWritten),
        Interlocked.Read(ref _aoeComponentBatches),
        Interlocked.Read(ref _aoeAuthorityApplies),
        Interlocked.Read(ref _aoeLegacyFallbacks),
        Interlocked.Read(ref _aoeCapacityRejections),
        Interlocked.Read(ref _aoeGenerationRejections),
        Interlocked.Read(ref _aoeShadowChecks),
        Interlocked.Read(ref _aoeShadowMismatches));

    private void InitializeAoeSpatial(AoeSpatialOptions options)
    {
        _aoeOptions = options;
        _aoeCandidates = options.Mode == AoeSpatialRolloutMode.Disabled
            ? Array.Empty<SpatialEntry>()
            : new SpatialEntry[options.MaxCandidates];
        _aoeExpectedStamps = options.Mode == AoeSpatialRolloutMode.Disabled
            ? Array.Empty<uint>()
            : new uint[_tracked.Length];
    }

    private void DisposeAoeSpatial()
    {
        AoeSpatialBridge.Uninstall(this);
        _aoeCandidates.AsSpan().Clear();
        _aoeCandidates = Array.Empty<SpatialEntry>();
        _aoeExpectedStamps = Array.Empty<uint>();
        GameServerMetrics.PublishAoeSpatial(default);
    }

    internal bool TryCollectAoeAuthority(
        TBaseObject source,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        AoeTargetBatch batch)
    {
        if (_aoeOptions.Mode != AoeSpatialRolloutMode.Authority ||
            source == null || environment == null || batch == null || range < 0 || range > 1_024)
        {
            return false;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 55, "GameSvr/Simulation/AoeSpatialBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                batch.Clear();
                if (!_mapIds.TryGetValue(environment, out int mapId))
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: false);
                    return false;
                }
                if (batch.Capacity < _aoeOptions.MaxCandidates)
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: true);
                    return false;
                }
                if (!TryMarkAoeSpatialCandidates(environment, mapId, centerX, centerY, range, out uint stamp))
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: false);
                    return false;
                }
                if (!TryAppendMapOrderedAoeTargets(environment, centerX, centerY, range, stamp, batch))
                {
                    bool capacityRejected = batch.Count >= batch.Capacity;
                    batch.Clear();
                    RejectAoeAuthorityFallback(generation: !capacityRejected, capacity: capacityRejected);
                    return false;
                }
                Interlocked.Add(ref _aoeTargetsWritten, batch.Count);
                Interlocked.Increment(ref _aoeComponentBatches);
                Interlocked.Increment(ref _aoeAuthorityApplies);
                PublishAoeMetrics();
                return true;
            }
        }
    }

    internal bool TryCollectVisibleAoeAuthority(TBaseObject source, int range, AoeTargetBatch batch)
    {
        if (_aoeOptions.Mode != AoeSpatialRolloutMode.Authority || source?.m_PEnvir == null ||
            source.m_VisibleActors == null || batch == null || range < 0 || range > 1_024)
        {
            return false;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 55, "GameSvr/Simulation/AoeSpatialBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                batch.Clear();
                Envirnoment environment = source.m_PEnvir;
                if (!_mapIds.TryGetValue(environment, out int mapId))
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: false);
                    return false;
                }
                if (batch.Capacity < _aoeOptions.MaxCandidates)
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: true);
                    return false;
                }
                if (!TryMarkAoeSpatialCandidates(environment, mapId, source.m_nCurrX, source.m_nCurrY, range, out uint stamp))
                {
                    RejectAoeAuthorityFallback(generation: false, capacity: false);
                    return false;
                }
                for (int i = 0; i < source.m_VisibleActors.Count; i++)
                {
                    TBaseObject target = source.m_VisibleActors[i]?.BaseObject;
                    if (target == null || target.m_boDeath ||
                        Math.Abs(source.m_nCurrX - target.m_nCurrX) > range ||
                        Math.Abs(source.m_nCurrY - target.m_nCurrY) > range)
                    {
                        continue;
                    }
                    if (!_handles.TryGetValue(target, out EntityId entity) || !_registry.IsAlive(entity) ||
                        _aoeExpectedStamps[entity.Index] != stamp || target.m_PEnvir != environment)
                    {
                        batch.Clear();
                        RejectAoeAuthorityFallback(generation: true, capacity: false);
                        return false;
                    }
                    if (!TryAppendAoeTarget(batch, target, entity))
                    {
                        batch.Clear();
                        RejectAoeAuthorityFallback(generation: false, capacity: true);
                        return false;
                    }
                }
                Interlocked.Add(ref _aoeTargetsWritten, batch.Count);
                Interlocked.Increment(ref _aoeComponentBatches);
                Interlocked.Increment(ref _aoeAuthorityApplies);
                PublishAoeMetrics();
                return true;
            }
        }
    }

    internal void RecordAoeLegacyFallback()
    {
        if (_aoeOptions.Mode != AoeSpatialRolloutMode.Authority) return;
        Interlocked.Increment(ref _aoeLegacyFallbacks);
        PublishAoeMetrics();
    }

    internal void ObserveAoeLegacy(
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> legacy)
    {
        if (_aoeOptions.Mode != AoeSpatialRolloutMode.Shadow || environment == null || legacy == null ||
            range < 0 || range > 1_024)
        {
            return;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 55, "GameSvr/Simulation/AoeSpatialBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Interlocked.Increment(ref _aoeShadowChecks);
                bool mismatch = !_mapIds.TryGetValue(environment, out int mapId) ||
                    !TryMarkAoeSpatialCandidates(environment, mapId, centerX, centerY, range, out uint stamp) ||
                    !AoeLegacyOrderMatches(environment, centerX, centerY, range, stamp, legacy);
                if (mismatch) Interlocked.Increment(ref _aoeShadowMismatches);
                PublishAoeMetrics();
            }
        }
    }

    private bool TryMarkAoeSpatialCandidates(
        Envirnoment environment,
        int mapId,
        int centerX,
        int centerY,
        int range,
        out uint stamp)
    {
        stamp = NextAoeExpectedStamp();
        int queryRadius = range == 0 ? 0 : checked((int)Math.Ceiling(range * Math.Sqrt(2.0)));
        SpatialQueryResult query = _grid.QueryEntities(
            new SpatialQuery(mapId, centerX, centerY, queryRadius, SpatialLayer.Player | SpatialLayer.Monster),
            _aoeCandidates);
        Interlocked.Increment(ref _aoeQueries);
        Interlocked.Add(ref _aoeSpatialCandidates, query.MatchedCount);
        if (query.Truncated)
        {
            Interlocked.Increment(ref _aoeCapacityRejections);
            return false;
        }
        for (int i = 0; i < query.WrittenCount; i++)
        {
            SpatialEntry entry = _aoeCandidates[i];
            if (Math.Abs(entry.X - centerX) > range || Math.Abs(entry.Y - centerY) > range)
            {
                continue;
            }
            if (!_registry.IsAlive(entry.Entity) || !TryResolve(entry.Entity, out object value) ||
                value is not TBaseObject target || target.m_PEnvir != environment ||
                target.m_nCurrX != entry.X || target.m_nCurrY != entry.Y)
            {
                Interlocked.Increment(ref _aoeGenerationRejections);
                return false;
            }
            _aoeExpectedStamps[entry.Entity.Index] = stamp;
        }
        return true;
    }

    private bool TryAppendMapOrderedAoeTargets(
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        uint stamp,
        AoeTargetBatch batch)
    {
        for (int x = centerX - range; x <= centerX + range; x++)
        {
            for (int y = centerY - range; y <= centerY + range; y++)
            {
                bool hasCell = false;
                MapCellinfo cell = environment.GetMapCellInfo(x, y, ref hasCell);
                if (!hasCell || cell.ObjList == null) continue;
                for (int i = 0; i < cell.Count; i++)
                {
                    CellObject cellObject = cell.ObjList[i];
                    if (cellObject == null || cellObject.CellType != CellType.OS_MOVINGOBJECT ||
                        cellObject.CellObj is not TBaseObject target || target.m_boDeath || target.m_boGhost)
                    {
                        continue;
                    }
                    if (!_handles.TryGetValue(target, out EntityId entity) || !_registry.IsAlive(entity) ||
                        _aoeExpectedStamps[entity.Index] != stamp || target.m_PEnvir != environment ||
                        target.m_nCurrX != x || target.m_nCurrY != y || !TryAppendAoeTarget(batch, target, entity))
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    private bool AoeLegacyOrderMatches(
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        uint stamp,
        IList<TBaseObject> legacy)
    {
        int legacyIndex = 0;
        for (int x = centerX - range; x <= centerX + range; x++)
        {
            for (int y = centerY - range; y <= centerY + range; y++)
            {
                bool hasCell = false;
                MapCellinfo cell = environment.GetMapCellInfo(x, y, ref hasCell);
                if (!hasCell || cell.ObjList == null) continue;
                for (int i = 0; i < cell.Count; i++)
                {
                    CellObject cellObject = cell.ObjList[i];
                    if (cellObject == null || cellObject.CellType != CellType.OS_MOVINGOBJECT ||
                        cellObject.CellObj is not TBaseObject target || target.m_boDeath || target.m_boGhost)
                    {
                        continue;
                    }
                    if (legacyIndex >= legacy.Count || !ReferenceEquals(legacy[legacyIndex], target) ||
                        !_handles.TryGetValue(target, out EntityId entity) || !_registry.IsAlive(entity) ||
                        _aoeExpectedStamps[entity.Index] != stamp)
                    {
                        return false;
                    }
                    legacyIndex++;
                }
            }
        }
        return legacyIndex == legacy.Count;
    }

    private static bool TryAppendAoeTarget(AoeTargetBatch batch, TBaseObject target, EntityId entity)
    {
        AoeComponentFlags flags = AoeComponentFlags.None;
        if (target.m_boDeath) flags |= AoeComponentFlags.Dead;
        if (target.m_boGhost) flags |= AoeComponentFlags.Ghost;
        if (target.m_boStickMode) flags |= AoeComponentFlags.StickMode;
        var snapshot = new AoeComponentSnapshot(
            entity,
            target.ObjectId,
            target.m_nCurrX,
            target.m_nCurrY,
            target.m_WAbil.HP,
            target.m_WAbil.MaxHP,
            HUtil32.LoWord(target.m_WAbil.AC),
            HUtil32.LoWord(target.m_WAbil.MAC),
            target.m_btRaceServer,
            target.m_btLifeAttrib,
            flags);
        return batch.TryAdd(target, snapshot);
    }

    private void RejectAoeAuthorityFallback(bool generation, bool capacity)
    {
        if (generation) Interlocked.Increment(ref _aoeGenerationRejections);
        if (capacity) Interlocked.Increment(ref _aoeCapacityRejections);
        Interlocked.Increment(ref _aoeLegacyFallbacks);
        PublishAoeMetrics();
    }

    private uint NextAoeExpectedStamp()
    {
        _aoeExpectedStamp++;
        if (_aoeExpectedStamp != 0) return _aoeExpectedStamp;
        _aoeExpectedStamps.AsSpan().Clear();
        _aoeExpectedStamp = 1;
        return 1;
    }

    private void PublishAoeMetrics() => GameServerMetrics.PublishAoeSpatial(AoeMetrics);
}

internal static class AoeSpatialBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryCollect(
        TBaseObject source,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        AoeTargetBatch batch) =>
        Volatile.Read(ref _host)?.TryCollectAoeAuthority(source, environment, centerX, centerY, range, batch) == true;

    public static bool TryCollectVisible(TBaseObject source, int range, AoeTargetBatch batch) =>
        Volatile.Read(ref _host)?.TryCollectVisibleAoeAuthority(source, range, batch) == true;

    public static void Observe(
        Envirnoment environment,
        int centerX,
        int centerY,
        int range,
        IList<TBaseObject> legacy) =>
        Volatile.Read(ref _host)?.ObserveAoeLegacy(environment, centerX, centerY, range, legacy);

    public static void RecordLegacyFallback() =>
        Volatile.Read(ref _host)?.RecordAoeLegacyFallback();
}

internal readonly struct AoeTargetSet : IDisposable
{
    private readonly AoeTargetBatchLease _lease;
    private readonly List<TBaseObject> _legacy;

    private AoeTargetSet(AoeTargetBatchLease lease, List<TBaseObject> legacy)
    {
        _lease = lease;
        _legacy = legacy;
    }

    public int Count => _lease.IsAvailable ? _lease.Batch.Count : _legacy?.Count ?? 0;
    public bool IsSpatial => _lease.IsAvailable;
    public BoundedAoeComponentBatch Components => _lease.IsAvailable ? _lease.Batch.Components : null;
    public TBaseObject this[int index] => _lease.IsAvailable ? _lease.Batch[index] : _legacy[index];

    public static AoeTargetSet Collect(
        AoeTargetBatchPool pool,
        TBaseObject source,
        Envirnoment environment,
        int centerX,
        int centerY,
        int range)
    {
        AoeTargetBatchLease lease = pool.Rent();
        if (lease.IsAvailable && AoeSpatialBridge.TryCollect(source, environment, centerX, centerY, range, lease.Batch))
        {
            return new AoeTargetSet(lease, null);
        }
        if (lease.IsAvailable)
        {
            lease.Dispose();
        }
        else
        {
            AoeSpatialBridge.RecordLegacyFallback();
        }
        var legacy = new List<TBaseObject>();
        source.GetMapBaseObjects(environment, centerX, centerY, range, legacy);
        AoeSpatialBridge.Observe(environment, centerX, centerY, range, legacy);
        return new AoeTargetSet(default, legacy);
    }

    public void Dispose()
    {
        _legacy?.Clear();
        _lease.Dispose();
    }
}
