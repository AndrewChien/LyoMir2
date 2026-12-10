using System.Globalization;

namespace GameSvr.Simulation;

public enum MonsterEcsRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

public sealed record MonsterEcsRolloutOptions(MonsterEcsRolloutMode Mode, int MaxEntities, int StructuralCapacity)
{
    public const string ModeEnvironmentVariable = "LYOMIR_ECS_MONSTER_MODE";
    public const string MaxEntitiesEnvironmentVariable = "LYOMIR_ECS_MONSTER_MAX_ENTITIES";
    public const string StructuralCapacityEnvironmentVariable = "LYOMIR_ECS_MONSTER_STRUCTURAL_CAPACITY";

    public static MonsterEcsRolloutOptions FromEnvironment(Func<string, string?>? readVariable = null)
    {
        readVariable ??= Environment.GetEnvironmentVariable;
        return new(ParseMode(readVariable(ModeEnvironmentVariable)), ParsePositive(readVariable(MaxEntitiesEnvironmentVariable), 100_000), ParsePositive(readVariable(StructuralCapacityEnvironmentVariable), 65_536));
    }

    private static MonsterEcsRolloutMode ParseMode(string? value) => value?.Trim().ToUpperInvariant() switch
    {
        "SHADOW" or "OBSERVE" or "1" => MonsterEcsRolloutMode.Shadow,
        "AUTHORITY" or "AUTHORITATIVE" or "2" => MonsterEcsRolloutMode.Authority,
        _ => MonsterEcsRolloutMode.Disabled
    };

    private static int ParsePositive(string? value, int fallback) =>
        int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0 ? parsed : fallback;
}

public readonly record struct LegacyMonsterProjection(
    int ExternalObjectId, int TemplateId, int MapId, int X, int Y, byte Direction,
    int DestinationX, int DestinationY, int MoveIntervalMilliseconds, int NextMoveTick,
    int CurrentHealth, int MaximumHealth, int Attack, int Defense, int MagicDefense,
    int Accuracy, int Agility, int TargetExternalObjectId, int NextThinkTick,
    int ThinkIntervalMilliseconds, int AttackCooldownMilliseconds, int SkillCooldownMilliseconds,
    int SpawnDefinitionId, int HomeX, int HomeY, int HomeRange, uint StatusFlags,
    int AiFlags = 0, uint AiRandomState = 0, byte CooldownReadyFlags = 0,
    int MasterExternalObjectId = 0, int MasterRoyaltyTick = 0, int MasterTick = 0,
    int SummonKillCount = 0, byte SummonExperienceLevel = 0, byte SummonMakeLevel = 0,
    byte SummonAttackMode = 0, byte SummonFlags = 0);

public readonly record struct MonsterEcsShadowTickResult(
    bool Matched, int Observed, int Spawned, int Destroyed, int Synchronized, int Rejected,
    ulong LegacyHash, ulong EcsHash);

public readonly record struct MonsterEcsShadowMetrics(
    long EvaluatedTicks, long MatchedTicks, long DivergedTicks, long Spawned, long Destroyed,
    long Synchronized, long Rejected, ulong LastLegacyHash, ulong LastEcsHash);

/// <summary>Maintains the deterministic monster ECS mirror used by shadow validation and authority hydration.</summary>
public sealed class MonsterEcsShadowRunner : IDisposable
{
    private readonly IMonsterEcsWorld _world;
    private readonly long _authorityScopeId;
    private readonly HashSet<int> _activeIds = new();
    private readonly HashSet<int> _seenIds = new();
    private LegacyMonsterProjection[] _projections;
    private int[] _removedIds;
    private LegacyHashRow[] _hashRows;
    private int _projectionCount;
    private int _observationRejected;
    private bool _tickOpen;
    private bool _disposed;
    private long _evaluatedTicks, _matchedTicks, _divergedTicks, _spawned, _destroyed, _synchronized, _rejected;
    private ulong _lastLegacyHash, _lastEcsHash;

