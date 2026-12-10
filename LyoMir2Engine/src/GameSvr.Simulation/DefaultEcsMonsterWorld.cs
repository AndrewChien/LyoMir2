using DefaultEcs;

namespace GameSvr.Simulation;

/// <summary>
/// DefaultEcs infrastructure adapter. Public simulation contracts never expose DefaultEcs entities or queries.
/// </summary>
public sealed class DefaultEcsMonsterWorld : IMonsterEcsWorld
{
    private readonly World _world;
    private readonly EntityRegistry _registry;
    private readonly EntitySet _activeMonsters;
    private readonly Dictionary<int, EntityId> _externalEntities;
    private readonly IMonsterTemplateCatalog _templates;
    private readonly UniformGridSpatialIndex _spatialIndex;
    private readonly int _maxEntities;
    private readonly BoundedTimerWheel? _cooldownWheel;
    private readonly TimerWheelHandle[]? _attackCooldownTimers;
    private readonly TimerWheelHandle[]? _skillCooldownTimers;
    private readonly TimerWheelExpiration[]? _cooldownExpirations;
    private Entity[] _entitiesByIndex;
    private MonsterCooldownSchedulerMode _effectiveCooldownSchedulerMode;
    private string _cooldownSchedulerFallbackReason = string.Empty;
    private long _cooldownNowMilliseconds;
    private long _cooldownScheduled;
    private long _cooldownRescheduled;
    private long _cooldownCancelled;
    private long _cooldownExpired;
    private long _cooldownBucketsVisited;
    private long _cooldownEntriesInspected;
    private long _cooldownLegacyEntitiesScanned;
    private long _cooldownShadowDivergences;
    private long _cooldownFallbacks;
    private bool _disposed;

