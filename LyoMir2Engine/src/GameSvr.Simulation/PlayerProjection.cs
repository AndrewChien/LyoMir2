using DefaultEcs;

namespace GameSvr.Simulation;

public record struct PlayerIdentityComponent
{
    public EntityId Entity;
    public int ExternalObjectId;
}

public record struct PlayerVisibilityComponent
{
    public int ViewRange;
    public int VisibleActors;
    public int VisibleItems;
    public int VisibleEvents;
    public byte IsVisibilityActive;
}

public record struct PlayerMovementComponent
{
    public int DestinationX;
    public int DestinationY;
    public int WalkSpeed;
    public int WalkStep;
    public int WalkCount;
    public int LastWalkTick;
}

public record struct PlayerVitalsComponent
{
    public int Health;
    public int MaxHealth;
    public int Mana;
    public int MaxMana;
}

public record struct PlayerCombatHotComponent
{
    public int Attack;
    public int Magic;
    public int Taoism;
    public int Defense;
    public int MagicDefense;
    public int TargetExternalObjectId;
    public int LastAttackTick;
    public int NextAttackDelay;
    public int AttackSpeed;
    public byte Accuracy;
    public byte Agility;
}

public record struct PlayerRuntimeFlagsComponent
{
    public byte IsDead;
    public byte IsGhost;
}

public readonly struct ActivePlayerProjectionTag;

public readonly record struct PlayerProjectionUpdate(
    int ExternalObjectId,
    TransformComponent Transform,
    PlayerVisibilityComponent Visibility,
    PlayerMovementComponent Movement,
    PlayerVitalsComponent Vitals,
    PlayerCombatHotComponent Combat,
    PlayerRuntimeFlagsComponent RuntimeFlags);

public readonly record struct PlayerProjectionSnapshot(
    PlayerIdentityComponent Identity,
    TransformComponent Transform,
    PlayerVisibilityComponent Visibility,
    PlayerMovementComponent Movement,
    PlayerVitalsComponent Vitals,
    PlayerCombatHotComponent Combat,
    PlayerRuntimeFlagsComponent RuntimeFlags);

/// <summary>
/// Stable, read-only connection from a player domain identity to one projection-world entity.
/// The world instance prevents a handle from becoming valid again after host recreation.
/// </summary>
public readonly record struct PlayerProjectionHandle(
    long WorldInstanceId,
    int ExternalObjectId,
    EntityId Entity)
{
    public static PlayerProjectionHandle Invalid => default;

    public bool IsValid => WorldInstanceId != 0 && ExternalObjectId > 0 && Entity.IsValid;

    public TBaseObjectEcsHandle ToFacadeHandle() => IsValid
        ? new TBaseObjectEcsHandle(TBaseObjectEcsKind.Player, WorldInstanceId, ExternalObjectId, Entity)
        : TBaseObjectEcsHandle.Invalid;
}

/// <summary>
/// Read-only ECS projection of player hot state. Domain objects remain authoritative and no ECS storage handle is exposed.
/// </summary>
public sealed class DefaultEcsPlayerProjectionWorld : IDisposable
{
    private readonly World _world;
    private readonly EntityRegistry _registry;
    private readonly EntitySet _activePlayers;
    private readonly Dictionary<int, EntityId> _externalEntities;
    private Entity[] _entitiesByIndex;
    private readonly int _maxEntities;
    private readonly long _worldInstanceId;
    private bool _disposed;