    public MonsterEcsShadowRunner(IMonsterEcsWorld world, int initialObservationCapacity = 1024)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (initialObservationCapacity <= 0) throw new ArgumentOutOfRangeException(nameof(initialObservationCapacity));
        _world = world;
        _authorityScopeId = EcsAuthorityScopeId.Allocate();
        _projections = new LegacyMonsterProjection[initialObservationCapacity];
        _removedIds = new int[initialObservationCapacity];
        _hashRows = new LegacyHashRow[initialObservationCapacity];
    }

    public MonsterEcsShadowMetrics Metrics => new(_evaluatedTicks, _matchedTicks, _divergedTicks, _spawned, _destroyed, _synchronized, _rejected, _lastLegacyHash, _lastEcsHash);

    public MonsterCooldownSchedulerMode EffectiveCooldownSchedulerMode => _world.EffectiveCooldownSchedulerMode;

    public MonsterCooldownSchedulerMetrics CooldownSchedulerMetrics => _world.CooldownSchedulerMetrics;

    public string CooldownSchedulerFallbackReason => _world.CooldownSchedulerFallbackReason;

    public bool TryGetFacadeHandle(int externalObjectId, out TBaseObjectEcsHandle handle)
    {
        ThrowIfDisposed();
        if (_world.TryGetEntity(externalObjectId, out EntityId entity))
        {
            handle = new TBaseObjectEcsHandle(
                TBaseObjectEcsKind.Monster, _authorityScopeId, externalObjectId, entity);
            return true;
        }

        handle = TBaseObjectEcsHandle.Invalid;
        return false;
    }

    public bool TryGetFacadeSnapshot(
        TBaseObjectEcsHandle handle,
        TBaseObjectAuthorityOwner authorityOwner,
        TBaseObjectWriteRoute writeRoute,
        out TBaseObjectEcsSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (!TBaseObjectEcsFacadePolicy.IsValid(authorityOwner, writeRoute) ||
            handle.Kind != TBaseObjectEcsKind.Monster || handle.AuthorityScopeId != _authorityScopeId ||
            !_world.TryGetSnapshot(handle.Entity, out MonsterSnapshot monster) ||
            monster.Identity.ExternalObjectId != handle.ExternalObjectId || monster.Identity.Entity != handle.Entity)
        {
            snapshot = default;
            return false;
        }

        snapshot = new TBaseObjectEcsSnapshot(
            handle,
            authorityOwner,
            writeRoute,
            monster.Transform,
            monster.Health.Current,
            monster.Health.Maximum,
            0,
            0,
            monster.Target.ExternalObjectId,
            monster.Status.Flags);
        return true;
    }

    public bool TryGetSnapshot(int externalObjectId, out MonsterSnapshot snapshot)
    {
        ThrowIfDisposed();
        if (_world.TryGetEntity(externalObjectId, out EntityId entity))
        {
            return _world.TryGetSnapshot(entity, out snapshot);
        }

        snapshot = default;
        return false;
    }

    public bool TrySubmitScriptCommand(int externalObjectId, in MonsterScriptCommandData command)
    {
        ThrowIfDisposed();
        return _world.TryGetEntity(externalObjectId, out EntityId entity) &&
               _world.ScriptCommands.TryEnqueue(entity, command);
    }

    public MonsterScriptCommandPlaybackResult ApplyScriptCommands(int maxCommands)
    {
        ThrowIfDisposed();
        return _world.ApplyScriptCommands(maxCommands);
    }

    public MonsterScriptCommandBufferMetrics ScriptCommandBufferMetrics => _world.ScriptCommands.Metrics;

    public int ClearScriptCommands()
    {
        ThrowIfDisposed();
        return _world.ScriptCommands.Clear();
    }

    public void AdvanceCooldowns(int elapsedMilliseconds)
    {
        ThrowIfDisposed();
        _world.AdvanceCooldowns(elapsedMilliseconds);
    }

    public void BeginTick()
    {
        ThrowIfDisposed();
        if (_tickOpen) throw new InvalidOperationException("The previous shadow tick has not completed.");
        _projectionCount = 0;
        _observationRejected = 0;
        _seenIds.Clear();
        _tickOpen = true;
    }

    public void RejectObservation()
    {
        ThrowIfDisposed();
        if (!_tickOpen) throw new InvalidOperationException("BeginTick must be called first.");
        _observationRejected++;
    }

    public bool Observe(in LegacyMonsterProjection projection)
    {
        ThrowIfDisposed();
        if (!_tickOpen) throw new InvalidOperationException("BeginTick must be called first.");
        if (projection.ExternalObjectId <= 0 || !_seenIds.Add(projection.ExternalObjectId))
        {
            _observationRejected++;
            return false;
        }

        EnsureProjectionCapacity(_projectionCount + 1);
        _projections[_projectionCount++] = projection;
        if (!_world.TryGetEntity(projection.ExternalObjectId, out _))
        {
            MonsterSpawn spawn = CreateSpawn(projection, EntityId.Invalid);
            if (!_world.StructuralChanges.TrySpawn(spawn)) _observationRejected++;
        }
        return true;
    }

    public MonsterEcsShadowTickResult CompleteTick()
    {
        ThrowIfDisposed();
        if (!_tickOpen) throw new InvalidOperationException("BeginTick must be called first.");
        try
        {
            StructuralPlaybackResult spawnResult = _world.ApplyStructuralChanges();
            var synchronized = 0;
            var rejected = _observationRejected + spawnResult.Rejected;
            for (var i = 0; i < _projectionCount; i++)
            {
                ref readonly LegacyMonsterProjection projection = ref _projections[i];
                if (!_world.TryGetEntity(projection.ExternalObjectId, out EntityId entity))
                {
                    rejected++;
                    continue;
                }
                _activeIds.Add(projection.ExternalObjectId);
                MonsterStateUpdate update = CreateUpdate(projection, ResolveTarget(projection.TargetExternalObjectId));
                if (_world.TrySynchronize(entity, update)) synchronized++; else rejected++;
            }

            var removedCount = 0;
            foreach (var objectId in _activeIds)
            {
                if (_seenIds.Contains(objectId)) continue;
                EnsureRemovalCapacity(removedCount + 1);
                _removedIds[removedCount++] = objectId;
                if (!_world.TryGetEntity(objectId, out EntityId entity) || !_world.StructuralChanges.TryDestroy(entity)) rejected++;
            }

            StructuralPlaybackResult destroyResult = _world.ApplyStructuralChanges();
            rejected += destroyResult.Rejected;
            for (var i = 0; i < removedCount; i++)
            {
                if (!_world.TryGetEntity(_removedIds[i], out _)) _activeIds.Remove(_removedIds[i]);
            }

            ulong legacyHash = ComputeLegacyHash();
            ulong ecsHash = _world.ComputeStateHash();
            bool matched = rejected == 0 && legacyHash == ecsHash;
            _evaluatedTicks++;
            if (matched) _matchedTicks++; else _divergedTicks++;
            _spawned += spawnResult.Applied;
            _destroyed += destroyResult.Applied;
            _synchronized += synchronized;
            _rejected += rejected;
            _lastLegacyHash = legacyHash;
            _lastEcsHash = ecsHash;
            return new(matched, _projectionCount, spawnResult.Applied, destroyResult.Applied, synchronized, rejected, legacyHash, ecsHash);
        }
        finally
        {
            _tickOpen = false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _world.Dispose();
        _disposed = true;
    }

    private EntityId ResolveTarget(int objectId) => objectId > 0 && _seenIds.Contains(objectId) && _world.TryGetEntity(objectId, out EntityId entity) ? entity : EntityId.Invalid;

    private ulong ComputeLegacyHash()
    {
        EnsureHashCapacity(_projectionCount);
        for (var i = 0; i < _projectionCount; i++)
        {
            LegacyMonsterProjection projection = _projections[i];
            _world.TryGetEntity(projection.ExternalObjectId, out EntityId entity);
            _hashRows[i] = new(entity, ResolveTarget(projection.TargetExternalObjectId), projection);
        }
        Array.Sort(_hashRows, 0, _projectionCount);
        var hash = 14695981039346656037UL;
        for (var i = 0; i < _projectionCount; i++)
        {
            ref readonly LegacyHashRow row = ref _hashRows[i];
            LegacyMonsterProjection p = row.Projection;
            Add(ref hash, row.Entity.Packed); Add(ref hash, p.ExternalObjectId); Add(ref hash, p.TemplateId);
            Add(ref hash, p.MapId); Add(ref hash, p.X); Add(ref hash, p.Y); Add(ref hash, p.Direction);
            Add(ref hash, p.DestinationX); Add(ref hash, p.DestinationY); Add(ref hash, p.MoveIntervalMilliseconds); Add(ref hash, p.NextMoveTick);
            Add(ref hash, p.CurrentHealth); Add(ref hash, p.MaximumHealth);
            Add(ref hash, p.Attack); Add(ref hash, p.Defense); Add(ref hash, p.MagicDefense); Add(ref hash, p.Accuracy); Add(ref hash, p.Agility);
            Add(ref hash, row.Target.Packed); Add(ref hash, p.TargetExternalObjectId);
            Add(ref hash, p.NextThinkTick); Add(ref hash, p.ThinkIntervalMilliseconds); Add(ref hash, p.AiFlags); Add(ref hash, p.AiRandomState);
            Add(ref hash, p.AttackCooldownMilliseconds); Add(ref hash, p.SkillCooldownMilliseconds); Add(ref hash, p.CooldownReadyFlags);
            Add(ref hash, p.SpawnDefinitionId); Add(ref hash, p.HomeX); Add(ref hash, p.HomeY); Add(ref hash, p.HomeRange);
            Add(ref hash, p.StatusFlags);
            Add(ref hash, p.MasterExternalObjectId); Add(ref hash, p.MasterRoyaltyTick); Add(ref hash, p.MasterTick);
            Add(ref hash, p.SummonKillCount); Add(ref hash, p.SummonExperienceLevel); Add(ref hash, p.SummonMakeLevel);
            Add(ref hash, p.SummonAttackMode); Add(ref hash, p.SummonFlags);
        }
        return hash;
    }

    private static MonsterSpawn CreateSpawn(in LegacyMonsterProjection p, EntityId target) => new(
        p.ExternalObjectId, p.TemplateId, Transform(p), Movement(p), Health(p), Combat(p),
        new TargetComponent { Target = target, ExternalObjectId = p.TargetExternalObjectId }, Ai(p), Cooldown(p),
        new SpawnLinkComponent { SpawnDefinitionId = p.SpawnDefinitionId, HomeX = p.HomeX, HomeY = p.HomeY, HomeRange = p.HomeRange },
        new MonsterStatusComponent { Flags = p.StatusFlags }, Summon(p));

    private static MonsterStateUpdate CreateUpdate(in LegacyMonsterProjection p, EntityId target) => new(
        Transform(p), Movement(p), Health(p), Combat(p), new TargetComponent { Target = target, ExternalObjectId = p.TargetExternalObjectId }, Ai(p), Cooldown(p), new MonsterStatusComponent { Flags = p.StatusFlags }, Summon(p));
    private static TransformComponent Transform(in LegacyMonsterProjection p) => new() { MapId = p.MapId, X = p.X, Y = p.Y, Direction = p.Direction };
    private static MovementComponent Movement(in LegacyMonsterProjection p) => new() { DestinationX = p.DestinationX, DestinationY = p.DestinationY, Speed = p.MoveIntervalMilliseconds, NextMoveTick = p.NextMoveTick };
    private static HealthComponent Health(in LegacyMonsterProjection p) => new() { Current = p.CurrentHealth, Maximum = p.MaximumHealth };
    private static CombatComponent Combat(in LegacyMonsterProjection p) => new() { Attack = p.Attack, Defense = p.Defense, MagicDefense = p.MagicDefense, Accuracy = p.Accuracy, Agility = p.Agility };
    private static MonsterAiStateComponent Ai(in LegacyMonsterProjection p) => new()
    {
        NextThinkTick = p.NextThinkTick,
        ThinkInterval = p.ThinkIntervalMilliseconds,
        Flags = p.AiFlags,
        RandomState = p.AiRandomState
    };
    private static CooldownComponent Cooldown(in LegacyMonsterProjection p) => new()
    {
        AttackRemainingMilliseconds = p.AttackCooldownMilliseconds,
        SkillRemainingMilliseconds = p.SkillCooldownMilliseconds,
        ReadyFlags = p.CooldownReadyFlags
    };
    private static SummonLinkComponent Summon(in LegacyMonsterProjection p) => new()
    {
        MasterExternalObjectId = p.MasterExternalObjectId,
        RoyaltyTick = p.MasterRoyaltyTick,
        MasterTick = p.MasterTick,
        KillCount = p.SummonKillCount,
        ExperienceLevel = p.SummonExperienceLevel,
        MakeLevel = p.SummonMakeLevel,
        AttackMode = p.SummonAttackMode,
        Flags = p.SummonFlags
    };

    private void EnsureProjectionCapacity(int required) { if (required > _projections.Length) Array.Resize(ref _projections, Grow(_projections.Length, required)); }
    private void EnsureRemovalCapacity(int required) { if (required > _removedIds.Length) Array.Resize(ref _removedIds, Grow(_removedIds.Length, required)); }
    private void EnsureHashCapacity(int required) { if (required > _hashRows.Length) Array.Resize(ref _hashRows, Grow(_hashRows.Length, required)); }
    private static int Grow(int current, int required) { var capacity = checked(current * 2); while (capacity < required) capacity = checked(capacity * 2); return capacity; }
    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((ulong)(uint)value));
    private static void Add(ref ulong hash, byte value) => Add(ref hash, (ulong)value);
    private static void Add(ref ulong hash, uint value) => Add(ref hash, (ulong)value);
    private static void Add(ref ulong hash, ulong value) { hash ^= value; hash *= 1099511628211UL; }
    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);

    private readonly record struct LegacyHashRow(EntityId Entity, EntityId Target, LegacyMonsterProjection Projection) : IComparable<LegacyHashRow>
    {
        public int CompareTo(LegacyHashRow other)
        {
            int byIndex = Entity.Index.CompareTo(other.Entity.Index);
            return byIndex != 0 ? byIndex : Projection.ExternalObjectId.CompareTo(other.Projection.ExternalObjectId);
        }
    }
}
