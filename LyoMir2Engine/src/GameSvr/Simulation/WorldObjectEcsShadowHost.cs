using System.Threading.Channels;
using GameSvr.Simulation;

namespace GameSvr;

internal readonly record struct WorldObjectMutation(
    bool IsDelete,
    Envirnoment Environment,
    int X,
    int Y,
    object Value);

internal sealed class WorldObjectEcsShadowHost : IDisposable
{
    private readonly HighVolumeEcsRolloutOptions _options;
    private readonly Channel<WorldObjectMutation> _mutations;
    private readonly HighVolumeEntityShadowRunner _runner;
    private readonly Dictionary<HighVolumeEntityKey, int> _trackedIndices;
    private TrackedWorldObject[] _trackedObjects;
    private AuthorityHydration[] _authorityHydrations;
    private int _trackedCount;
    private int _rejectedMutations;
    private bool _authorityActive;
    private long _hydratedObjects;
    private long _authorityFallbacks;
    private bool _disposed;

    public WorldObjectEcsShadowHost(HighVolumeEcsRolloutOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _mutations = Channel.CreateBounded<WorldObjectMutation>(new BoundedChannelOptions(options.MutationCapacity)
        {
            SingleReader = true,
            SingleWriter = false,
            AllowSynchronousContinuations = false,
            FullMode = BoundedChannelFullMode.Wait
        });
        _runner = new HighVolumeEntityShadowRunner(
            new DefaultEcsHighVolumeEntityWorld(options.MaxEntities, options.StructuralCapacity),
            options.MaxEntities);
        int trackingCapacity = Math.Min(options.MaxEntities, 4096);
        _trackedIndices = new Dictionary<HighVolumeEntityKey, int>(trackingCapacity);
        _trackedObjects = new TrackedWorldObject[trackingCapacity];
        _authorityHydrations = new AuthorityHydration[trackingCapacity];
        _authorityActive = options.Mode == MonsterEcsRolloutMode.Authority;
    }

    public HighVolumeEcsShadowMetrics Metrics => _runner.Metrics;

    public bool IsAuthorityActive => _authorityActive;

    public long HydratedObjects => _hydratedObjects;

    public long AuthorityFallbacks => _authorityFallbacks;

    public string AuthorityFallbackReason { get; private set; } = string.Empty;

    public bool TryPublishUpsert(Envirnoment environment, int x, int y, object value) =>
        TryPublish(new WorldObjectMutation(false, environment, x, y, value));

    public bool TryPublishDelete(Envirnoment environment, int x, int y, object value) =>
        TryPublish(new WorldObjectMutation(true, environment, x, y, value));

    public void BeginAuthorityTick()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (!_authorityActive) return;

        if (_trackedCount != _runner.Metrics.Alive)
        {
            FallBackAuthority("World-object ECS authority tracking count diverged from the ECS world.");
            return;
        }

        for (var index = 0; index < _trackedCount; index++)
        {
            ref readonly TrackedWorldObject tracked = ref _trackedObjects[index];
            if (!TryGetKey(tracked.Value, out HighVolumeEntityKey key) ||
                !_runner.TryGetSnapshot(key, out HighVolumeEntitySnapshot snapshot) ||
                !CanHydrateAuthority(tracked, key, snapshot))
            {
                FallBackAuthority($"World-object ECS authority hydration validation failed for slot {index}.");
                return;
            }

            _authorityHydrations[index] = new AuthorityHydration(tracked.Environment, tracked.Value, snapshot);
        }

        for (var index = 0; index < _trackedCount; index++)
        {
            ApplyAuthorityHydration(_authorityHydrations[index]);
        }