    public DefaultEcsMonsterWorld(
        int maxEntities = 1024,
        int structuralCapacity = 4096,
        IMonsterTemplateCatalog? templates = null,
        MonsterCooldownSchedulerRollout? cooldownScheduler = null,
        int scriptCommandCapacity = 4096)
    {
        if (maxEntities <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxEntities));
        }

        _maxEntities = maxEntities;
        _world = new World(maxEntities);
        _registry = new EntityRegistry(maxEntities);
        _externalEntities = new Dictionary<int, EntityId>(maxEntities);
        _templates = templates ?? MonsterTemplateCatalog.Empty;
        _spatialIndex = new UniformGridSpatialIndex(maxEntities);
        _entitiesByIndex = new Entity[maxEntities];
        MonsterCooldownSchedulerRollout scheduler = cooldownScheduler ?? MonsterCooldownSchedulerRollout.Disabled;
        _effectiveCooldownSchedulerMode = scheduler.Mode;
        if (scheduler.Mode != MonsterCooldownSchedulerMode.Disabled)
        {
            int timerCapacity = checked(maxEntities * 2);
            _cooldownWheel = new BoundedTimerWheel(timerCapacity, scheduler.BucketCount, scheduler.ResolutionMilliseconds);
            _attackCooldownTimers = new TimerWheelHandle[maxEntities];
            _skillCooldownTimers = new TimerWheelHandle[maxEntities];
            _cooldownExpirations = new TimerWheelExpiration[timerCapacity];
        }
        StructuralChanges = new MonsterEntityCommandBuffer(structuralCapacity);
        ScriptCommands = new MonsterScriptCommandBuffer(scriptCommandCapacity);
        _activeMonsters = _world.GetEntities()
            .With<MonsterIdentityComponent>()
            .With<TransformComponent>()
            .With<HealthComponent>()
            .With<CooldownComponent>()
            .With<SummonLinkComponent>()
            .With<ActiveMonsterTag>()
            .AsSet();
    }

    public MonsterEntityCommandBuffer StructuralChanges { get; }

    public MonsterScriptCommandBuffer ScriptCommands { get; }

    public int AliveCount => _registry.AliveCount;

    public ISpatialIndex SpatialIndex => _spatialIndex;

    public MonsterCooldownSchedulerMode EffectiveCooldownSchedulerMode => _effectiveCooldownSchedulerMode;

    public string CooldownSchedulerFallbackReason => _cooldownSchedulerFallbackReason;

    public MonsterCooldownSchedulerMetrics CooldownSchedulerMetrics => new(
        _cooldownScheduled,
        _cooldownRescheduled,
        _cooldownCancelled,
        _cooldownExpired,
        _cooldownBucketsVisited,
        _cooldownEntriesInspected,
        _cooldownLegacyEntitiesScanned,
        _cooldownShadowDivergences,
        _cooldownFallbacks);

    public bool TryGetEntity(int externalObjectId, out EntityId entity) =>
        _externalEntities.TryGetValue(externalObjectId, out entity) && _registry.IsAlive(entity);

    public bool TrySynchronize(EntityId entity, in MonsterStateUpdate update)
    {
        if (!_registry.IsAlive(entity))
        {
            return false;
        }

        Entity storage = _entitiesByIndex[entity.Index];
        if (!_spatialIndex.TryUpdate(
                entity,
                update.Transform.MapId,
                update.Transform.X,
                update.Transform.Y,
                SpatialLayer.Monster))
        {
            return false;
        }

        storage.Set(update.Transform);
        storage.Set(update.Movement);
        storage.Set(update.Health);
        storage.Set(update.Combat);
        storage.Set(update.Target);
        storage.Set(update.AiState);
        SynchronizeCooldownTimers(entity, update.Cooldown);
        storage.Set(update.Cooldown);
        storage.Set(update.Status);
        storage.Set(update.Summon);
        return true;
    }

    public bool TryGetSnapshot(EntityId entity, out MonsterSnapshot snapshot)
    {
        if (!_registry.IsAlive(entity))
        {
            snapshot = default;
            return false;
        }

        Entity storage = _entitiesByIndex[entity.Index];
        snapshot = new MonsterSnapshot(
            storage.Get<MonsterIdentityComponent>(),
            storage.Get<TransformComponent>(),
            storage.Get<MovementComponent>(),
            storage.Get<HealthComponent>(),
            storage.Get<CombatComponent>(),
            storage.Get<TargetComponent>(),
            storage.Get<MonsterAiStateComponent>(),
            GetCooldownSnapshot(entity, storage.Get<CooldownComponent>()),
            storage.Get<SpawnLinkComponent>(),
            storage.Get<MonsterStatusComponent>(),
            storage.Get<SummonLinkComponent>());
        return true;
    }

    public bool TryGetTemplate(EntityId entity, out MonsterTemplate template)
    {
        if (!_registry.IsAlive(entity))
        {
            template = null!;
            return false;
        }

        var templateId = _entitiesByIndex[entity.Index].Get<MonsterIdentityComponent>().TemplateId;
        return _templates.TryGet(templateId, out template);
    }
    public StructuralPlaybackResult ApplyStructuralChanges()
    {
        ThrowIfDisposed();
        var applied = 0;
        var rejected = 0;
        foreach (ref readonly MonsterStructuralCommand command in StructuralChanges.Commands)
        {
            var success = command.Kind switch
            {
                MonsterStructuralCommandKind.Spawn => ApplySpawn(command.SpawnData),
                MonsterStructuralCommandKind.Destroy => ApplyDestroy(command.Entity),
                _ => false
            };

            if (success)
            {
                applied++;
            }
            else
            {
                rejected++;
            }
        }

        StructuralChanges.Clear();
        return new StructuralPlaybackResult(applied, rejected);
    }

    public MonsterScriptCommandPlaybackResult ApplyScriptCommands(int maxCommands)
    {
        ThrowIfDisposed();
        if (maxCommands <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxCommands));
        }

        var applied = 0;
        var rejected = 0;
        var stale = 0;
        long firstSequence = 0;
        long lastSequence = 0;
        while (applied + rejected + stale < maxCommands && ScriptCommands.TryDequeue(out MonsterScriptCommand command))
        {
            if (firstSequence == 0) firstSequence = command.Sequence;
            lastSequence = command.Sequence;
            switch (ApplyScriptCommand(command))
            {
                case MonsterScriptCommandApplyStatus.Applied:
                    applied++;
                    break;
                case MonsterScriptCommandApplyStatus.Stale:
                    stale++;
                    break;
                default:
                    rejected++;
                    break;
            }
        }

        return new MonsterScriptCommandPlaybackResult(
            applied,
            rejected,
            stale,
            ScriptCommands.Count,
            firstSequence,
            lastSequence);
    }

    public void AdvanceCooldowns(int elapsedMilliseconds)
    {
        ThrowIfDisposed();
        if (elapsedMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(elapsedMilliseconds));
        }
        if (elapsedMilliseconds == 0) return;

        if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Disabled || _cooldownWheel == null)
        {
            AdvanceCooldownsLegacy(elapsedMilliseconds);
            return;
        }

        if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Shadow)
        {
            AdvanceCooldownsLegacy(elapsedMilliseconds);
        }

        _cooldownNowMilliseconds = checked(_cooldownNowMilliseconds + elapsedMilliseconds);
        TimerWheelAdvanceResult advance = _cooldownWheel.Advance(_cooldownNowMilliseconds, _cooldownExpirations);
        _cooldownBucketsVisited += advance.BucketsVisited;
        _cooldownEntriesInspected += advance.EntriesInspected;
        _cooldownExpired += advance.Expired;
        for (var index = 0; index < advance.Expired; index++)
        {
            ApplyCooldownExpiration(_cooldownExpirations![index]);
        }

        if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Shadow)
        {
            foreach (Entity entity in _activeMonsters.GetEntities())
            {
                ref MonsterIdentityComponent identity = ref entity.Get<MonsterIdentityComponent>();
                ref CooldownComponent cooldown = ref entity.Get<CooldownComponent>();
                CooldownComponent scheduled = GetScheduledCooldownSnapshot(identity.Entity, cooldown);
                if (scheduled.AttackRemainingMilliseconds != cooldown.AttackRemainingMilliseconds ||
                    scheduled.SkillRemainingMilliseconds != cooldown.SkillRemainingMilliseconds ||
                    scheduled.ReadyFlags != cooldown.ReadyFlags)
                {
                    _cooldownShadowDivergences++;
                }
            }
        }
    }
    public ulong ComputeStateHash()
    {
        ThrowIfDisposed();
        var hash = 14695981039346656037UL;
        for (var index = 0; index < _entitiesByIndex.Length; index++)
        {
            Entity storage = _entitiesByIndex[index];
            if (!storage.IsAlive)
            {
                continue;
            }

            ref MonsterIdentityComponent identity = ref storage.Get<MonsterIdentityComponent>();
            ref TransformComponent transform = ref storage.Get<TransformComponent>();
            ref MovementComponent movement = ref storage.Get<MovementComponent>();
            ref HealthComponent health = ref storage.Get<HealthComponent>();
            ref CombatComponent combat = ref storage.Get<CombatComponent>();
            ref TargetComponent target = ref storage.Get<TargetComponent>();
            ref MonsterAiStateComponent ai = ref storage.Get<MonsterAiStateComponent>();
            CooldownComponent cooldown = GetCooldownSnapshot(identity.Entity, storage.Get<CooldownComponent>());
            ref SpawnLinkComponent spawn = ref storage.Get<SpawnLinkComponent>();
            Add(ref hash, identity.Entity.Packed); Add(ref hash, identity.ExternalObjectId); Add(ref hash, identity.TemplateId);
            Add(ref hash, transform.MapId); Add(ref hash, transform.X); Add(ref hash, transform.Y); Add(ref hash, transform.Direction);
            Add(ref hash, movement.DestinationX); Add(ref hash, movement.DestinationY); Add(ref hash, movement.Speed); Add(ref hash, movement.NextMoveTick);
            Add(ref hash, health.Current); Add(ref hash, health.Maximum);
            Add(ref hash, combat.Attack); Add(ref hash, combat.Defense); Add(ref hash, combat.MagicDefense); Add(ref hash, combat.Accuracy); Add(ref hash, combat.Agility);
            Add(ref hash, target.Target.Packed); Add(ref hash, target.ExternalObjectId);
            Add(ref hash, ai.NextThinkTick); Add(ref hash, ai.ThinkInterval); Add(ref hash, ai.Flags); Add(ref hash, ai.RandomState);
            Add(ref hash, cooldown.AttackRemainingMilliseconds); Add(ref hash, cooldown.SkillRemainingMilliseconds); Add(ref hash, cooldown.ReadyFlags);
            Add(ref hash, spawn.SpawnDefinitionId); Add(ref hash, spawn.HomeX); Add(ref hash, spawn.HomeY); Add(ref hash, spawn.HomeRange);
            Add(ref hash, storage.Get<MonsterStatusComponent>().Flags);
            ref SummonLinkComponent summon = ref storage.Get<SummonLinkComponent>();
            Add(ref hash, summon.MasterExternalObjectId); Add(ref hash, summon.RoyaltyTick); Add(ref hash, summon.MasterTick);
            Add(ref hash, summon.KillCount); Add(ref hash, summon.ExperienceLevel); Add(ref hash, summon.MakeLevel);
            Add(ref hash, summon.AttackMode); Add(ref hash, summon.Flags);
        }

        return hash;
    }

    private void AdvanceCooldownsLegacy(int elapsedMilliseconds)
    {
        foreach (Entity entity in _activeMonsters.GetEntities())
        {
            ref CooldownComponent cooldown = ref entity.Get<CooldownComponent>();
            AdvanceLegacyCooldown(
                ref cooldown.AttackRemainingMilliseconds,
                ref cooldown.ReadyFlags,
                CooldownComponent.AttackReadyMask,
                elapsedMilliseconds);
            AdvanceLegacyCooldown(
                ref cooldown.SkillRemainingMilliseconds,
                ref cooldown.ReadyFlags,
                CooldownComponent.SkillReadyMask,
                elapsedMilliseconds);
            _cooldownLegacyEntitiesScanned++;
        }
    }

    private static void AdvanceLegacyCooldown(
        ref int remainingMilliseconds,
        ref byte readyFlags,
        byte readyMask,
        int elapsedMilliseconds)
    {
        if ((readyFlags & readyMask) != 0) return;
        if (remainingMilliseconds >= elapsedMilliseconds)
        {
            remainingMilliseconds -= elapsedMilliseconds;
            return;
        }

        remainingMilliseconds = 0;
        readyFlags |= readyMask;
    }

    private CooldownComponent GetCooldownSnapshot(EntityId entity, CooldownComponent stored)
    {
        return _effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Authority
            ? GetScheduledCooldownSnapshot(entity, stored)
            : stored;
    }

    private CooldownComponent GetScheduledCooldownSnapshot(EntityId entity, CooldownComponent stored)
    {
        if (_cooldownWheel == null || _attackCooldownTimers == null || _skillCooldownTimers == null)
            return stored;
        ApplyScheduledCooldownSnapshot(
            _attackCooldownTimers[entity.Index],
            CooldownComponent.AttackReadyMask,
            ref stored.AttackRemainingMilliseconds,
            ref stored.ReadyFlags);
        ApplyScheduledCooldownSnapshot(
            _skillCooldownTimers[entity.Index],
            CooldownComponent.SkillReadyMask,
            ref stored.SkillRemainingMilliseconds,
            ref stored.ReadyFlags);
        return stored;
    }

    private void ApplyScheduledCooldownSnapshot(
        TimerWheelHandle handle,
        byte readyMask,
        ref int remainingMilliseconds,
        ref byte readyFlags)
    {
        if (handle.IsValid && _cooldownWheel!.TryGetRemainingMilliseconds(
                handle,
                _cooldownNowMilliseconds,
                out int wheelRemaining))
        {
            remainingMilliseconds = Math.Max(0, wheelRemaining - 1);
            readyFlags = (byte)(readyFlags & ~readyMask);
            return;
        }

        remainingMilliseconds = 0;
        readyFlags |= readyMask;
    }

    private void SynchronizeCooldownTimers(EntityId entity, CooldownComponent cooldown)
    {
        if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Disabled || _cooldownWheel == null)
            return;
        if (!TrySynchronizeCooldownTimer(
                entity,
                0,
                Math.Max(0, cooldown.AttackRemainingMilliseconds),
                (cooldown.ReadyFlags & CooldownComponent.AttackReadyMask) != 0,
                ref _attackCooldownTimers![entity.Index]) ||
            !TrySynchronizeCooldownTimer(
                entity,
                1,
                Math.Max(0, cooldown.SkillRemainingMilliseconds),
                (cooldown.ReadyFlags & CooldownComponent.SkillReadyMask) != 0,
                ref _skillCooldownTimers![entity.Index]))
        {
            FallBackCooldownScheduler("Cooldown timer wheel capacity or handle validation failed.");
        }
    }

    private bool TrySynchronizeCooldownTimer(
        EntityId entity,
        byte kind,
        int remainingMilliseconds,
        bool ready,
        ref TimerWheelHandle handle)
    {
        if (ready)
        {
            if (handle.IsValid)
            {
                if (_cooldownWheel!.Cancel(handle)) _cooldownCancelled++;
                handle = default;
            }
            return true;
        }

        if (remainingMilliseconds == int.MaxValue) return false;
        int delayMilliseconds = remainingMilliseconds + 1;
        long due = checked(_cooldownNowMilliseconds + delayMilliseconds);
        if (handle.IsValid && _cooldownWheel!.TryGetDueMilliseconds(handle, out long existingDue))
        {
            if (existingDue == due) return true;
            if (!_cooldownWheel.TryReschedule(handle, _cooldownNowMilliseconds, delayMilliseconds)) return false;
            _cooldownRescheduled++;
            return true;
        }

        handle = default;
        if (!_cooldownWheel!.TrySchedule(
                entity.Index,
                entity.Generation,
                kind,
                _cooldownNowMilliseconds,
                delayMilliseconds,
                out handle))
        {
            return false;
        }
        _cooldownScheduled++;
        return true;
    }

    private void ApplyCooldownExpiration(in TimerWheelExpiration expiration)
    {
        TimerWheelHandle handle = expiration.Handle;
        var entity = new EntityId(handle.OwnerIndex, handle.OwnerGeneration);
        if (!_registry.IsAlive(entity)) return;

        Entity storage = _entitiesByIndex[entity.Index];
        ref CooldownComponent cooldown = ref storage.Get<CooldownComponent>();
        if (handle.Kind == 0 && _attackCooldownTimers![entity.Index] == handle)
        {
            _attackCooldownTimers[entity.Index] = default;
            if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Authority)
            {
                cooldown.AttackRemainingMilliseconds = 0;
                cooldown.ReadyFlags |= CooldownComponent.AttackReadyMask;
            }
        }
        else if (handle.Kind == 1 && _skillCooldownTimers![entity.Index] == handle)
        {
            _skillCooldownTimers[entity.Index] = default;
            if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Authority)
            {
                cooldown.SkillRemainingMilliseconds = 0;
                cooldown.ReadyFlags |= CooldownComponent.SkillReadyMask;
            }
        }
    }

    private void CancelCooldownTimers(int entityIndex)
    {
        if (_cooldownWheel == null || _attackCooldownTimers == null || _skillCooldownTimers == null) return;
        TimerWheelHandle attack = _attackCooldownTimers[entityIndex];
        if (attack.IsValid && _cooldownWheel.Cancel(attack)) _cooldownCancelled++;
        _attackCooldownTimers[entityIndex] = default;
        TimerWheelHandle skill = _skillCooldownTimers[entityIndex];
        if (skill.IsValid && _cooldownWheel.Cancel(skill)) _cooldownCancelled++;
        _skillCooldownTimers[entityIndex] = default;
    }

    private void FallBackCooldownScheduler(string reason)
    {
        if (_effectiveCooldownSchedulerMode == MonsterCooldownSchedulerMode.Disabled) return;
        _effectiveCooldownSchedulerMode = MonsterCooldownSchedulerMode.Disabled;
        _cooldownSchedulerFallbackReason = reason;
        _cooldownFallbacks++;
        for (var index = 0; index < _maxEntities; index++)
        {
            CancelCooldownTimers(index);
        }
    }

    private MonsterScriptCommandApplyStatus ApplyScriptCommand(in MonsterScriptCommand command)
    {
        if (!_registry.IsAlive(command.Entity))
        {
            return MonsterScriptCommandApplyStatus.Stale;
        }

        Entity storage = _entitiesByIndex[command.Entity.Index];
        MonsterScriptCommandData data = command.Data;
        switch (data.Kind)
        {
            case MonsterScriptCommandKind.SetPosition:
            {
                ref TransformComponent transform = ref storage.Get<TransformComponent>();
                if (!_spatialIndex.TryUpdate(command.Entity, transform.MapId, data.Value0, data.Value1, SpatialLayer.Monster))
                {
                    return MonsterScriptCommandApplyStatus.Rejected;
                }

                transform.X = data.Value0;
                transform.Y = data.Value1;
                transform.Direction = data.ByteValue;
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetMovement:
            {
                if (data.Value2 < 0) return MonsterScriptCommandApplyStatus.Rejected;
                ref MovementComponent movement = ref storage.Get<MovementComponent>();
                movement.DestinationX = data.Value0;
                movement.DestinationY = data.Value1;
                movement.Speed = data.Value2;
                movement.NextMoveTick = data.Value3;
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetHealth:
            {
                if (data.Value1 < 0) return MonsterScriptCommandApplyStatus.Rejected;
                ref HealthComponent health = ref storage.Get<HealthComponent>();
                health.Maximum = data.Value1;
                health.Current = Math.Clamp(data.Value0, 0, data.Value1);
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.ChangeHealth:
            {
                ref HealthComponent health = ref storage.Get<HealthComponent>();
                long changed = (long)health.Current + data.Value0;
                health.Current = (int)Math.Clamp(changed, 0L, Math.Max(0L, health.Maximum));
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetCombat:
            {
                if ((uint)data.Value3 > byte.MaxValue || (uint)data.Value4 > byte.MaxValue)
                {
                    return MonsterScriptCommandApplyStatus.Rejected;
                }

                ref CombatComponent combat = ref storage.Get<CombatComponent>();
                combat.Attack = data.Value0;
                combat.Defense = data.Value1;
                combat.MagicDefense = data.Value2;
                combat.Accuracy = data.Value3;
                combat.Agility = data.Value4;
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetTarget:
            {
                if (data.Value0 < 0) return MonsterScriptCommandApplyStatus.Rejected;
                EntityId target = EntityId.Invalid;
                if (data.Value0 > 0 &&
                    (!_externalEntities.TryGetValue(data.Value0, out target) || !_registry.IsAlive(target)))
                {
                    return MonsterScriptCommandApplyStatus.Rejected;
                }

                ref TargetComponent targetComponent = ref storage.Get<TargetComponent>();
                targetComponent.Target = target;
                targetComponent.ExternalObjectId = Math.Max(0, data.Value0);
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetAiState:
            {
                if (data.Value1 < 0) return MonsterScriptCommandApplyStatus.Rejected;
                ref MonsterAiStateComponent ai = ref storage.Get<MonsterAiStateComponent>();
                ai.NextThinkTick = data.Value0;
                ai.ThinkInterval = data.Value1;
                ai.Flags = data.Value2;
                ai.RandomState = data.UnsignedValue;
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetCooldown:
            {
                if (data.Value0 < 0 || data.Value1 < 0) return MonsterScriptCommandApplyStatus.Rejected;
                var cooldown = new CooldownComponent
                {
                    AttackRemainingMilliseconds = data.Value0,
                    SkillRemainingMilliseconds = data.Value1,
                    ReadyFlags = data.ByteValue
                };
                SynchronizeCooldownTimers(command.Entity, cooldown);
                storage.Set(cooldown);
                return MonsterScriptCommandApplyStatus.Applied;
            }
            case MonsterScriptCommandKind.SetStatus:
            {
                ref MonsterStatusComponent status = ref storage.Get<MonsterStatusComponent>();
                status.Flags = data.UnsignedValue;
                return MonsterScriptCommandApplyStatus.Applied;
            }
            default:
                return MonsterScriptCommandApplyStatus.Rejected;
        }
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        ScriptCommands.Stop();
        _activeMonsters.Dispose();
        _world.Dispose();
        _disposed = true;
    }

    private bool ApplySpawn(in MonsterSpawn spawn)
    {
        if (_registry.AliveCount >= _maxEntities)
        {
            return false;
        }

        if (_templates.Count > 0 && !_templates.TryGet(spawn.TemplateId, out _))
        {
            return false;
        }

        if (_externalEntities.TryGetValue(spawn.ExternalObjectId, out EntityId existing) &&
            _registry.IsAlive(existing))
        {
            return false;
        }

        EntityId entity = _registry.Create();
        EnsureEntityCapacity(entity.Index + 1);
        Entity storage = _world.CreateEntity();
        storage.Set(new MonsterIdentityComponent
        {
            Entity = entity,
            ExternalObjectId = spawn.ExternalObjectId,
            TemplateId = spawn.TemplateId
        });
        storage.Set(spawn.Transform);
        storage.Set(spawn.Movement);
        storage.Set(spawn.Health);
        storage.Set(spawn.Combat);
        storage.Set(spawn.Target);
        storage.Set(spawn.AiState);
        SynchronizeCooldownTimers(entity, spawn.Cooldown);
        storage.Set(spawn.Cooldown);
        storage.Set(spawn.SpawnLink);
        storage.Set(spawn.Status);
        storage.Set(spawn.Summon);
        storage.Set<ActiveMonsterTag>();
        _entitiesByIndex[entity.Index] = storage;
        _externalEntities[spawn.ExternalObjectId] = entity;
        if (_spatialIndex.TryAdd(new SpatialEntry(
                entity,
                spawn.ExternalObjectId,
                spawn.Transform.MapId,
                spawn.Transform.X,
                spawn.Transform.Y,
                SpatialLayer.Monster)))
        {
            return true;
        }

        _externalEntities.Remove(spawn.ExternalObjectId);
        CancelCooldownTimers(entity.Index);
        _entitiesByIndex[entity.Index] = default;
        storage.Dispose();
        _registry.Destroy(entity);
        return false;
    }

    private bool ApplyDestroy(EntityId entity)
    {
        if (!_registry.IsAlive(entity))
        {
            return false;
        }

        Entity storage = _entitiesByIndex[entity.Index];
        var externalObjectId = storage.Get<MonsterIdentityComponent>().ExternalObjectId;
        if (!_spatialIndex.TryRemove(entity))
        {
            return false;
        }

        CancelCooldownTimers(entity.Index);
        storage.Dispose();
        _entitiesByIndex[entity.Index] = default;
        _externalEntities.Remove(externalObjectId);
        return _registry.Destroy(entity);
    }

    private void EnsureEntityCapacity(int required)
    {
        if (required <= _entitiesByIndex.Length)
        {
            return;
        }

        var capacity = checked(_entitiesByIndex.Length * 2);
        while (capacity < required)
        {
            capacity = checked(capacity * 2);
        }

        Array.Resize(ref _entitiesByIndex, capacity);
    }

    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((ulong)(uint)value));

    private static void Add(ref ulong hash, byte value) => Add(ref hash, (ulong)value);

    private static void Add(ref ulong hash, uint value) => Add(ref hash, (ulong)value);

    private static void Add(ref ulong hash, ulong value)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