    public DefaultEcsPlayerProjectionWorld(int maxEntities = 4096)
    {
        if (maxEntities <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntities));
        }

        PlayerProjectionSchema.EnsureValid();
        _maxEntities = maxEntities;
        _worldInstanceId = AllocateWorldInstanceId();
        _world = new World(maxEntities);
        _registry = new EntityRegistry(maxEntities);
        _externalEntities = new Dictionary<int, EntityId>(maxEntities);
        _entitiesByIndex = new Entity[maxEntities];
        _activePlayers = _world.GetEntities()
            .With<PlayerIdentityComponent>()
            .With<TransformComponent>()
            .With<PlayerVisibilityComponent>()
            .With<PlayerMovementComponent>()
            .With<PlayerVitalsComponent>()
            .With<PlayerCombatHotComponent>()
            .With<ActivePlayerProjectionTag>()
            .AsSet();
    }

    public int AliveCount => _registry.AliveCount;

    public long WorldInstanceId => _worldInstanceId;

    public bool TryGetEntity(int externalObjectId, out EntityId entity)
    {
        ThrowIfDisposed();
        return _externalEntities.TryGetValue(externalObjectId, out entity) && _registry.IsAlive(entity);
    }

    public bool TryGetHandle(int externalObjectId, out PlayerProjectionHandle handle)
    {
        ThrowIfDisposed();
        if (_externalEntities.TryGetValue(externalObjectId, out EntityId entity) && _registry.IsAlive(entity))
        {
            handle = new PlayerProjectionHandle(_worldInstanceId, externalObjectId, entity);
            return true;
        }

        handle = PlayerProjectionHandle.Invalid;
        return false;
    }

    public bool TryGetFacadeHandle(int externalObjectId, out TBaseObjectEcsHandle handle)
    {
        if (TryGetHandle(externalObjectId, out PlayerProjectionHandle playerHandle))
        {
            handle = playerHandle.ToFacadeHandle();
            return true;
        }

        handle = TBaseObjectEcsHandle.Invalid;
        return false;
    }

    public bool TryUpsert(in PlayerProjectionUpdate update, out EntityId entity)
    {
        ThrowIfDisposed();
        if (update.ExternalObjectId <= 0)
        {
            entity = EntityId.Invalid;
            return false;
        }

        if (_externalEntities.TryGetValue(update.ExternalObjectId, out entity) && _registry.IsAlive(entity))
        {
            SetComponents(_entitiesByIndex[entity.Index], update);
            return true;
        }

        if (_registry.AliveCount >= _maxEntities)
        {
            entity = EntityId.Invalid;
            return false;
        }

        entity = _registry.Create();
        Entity storage = _world.CreateEntity();
        storage.Set(new PlayerIdentityComponent
        {
            Entity = entity,
            ExternalObjectId = update.ExternalObjectId
        });
        SetComponents(storage, update);
        storage.Set<ActivePlayerProjectionTag>();
        _entitiesByIndex[entity.Index] = storage;
        _externalEntities.Add(update.ExternalObjectId, entity);
        return true;
    }

    public bool TryRemove(int externalObjectId)
    {
        ThrowIfDisposed();
        if (!_externalEntities.Remove(externalObjectId, out EntityId entity) || !_registry.IsAlive(entity))
        {
            return false;
        }

        _entitiesByIndex[entity.Index].Dispose();
        _entitiesByIndex[entity.Index] = default;
        return _registry.Destroy(entity);
    }

    public bool TryGetSnapshot(EntityId entity, out PlayerProjectionSnapshot snapshot)
    {
        ThrowIfDisposed();
        return TryGetSnapshotCore(entity, out snapshot);
    }

    private bool TryGetSnapshotCore(EntityId entity, out PlayerProjectionSnapshot snapshot)
    {
        if (!_registry.IsAlive(entity))
        {
            snapshot = default;
            return false;
        }

        Entity storage = _entitiesByIndex[entity.Index];
        snapshot = new PlayerProjectionSnapshot(
            storage.Get<PlayerIdentityComponent>(),
            storage.Get<TransformComponent>(),
            storage.Get<PlayerVisibilityComponent>(),
            storage.Get<PlayerMovementComponent>(),
            storage.Get<PlayerVitalsComponent>(),
            storage.Get<PlayerCombatHotComponent>(),
            storage.Get<PlayerRuntimeFlagsComponent>());
        return true;
    }

    public bool TryGetSnapshot(PlayerProjectionHandle handle, out PlayerProjectionSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (!handle.IsValid || handle.WorldInstanceId != _worldInstanceId ||
            !TryGetSnapshotCore(handle.Entity, out snapshot))
        {
            snapshot = default;
            return false;
        }

        return snapshot.Identity.ExternalObjectId == handle.ExternalObjectId &&
               snapshot.Identity.Entity == handle.Entity;
    }

    public bool TryGetFacadeSnapshot(TBaseObjectEcsHandle handle, out TBaseObjectEcsSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (handle.Kind != TBaseObjectEcsKind.Player || handle.AuthorityScopeId != _worldInstanceId ||
            !TryGetSnapshotCore(handle.Entity, out PlayerProjectionSnapshot player) ||
            player.Identity.ExternalObjectId != handle.ExternalObjectId || player.Identity.Entity != handle.Entity)
        {
            snapshot = default;
            return false;
        }

        snapshot = new TBaseObjectEcsSnapshot(
            handle,
            TBaseObjectAuthorityOwner.DomainObject,
            TBaseObjectWriteRoute.DomainApi,
            player.Transform,
            player.Vitals.Health,
            player.Vitals.MaxHealth,
            player.Vitals.Mana,
            player.Vitals.MaxMana,
            player.Combat.TargetExternalObjectId,
            (uint)(player.RuntimeFlags.IsDead | (player.RuntimeFlags.IsGhost << 1)));
        return true;
    }

    public ulong ComputeStateHash()
    {
        ThrowIfDisposed();
        ulong hash = 14695981039346656037UL;
        foreach (Entity storage in _activePlayers.GetEntities())
        {
            ref PlayerIdentityComponent identity = ref storage.Get<PlayerIdentityComponent>();
            ref TransformComponent transform = ref storage.Get<TransformComponent>();
            ref PlayerVisibilityComponent visibility = ref storage.Get<PlayerVisibilityComponent>();
            ref PlayerMovementComponent movement = ref storage.Get<PlayerMovementComponent>();
            ref PlayerVitalsComponent vitals = ref storage.Get<PlayerVitalsComponent>();
            ref PlayerCombatHotComponent combat = ref storage.Get<PlayerCombatHotComponent>();
            ref PlayerRuntimeFlagsComponent flags = ref storage.Get<PlayerRuntimeFlagsComponent>();
            Add(ref hash, identity.ExternalObjectId);
            Add(ref hash, transform.MapId);
            Add(ref hash, transform.X);
            Add(ref hash, transform.Y);
            Add(ref hash, transform.Direction);
            Add(ref hash, visibility.ViewRange);
            Add(ref hash, visibility.VisibleActors);
            Add(ref hash, visibility.VisibleItems);
            Add(ref hash, visibility.VisibleEvents);
            Add(ref hash, visibility.IsVisibilityActive);
            Add(ref hash, movement.DestinationX);
            Add(ref hash, movement.DestinationY);
            Add(ref hash, movement.WalkSpeed);
            Add(ref hash, movement.WalkStep);
            Add(ref hash, movement.WalkCount);
            Add(ref hash, movement.LastWalkTick);
            Add(ref hash, vitals.Health);
            Add(ref hash, vitals.MaxHealth);
            Add(ref hash, vitals.Mana);
            Add(ref hash, vitals.MaxMana);
            Add(ref hash, combat.Attack);
            Add(ref hash, combat.Magic);
            Add(ref hash, combat.Taoism);
            Add(ref hash, combat.Defense);
            Add(ref hash, combat.MagicDefense);
            Add(ref hash, combat.TargetExternalObjectId);
            Add(ref hash, combat.LastAttackTick);
            Add(ref hash, combat.NextAttackDelay);
            Add(ref hash, combat.AttackSpeed);
            Add(ref hash, combat.Accuracy);
            Add(ref hash, combat.Agility);
            Add(ref hash, flags.IsDead);
            Add(ref hash, flags.IsGhost);
        }
        return hash;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _activePlayers.Dispose();
        _world.Dispose();
        _disposed = true;
    }

    private static void SetComponents(Entity storage, in PlayerProjectionUpdate update)
    {
        storage.Set(update.Transform);
        storage.Set(update.Visibility);
        storage.Set(update.Movement);
        storage.Set(update.Vitals);
        storage.Set(update.Combat);
        storage.Set(update.RuntimeFlags);
    }

    private static void Add(ref ulong hash, byte value) => Add(ref hash, (uint)value);

    private static long AllocateWorldInstanceId()
    {
        return EcsAuthorityScopeId.Allocate();
    }

    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((uint)value));

    private static void Add(ref ulong hash, uint value)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