        _hydratedObjects += _trackedCount;
        GameServerMetrics.RecordWorldObjectEcsAuthorityHydration(_trackedCount);
    }

    public HighVolumeEcsShadowTickResult ProcessTick()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var processed = 0;
        while (processed < _options.MaxMutationsPerTick && _mutations.Reader.TryRead(out WorldObjectMutation mutation))
        {
            processed++;
            if (!TryGetKey(mutation.Value, out HighVolumeEntityKey key))
            {
                Interlocked.Increment(ref _rejectedMutations);
                continue;
            }

            if (mutation.IsDelete)
            {
                if (_runner.TryDestroy(key)) RemoveTracked(key);
                continue;
            }

            if (!TryProject(mutation, key, out HighVolumeEntityProjection projection))
            {
                Interlocked.Increment(ref _rejectedMutations);
                continue;
            }
            if (_runner.TryUpsert(projection)) Track(key, mutation, projection);
        }

        RefreshMutableState();
        HighVolumeEcsShadowTickResult result =
            _runner.CompleteTick(Interlocked.Exchange(ref _rejectedMutations, 0));
        if (_authorityActive && !result.Matched)
        {
            FallBackAuthority(
                $"World-object ECS authority commit diverged: rejected={result.Rejected}, " +
                $"legacyHash={result.LegacyHash:X16}, ecsHash={result.EcsHash:X16}.");
        }
        return result;
    }

    public void Dispose()
    {
        if (_disposed) return;
        WorldObjectEcsShadowBridge.Uninstall(this);
        _mutations.Writer.TryComplete();
        _runner.Dispose();
        _disposed = true;
    }

    private bool TryPublish(in WorldObjectMutation mutation)
    {
        if (_disposed || mutation.Environment == null || mutation.Value == null || !_mutations.Writer.TryWrite(mutation))
        {
            Interlocked.Increment(ref _rejectedMutations);
            return false;
        }
        return true;
    }

    private void Track(
        HighVolumeEntityKey key,
        in WorldObjectMutation mutation,
        in HighVolumeEntityProjection projection)
    {
        var tracked = new TrackedWorldObject(mutation.Environment, mutation.X, mutation.Y, mutation.Value, projection);
        if (_trackedIndices.TryGetValue(key, out int index))
        {
            _trackedObjects[index] = tracked;
            return;
        }

        EnsureTrackingCapacity(_trackedCount + 1);
        _trackedObjects[_trackedCount] = tracked;
        _trackedIndices[key] = _trackedCount++;
    }

    private void RemoveTracked(HighVolumeEntityKey key)
    {
        if (!_trackedIndices.Remove(key, out int index)) return;
        int last = --_trackedCount;
        if (index != last)
        {
            TrackedWorldObject moved = _trackedObjects[last];
            _trackedObjects[index] = moved;
            if (TryGetKey(moved.Value, out HighVolumeEntityKey movedKey)) _trackedIndices[movedKey] = index;
        }
        _trackedObjects[last] = default;
    }

    private void RefreshMutableState()
    {
        for (var index = 0; index < _trackedCount; index++)
        {
            ref TrackedWorldObject tracked = ref _trackedObjects[index];
            if (!TryGetKey(tracked.Value, out HighVolumeEntityKey key) ||
                !TryProject(new WorldObjectMutation(false, tracked.Environment, tracked.X, tracked.Y, tracked.Value),
                    key, out HighVolumeEntityProjection current))
            {
                Interlocked.Increment(ref _rejectedMutations);
                continue;
            }

            if (ProjectionEquals(current, tracked.LastProjection)) continue;
            if (_runner.TryUpsert(current)) tracked.LastProjection = current;
        }
    }

    private void EnsureTrackingCapacity(int required)
    {
        if (required <= _trackedObjects.Length) return;
        int capacity = checked(_trackedObjects.Length * 2);
        while (capacity < required) capacity = checked(capacity * 2);
        capacity = Math.Min(capacity, _options.MaxEntities);
        if (capacity < required) throw new InvalidOperationException("World-object ECS tracking capacity was exhausted.");
        Array.Resize(ref _trackedObjects, capacity);
        Array.Resize(ref _authorityHydrations, capacity);
    }

    private static bool CanHydrateAuthority(
        in TrackedWorldObject tracked,
        HighVolumeEntityKey key,
        in HighVolumeEntitySnapshot snapshot)
    {
        if (snapshot.Identity.Kind != key.Kind || snapshot.Identity.ExternalObjectId != key.ExternalObjectId ||
            snapshot.Transform.MapId != MonsterEcsShadowHost.StableMapId(tracked.Environment.sMapName) ||
            snapshot.Transform.X != tracked.X || snapshot.Transform.Y != tracked.Y ||
            snapshot.Transform.Direction != 0)
        {
            return false;
        }

        if (tracked.Value is MapItem item && key.Kind == HighVolumeEntityKind.GroundItem)
        {
            return CanResolveOwner(item.OfBaseObject as TBaseObject, snapshot.GroundItem.OwnerObjectId);
        }

        if (tracked.Value is Event mapEvent && key.Kind == HighVolumeEntityKind.MagicEffect)
        {
            return mapEvent.OpenStartTick == snapshot.MagicEffect.OpenStartTick &&
                   mapEvent.ContinueTime == snapshot.MagicEffect.ContinueTime &&
                   CanResolveOwner(mapEvent.m_OwnBaseObject, snapshot.MagicEffect.OwnerObjectId);
        }

        return false;
    }

    private static bool CanResolveOwner(TBaseObject owner, int authorityOwnerId) =>
        authorityOwnerId == 0 || owner?.ObjectId == authorityOwnerId;

    private static void ApplyAuthorityHydration(in AuthorityHydration hydration)
    {
        HighVolumeEntitySnapshot snapshot = hydration.Snapshot;
        if (hydration.Value is MapItem item)
        {
            GroundItemComponent state = snapshot.GroundItem;
            item.Looks = state.Looks;
            item.AniCount = state.AnimationCount;
            item.DisableStackMerge = (state.Flags & 1) != 0;
            item.IsDeathDrop = (state.Flags & 2) != 0;
            item.NoAutoRangePickItem = (state.Flags & 4) != 0;
            item.Reserved = state.Reserved;
            item.Count = state.Count;
            item.CanPickUpTick = state.CanPickUpTick;
            item.ScriptPickupMode = state.PickupMode;
            item.ScriptPickupReleaseTick = state.PickupReleaseTick;
            if (state.OwnerObjectId == 0) item.OfBaseObject = null;
            return;
        }

        var mapEvent = (Event)hydration.Value;
        MagicEffectComponent effect = snapshot.MagicEffect;
        mapEvent.m_Envir = hydration.Environment;
        mapEvent.m_nX = snapshot.Transform.X;
        mapEvent.m_nY = snapshot.Transform.Y;
        mapEvent.m_nEventType = effect.EventType;
        mapEvent.m_nEventParam = effect.EventParameter;
        mapEvent.m_nDamage = effect.Damage;
        mapEvent.m_dwCloseTick = effect.CloseTick;
        mapEvent.m_dwRunStart = effect.RunStartTick;
        mapEvent.m_dwRunTick = effect.RunInterval;
        mapEvent.m_boVisible = (effect.Flags & 1) != 0;
        mapEvent.m_boActive = (effect.Flags & 2) != 0;
        mapEvent.m_boClosed = (effect.Flags & 4) != 0;
        if (effect.OwnerObjectId == 0) mapEvent.m_OwnBaseObject = null;
    }

    private void FallBackAuthority(string reason)
    {
        if (!_authorityActive) return;
        _authorityActive = false;
        _authorityFallbacks++;
        AuthorityFallbackReason = reason;
        GameServerMetrics.RecordWorldObjectEcsAuthorityFallback();
    }

    private static bool ProjectionEquals(in HighVolumeEntityProjection left, in HighVolumeEntityProjection right)
    {
        if (left.Key != right.Key ||
            left.Transform.MapId != right.Transform.MapId ||
            left.Transform.X != right.Transform.X ||
            left.Transform.Y != right.Transform.Y ||
            left.Transform.Direction != right.Transform.Direction)
        {
            return false;
        }

        if (left.Key.Kind == HighVolumeEntityKind.GroundItem)
        {
            return left.GroundItem.Looks == right.GroundItem.Looks &&
                   left.GroundItem.AnimationCount == right.GroundItem.AnimationCount &&
                   left.GroundItem.Flags == right.GroundItem.Flags &&
                   left.GroundItem.Reserved == right.GroundItem.Reserved &&
                   left.GroundItem.Count == right.GroundItem.Count &&
                   left.GroundItem.CanPickUpTick == right.GroundItem.CanPickUpTick &&
                   left.GroundItem.PickupMode == right.GroundItem.PickupMode &&
                   left.GroundItem.PickupReleaseTick == right.GroundItem.PickupReleaseTick &&
                   left.GroundItem.OwnerObjectId == right.GroundItem.OwnerObjectId;
        }

        return left.MagicEffect.EventType == right.MagicEffect.EventType &&
               left.MagicEffect.EventParameter == right.MagicEffect.EventParameter &&
               left.MagicEffect.Damage == right.MagicEffect.Damage &&
               left.MagicEffect.OpenStartTick == right.MagicEffect.OpenStartTick &&
               left.MagicEffect.ContinueTime == right.MagicEffect.ContinueTime &&
               left.MagicEffect.CloseTick == right.MagicEffect.CloseTick &&
               left.MagicEffect.RunStartTick == right.MagicEffect.RunStartTick &&
               left.MagicEffect.RunInterval == right.MagicEffect.RunInterval &&
               left.MagicEffect.OwnerObjectId == right.MagicEffect.OwnerObjectId &&
               left.MagicEffect.Flags == right.MagicEffect.Flags;
    }

    private static bool TryProject(
        in WorldObjectMutation mutation,
        HighVolumeEntityKey key,
        out HighVolumeEntityProjection projection)
    {
        var transform = new TransformComponent
        {
            MapId = MonsterEcsShadowHost.StableMapId(mutation.Environment.sMapName),
            X = mutation.X,
            Y = mutation.Y
        };
        if (mutation.Value is MapItem item)
        {
            byte flags = 0;
            if (item.DisableStackMerge) flags |= 1;
            if (item.IsDeathDrop) flags |= 2;
            if (item.NoAutoRangePickItem) flags |= 4;
            if (item.HasScriptPickupRule) flags |= 8;
            projection = new HighVolumeEntityProjection(
                key,
                transform,
                new GroundItemComponent
                {
                    Looks = item.Looks,
                    AnimationCount = item.AniCount,
                    Flags = flags,
                    Reserved = item.Reserved,
                    Count = item.Count,
                    CanPickUpTick = item.CanPickUpTick,
                    PickupMode = item.ScriptPickupMode,
                    PickupReleaseTick = item.ScriptPickupReleaseTick,
                    OwnerObjectId = (item.OfBaseObject as TBaseObject)?.ObjectId ?? 0
                },
                default);
            return true;
        }

        if (mutation.Value is Event mapEvent)
        {
            uint flags = 0;
            if (mapEvent.m_boVisible) flags |= 1;
            if (mapEvent.m_boActive) flags |= 2;
            if (mapEvent.m_boClosed) flags |= 4;
            projection = new HighVolumeEntityProjection(
                key,
                transform,
                default,
                new MagicEffectComponent
                {
                    EventType = mapEvent.m_nEventType,
                    EventParameter = mapEvent.m_nEventParam,
                    Damage = mapEvent.m_nDamage,
                    OpenStartTick = mapEvent.OpenStartTick,
                    ContinueTime = mapEvent.ContinueTime,
                    CloseTick = mapEvent.m_dwCloseTick,
                    RunStartTick = mapEvent.m_dwRunStart,
                    RunInterval = mapEvent.m_dwRunTick,
                    OwnerObjectId = mapEvent.m_OwnBaseObject?.ObjectId ?? 0,
                    Flags = flags
                });
            return true;
        }

        projection = default;
        return false;
    }

    private static bool TryGetKey(object value, out HighVolumeEntityKey key)
    {
        if (value is MapItem item)
        {
            key = new HighVolumeEntityKey(HighVolumeEntityKind.GroundItem, item.Id);
            return item.Id > 0;
        }
        if (value is Event mapEvent)
        {
            key = new HighVolumeEntityKey(HighVolumeEntityKind.MagicEffect, mapEvent.Id);
            return mapEvent.Id > 0;
        }

        key = default;
        return false;
    }

    private struct TrackedWorldObject
    {
        public TrackedWorldObject(
            Envirnoment environment,
            int x,
            int y,
            object value,
            HighVolumeEntityProjection lastProjection)
        {
            Environment = environment;
            X = x;
            Y = y;
            Value = value;
            LastProjection = lastProjection;
        }

        public Envirnoment Environment;
        public int X;
        public int Y;
        public object Value;
        public HighVolumeEntityProjection LastProjection;
    }

    private readonly record struct AuthorityHydration(
        Envirnoment Environment,
        object Value,
        HighVolumeEntitySnapshot Snapshot);
}

internal static class WorldObjectEcsShadowBridge
{
    private static WorldObjectEcsShadowHost _host;

    public static void Install(WorldObjectEcsShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(WorldObjectEcsShadowHost host)
    {
        Interlocked.CompareExchange(ref _host, null, host);
    }

    public static void NotifyUpsert(Envirnoment environment, int x, int y, CellType type, object value)
    {
        if (type is not (CellType.OS_ITEMOBJECT or CellType.OS_EVENTOBJECT)) return;
        Volatile.Read(ref _host)?.TryPublishUpsert(environment, x, y, value);
    }

    public static void NotifyDelete(Envirnoment environment, int x, int y, CellType type, object value)
    {
        if (type is not (CellType.OS_ITEMOBJECT or CellType.OS_EVENTOBJECT)) return;
        Volatile.Read(ref _host)?.TryPublishDelete(environment, x, y, value);
    }
}
