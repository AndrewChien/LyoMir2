using System.Globalization;

namespace GameSvr.Simulation;

public sealed record HighVolumeEcsRolloutOptions(
    MonsterEcsRolloutMode Mode,
    int MaxEntities,
    int StructuralCapacity,
    int MutationCapacity,
    int MaxMutationsPerTick)
{
    public const string ModeEnvironmentVariable = "LYOMIR_ECS_WORLD_OBJECT_MODE";
    public const string MaxEntitiesEnvironmentVariable = "LYOMIR_ECS_WORLD_OBJECT_MAX_ENTITIES";
    public const string StructuralCapacityEnvironmentVariable = "LYOMIR_ECS_WORLD_OBJECT_STRUCTURAL_CAPACITY";
    public const string MutationCapacityEnvironmentVariable = "LYOMIR_ECS_WORLD_OBJECT_MUTATION_CAPACITY";
    public const string MaxMutationsPerTickEnvironmentVariable = "LYOMIR_ECS_WORLD_OBJECT_MAX_MUTATIONS_PER_TICK";

    public static HighVolumeEcsRolloutOptions FromEnvironment(Func<string, string?>? readVariable = null)
    {
        readVariable ??= Environment.GetEnvironmentVariable;
        return new(
            ParseMode(readVariable(ModeEnvironmentVariable)),
            ParsePositive(readVariable(MaxEntitiesEnvironmentVariable), 200_000),
            ParsePositive(readVariable(StructuralCapacityEnvironmentVariable), 262_144),
            ParsePositive(readVariable(MutationCapacityEnvironmentVariable), 65_536),
            ParsePositive(readVariable(MaxMutationsPerTickEnvironmentVariable), 65_536));
    }

    private static MonsterEcsRolloutMode ParseMode(string? value) => value?.Trim().ToUpperInvariant() switch
    {
        "SHADOW" or "OBSERVE" or "1" => MonsterEcsRolloutMode.Shadow,
        "AUTHORITY" or "AUTHORITATIVE" or "2" => MonsterEcsRolloutMode.Authority,
        _ => MonsterEcsRolloutMode.Disabled
    };

    private static int ParsePositive(string? value, int fallback) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0
            ? parsed
            : fallback;
}

public readonly record struct HighVolumeEcsShadowTickResult(
    bool Matched,
    int Upserted,
    int Destroyed,
    int Rejected,
    int Alive,
    ulong LegacyHash,
    ulong EcsHash);

public readonly record struct HighVolumeEcsShadowMetrics(
    long EvaluatedTicks,
    long MatchedTicks,
    long DivergedTicks,
    long Upserted,
    long Destroyed,
    long Rejected,
    int Alive,
    ulong LastLegacyHash,
    ulong LastEcsHash);

public sealed class HighVolumeEntityShadowRunner : IDisposable
{
    private readonly IHighVolumeEntityWorld _world;
    private readonly Dictionary<HighVolumeEntityKey, HighVolumeEntityProjection> _legacyState;
    private HighVolumeHashRow[] _hashRows;
    private bool _disposed;
    private long _evaluatedTicks;
    private long _matchedTicks;
    private long _divergedTicks;
    private long _upserted;
    private long _destroyed;
    private long _rejected;
    private int _pendingUpserted;
    private int _pendingDestroyed;
    private int _pendingRejected;
    private ulong _lastLegacyHash;
    private ulong _lastEcsHash;

    public HighVolumeEntityShadowRunner(IHighVolumeEntityWorld world, int maxEntities)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (maxEntities <= 0) throw new ArgumentOutOfRangeException(nameof(maxEntities));
        _world = world;
        MaxEntities = maxEntities;
        _legacyState = new Dictionary<HighVolumeEntityKey, HighVolumeEntityProjection>(Math.Min(maxEntities, 4096));
        _hashRows = new HighVolumeHashRow[Math.Min(maxEntities, 4096)];
    }

    public int MaxEntities { get; }

    public HighVolumeEcsShadowMetrics Metrics => new(
        _evaluatedTicks, _matchedTicks, _divergedTicks, _upserted, _destroyed, _rejected,
        _legacyState.Count, _lastLegacyHash, _lastEcsHash);

    public bool TryGetSnapshot(HighVolumeEntityKey key, out HighVolumeEntitySnapshot snapshot)
    {
        ThrowIfDisposed();
        if (_world.TryGetEntity(key, out EntityId entity))
        {
            return _world.TryGetSnapshot(entity, out snapshot);
        }

        snapshot = default;
        return false;
    }

    public bool TryUpsert(in HighVolumeEntityProjection projection)
    {
        ThrowIfDisposed();
        bool exists = _legacyState.ContainsKey(projection.Key);
        if ((!exists && _legacyState.Count >= MaxEntities) || projection.Key.ExternalObjectId <= 0 ||
            projection.SpatialLayer == SpatialLayer.None || !_world.StructuralChanges.TryUpsert(projection))
        {
            _rejected++;
            _pendingRejected++;
            return false;
        }

        _legacyState[projection.Key] = projection;
        _upserted++;
        _pendingUpserted++;
        return true;
    }

    public bool TryDestroy(HighVolumeEntityKey key)
    {
        ThrowIfDisposed();
        if (!_legacyState.ContainsKey(key) || !_world.StructuralChanges.TryDestroy(key))
        {
            _rejected++;
            _pendingRejected++;
            return false;
        }

        _legacyState.Remove(key);
        _destroyed++;
        _pendingDestroyed++;
        return true;
    }

    public HighVolumeEcsShadowTickResult CompleteTick(int externallyRejected = 0)
    {
        ThrowIfDisposed();
        StructuralPlaybackResult playback = _world.ApplyStructuralChanges();
        int rejected = checked(_pendingRejected + externallyRejected + playback.Rejected);
        _rejected += externallyRejected + playback.Rejected;
        ulong legacyHash = ComputeLegacyHash();
        ulong ecsHash = _world.ComputeStateHash();
        bool matched = rejected == 0 && legacyHash == ecsHash && _legacyState.Count == _world.AliveCount;
        _evaluatedTicks++;
        if (matched) _matchedTicks++;
        else _divergedTicks++;
        _lastLegacyHash = legacyHash;
        _lastEcsHash = ecsHash;
        var result = new HighVolumeEcsShadowTickResult(
            matched, _pendingUpserted, _pendingDestroyed, rejected, _world.AliveCount, legacyHash, ecsHash);
        _pendingUpserted = 0;
        _pendingDestroyed = 0;
        _pendingRejected = 0;
        return result;
    }
    public void Dispose()
    {
        if (_disposed) return;
        _world.Dispose();
        _disposed = true;
    }

    private ulong ComputeLegacyHash()
    {
        EnsureHashCapacity(_legacyState.Count);
        var count = 0;
        foreach (HighVolumeEntityProjection projection in _legacyState.Values)
        {
            _hashRows[count++] = new(projection.Key, projection.Transform, projection.GroundItem, projection.MagicEffect);
        }

        HighVolumeHashRows.Sort(_hashRows, count);
        var hash = 14695981039346656037UL;
        for (var index = 0; index < count; index++)
        {
            DefaultEcsHighVolumeEntityWorld.AddRow(ref hash, _hashRows[index]);
        }
        return hash;
    }

    private void EnsureHashCapacity(int required)
    {
        if (required <= _hashRows.Length) return;
        var capacity = checked(_hashRows.Length * 2);
        while (capacity < required) capacity = checked(capacity * 2);
        Array.Resize(ref _hashRows, capacity);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
