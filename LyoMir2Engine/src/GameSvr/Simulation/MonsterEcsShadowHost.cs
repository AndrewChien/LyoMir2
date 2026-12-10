using System.Collections.Frozen;
using GameSvr.Scripting;
using GameSvr.Simulation;
using EcsMonsterSnapshot = GameSvr.Simulation.MonsterSnapshot;
using SystemModule;

namespace GameSvr;

internal sealed class MonsterEcsShadowHost : IDisposable
{
    private const int VisibleActiveFlag = 1 << 16;
    private readonly FrozenDictionary<string, int> _templateIds;
    private readonly MonsterEcsShadowRunner _runner;
    private readonly ScriptEcsCommandOptions _scriptCommandOptions;
    private readonly object _scriptCommandGate = new();
    private readonly int _maxEntities;
    private readonly Dictionary<int, AuthorityBinding> _bindings;
    private readonly Dictionary<int, TBaseObject> _knownTargets;
    private readonly Dictionary<int, TBaseObject> _knownOwners;
    private readonly HashSet<int> _seenTargetIds;
    private readonly HashSet<int> _seenOwnerIds;
    private AuthorityHydration[] _hydrations;
    private int[] _removedTargetIds;
    private int[] _removedOwnerIds;
    private bool _authorityActive;
    private int _disposed;
    private long _hydratedMonsters;
    private long _authorityFallbacks;
    private int _lastAuthorityCommitTick;
    private bool _hasAuthorityCommitTick;
    private long _scriptCommandRejected;
    private long _scriptCommandApplied;
    private long _scriptCommandInvalid;
    private long _scriptCommandStale;
    private long _scriptCommandDiscarded;

    public MonsterEcsShadowHost(
        IList<TMonInfo> definitions,
        MonsterEcsRolloutOptions options,
        ScriptEcsCommandOptions scriptCommandOptions = null)
    {
        var names = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var templates = new List<MonsterTemplate>(definitions.Count);
        for (var index = 0; index < definitions.Count; index++)
        {
            TMonInfo definition = definitions[index];
            var id = index + 1;
            string name = definition.sName ?? string.Empty;
            templates.Add(new(id, name, definition.wLevel, definition.wDC, definition.wAC,
                Math.Max(1, (int)definition.wWalkWait), Math.Max(1, (int)definition.wWalkSpeed),
                Math.Max(1, (int)definition.wAttackSpeed), definition.wCoolEye, 0));
            if (!string.IsNullOrWhiteSpace(name)) names.TryAdd(name, id);
        }
        _templateIds = names.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
        _scriptCommandOptions = scriptCommandOptions ?? new ScriptEcsCommandOptions(false, 1, 1);
        MonsterCooldownSchedulerRollout cooldownScheduler = MonsterCooldownSchedulerRollout.FromEnvironment();
        _runner = new MonsterEcsShadowRunner(
            new DefaultEcsMonsterWorld(
                options.MaxEntities,
                options.StructuralCapacity,
                new MonsterTemplateCatalog(templates),
                cooldownScheduler,
                scriptCommandCapacity: _scriptCommandOptions.Enabled ? _scriptCommandOptions.Capacity : 1),
            Math.Min(options.MaxEntities, 4096));
        _maxEntities = options.MaxEntities;
        int initialCapacity = Math.Min(Math.Max(16, options.MaxEntities), 4096);
        _bindings = new Dictionary<int, AuthorityBinding>(initialCapacity);
        _knownTargets = new Dictionary<int, TBaseObject>(initialCapacity);
        _knownOwners = new Dictionary<int, TBaseObject>(initialCapacity);
        _seenTargetIds = new HashSet<int>();
        _seenOwnerIds = new HashSet<int>();
        _hydrations = new AuthorityHydration[initialCapacity];
        _removedTargetIds = new int[initialCapacity];
        _removedOwnerIds = new int[initialCapacity];
        _authorityActive = options.Mode == MonsterEcsRolloutMode.Authority;
    }

    public MonsterEcsShadowMetrics Metrics => _runner.Metrics;
    public bool IsAuthorityActive => Volatile.Read(ref _authorityActive);
    public long HydratedMonsters => _hydratedMonsters;
    public long AuthorityFallbacks => _authorityFallbacks;
    public string AuthorityFallbackReason { get; private set; } = string.Empty;
    public MonsterCooldownSchedulerMode EffectiveCooldownSchedulerMode => _runner.EffectiveCooldownSchedulerMode;
    public MonsterCooldownSchedulerMetrics CooldownSchedulerMetrics => _runner.CooldownSchedulerMetrics;
    public string CooldownSchedulerFallbackReason => _runner.CooldownSchedulerFallbackReason;
    public bool CanAcceptScriptCommands =>
        _scriptCommandOptions.Enabled && Volatile.Read(ref _authorityActive) && Volatile.Read(ref _disposed) == 0;
    public ScriptEcsCommandMetrics ScriptEcsCommandMetrics
    {
        get
        {
            MonsterScriptCommandBufferMetrics queue = _runner.ScriptCommandBufferMetrics;
            return new ScriptEcsCommandMetrics(
                queue.Pending,
                queue.Capacity,
                queue.Enqueued,
                Interlocked.Read(ref _scriptCommandRejected),
                Interlocked.Read(ref _scriptCommandApplied),
                Interlocked.Read(ref _scriptCommandInvalid),
                Interlocked.Read(ref _scriptCommandStale),
                Interlocked.Read(ref _scriptCommandDiscarded));
        }
    }

    public bool TryGetFacadeHandle(AnimalObject monster, out TBaseObjectEcsHandle handle)
    {
        if (monster != null && _authorityActive &&
            _bindings.TryGetValue(monster.ObjectId, out AuthorityBinding binding) &&
            ReferenceEquals(binding.Monster, monster))
        {
            return _runner.TryGetFacadeHandle(monster.ObjectId, out handle);
        }

        handle = TBaseObjectEcsHandle.Invalid;
        return false;
    }

    public bool TryGetFacadeSnapshot(TBaseObjectEcsHandle handle, out TBaseObjectEcsSnapshot snapshot)
    {
        if (_authorityActive)
        {
            return _runner.TryGetFacadeSnapshot(
                handle,
                TBaseObjectAuthorityOwner.EcsWorld,
                TBaseObjectWriteRoute.EcsCommandBuffer,
                out snapshot);
        }

        snapshot = default;
        return false;
    }

    public bool TrySubmitScriptCommand(int externalObjectId, in MonsterScriptCommandData command)
    {
        bool accepted;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_scriptCommandGate, 63, "GameSvr/Simulation/MonsterEcsShadowHost.cs :: _scriptCommandGate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                accepted = _scriptCommandOptions.Enabled && _authorityActive && _disposed == 0 &&
                           externalObjectId > 0 && _runner.TrySubmitScriptCommand(externalObjectId, command);
            }
        }

        if (!accepted) Interlocked.Increment(ref _scriptCommandRejected);
        GameServerMetrics.RecordScriptEcsCommandSubmission(accepted);
        return accepted;
    }

    public void BeginTick() => _runner.BeginTick();

    public bool BeginAuthorityTick(IList<MonGenInfo> spawns, int currentTick)
    {
        _runner.BeginTick();
        if (!BuildBindings(spawns) && _authorityActive)
        {
            FallBackToShadow("Monster binding identity was invalid, duplicated, or exceeded the entity limit.");
        }
        if (_authorityActive && _hasAuthorityCommitTick)
        {
            int elapsed = unchecked(currentTick - _lastAuthorityCommitTick);
            if (elapsed > 0) _runner.AdvanceCooldowns(elapsed);
        }
        if (!_authorityActive)
        {
            return false;
        }

        var hydrationCount = 0;
        foreach (AuthorityBinding binding in _bindings.Values)
        {
            AnimalObject monster = binding.Monster;
            if (!_runner.TryGetSnapshot(monster.ObjectId, out EcsMonsterSnapshot snapshot))
            {
                continue;
            }

            if (!ValidateSnapshot(binding, snapshot, out TBaseObject target, out TBaseObject owner))
            {
                FallBackToShadow("ECS snapshot identity, map, spawn link, target, or summon owner resolution diverged.");
                return false;
            }

            EnsureHydrationCapacity(hydrationCount + 1);
            _hydrations[hydrationCount++] = new AuthorityHydration(monster, snapshot, target, owner);
        }

        for (var index = 0; index < hydrationCount; index++)
        {
            ApplyHydration(_hydrations[index], currentTick);
        }
        _hydratedMonsters += hydrationCount;
        return true;
    }

    public bool Observe(AnimalObject monster, MonGenInfo spawn, int spawnDefinitionId, int currentTick = 0)
    {
        return _runner.Observe(CreateProjection(monster, spawn, spawnDefinitionId, currentTick));
    }

    public MonsterEcsShadowTickResult CompleteAuthorityTick(IList<MonGenInfo> spawns, int currentTick)
    {
        if (!BuildBindings(spawns) && _authorityActive)
        {
            FallBackToShadow("Monster binding identity was invalid, duplicated, or exceeded the entity limit.");
        }
        _seenTargetIds.Clear();
        _seenOwnerIds.Clear();
        foreach (AuthorityBinding binding in _bindings.Values)
        {
            AnimalObject monster = binding.Monster;
            if (monster.m_TargetCret is TBaseObject target && target.ObjectId > 0)
            {
                _knownTargets[target.ObjectId] = target;
                _seenTargetIds.Add(target.ObjectId);
            }
            if (monster.m_Master is TBaseObject owner && owner.ObjectId > 0)
            {
                _knownOwners[owner.ObjectId] = owner;
                _seenOwnerIds.Add(owner.ObjectId);
            }
            _runner.Observe(CreateProjection(monster, binding.Spawn, binding.SpawnDefinitionId, currentTick));
        }

        MonsterEcsShadowTickResult result = _runner.CompleteTick();
        _lastAuthorityCommitTick = currentTick;
        _hasAuthorityCommitTick = true;
        PruneKnownTargets();
        PruneKnownOwners();
        if (_authorityActive && !result.Matched)
        {
            FallBackToShadow("ECS authority commit was rejected or its full component hash diverged.");
        }
        else if (_authorityActive && _scriptCommandOptions.Enabled)
        {
            MonsterScriptCommandPlaybackResult playback =
                _runner.ApplyScriptCommands(_scriptCommandOptions.MaxPerWorldTick);
            Interlocked.Add(ref _scriptCommandApplied, playback.Applied);
            Interlocked.Add(ref _scriptCommandInvalid, playback.Rejected);
            Interlocked.Add(ref _scriptCommandStale, playback.Stale);
            GameServerMetrics.RecordScriptEcsCommandPlayback(playback);
        }
        return result;
    }

    public MonsterEcsShadowTickResult CompleteTick() => _runner.CompleteTick();

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0) return;
        MonsterScriptCommandBridge.Uninstall(this);
        TBaseObjectEcsFacadeBridge.UninstallMonster(this);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_scriptCommandGate, 63, "GameSvr/Simulation/MonsterEcsShadowHost.cs :: _scriptCommandGate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Volatile.Write(ref _authorityActive, false);
                Interlocked.Add(ref _scriptCommandDiscarded, _runner.ClearScriptCommands());
            }
        }
        _runner.Dispose();
    }

    private bool BuildBindings(IList<MonGenInfo> spawns)
    {
        _bindings.Clear();
        var valid = true;
        for (var spawnIndex = 0; spawnIndex < spawns.Count; spawnIndex++)
        {
            MonGenInfo spawn = spawns[spawnIndex];
            if (spawn?.CertList == null) continue;
            for (var monsterIndex = 0; monsterIndex < spawn.CertList.Count; monsterIndex++)
            {
                if (spawn.CertList[monsterIndex] is not AnimalObject monster) continue;
                if (monster.ObjectId <= 0 || _bindings.Count >= _maxEntities ||
                    !_bindings.TryAdd(monster.ObjectId, new AuthorityBinding(monster, spawn, spawnIndex + 1)))
                {
                    valid = false;
                    _runner.RejectObservation();
                }
            }
        }
        return valid;
    }

    private bool ValidateSnapshot(
        in AuthorityBinding binding,
        in EcsMonsterSnapshot snapshot,
        out TBaseObject target,
        out TBaseObject owner)
    {
        AnimalObject monster = binding.Monster;
        target = null;
        owner = null;
        if (monster.m_WAbil == null || snapshot.Identity.ExternalObjectId != monster.ObjectId ||
            snapshot.Identity.TemplateId != ResolveTemplateId(monster.m_sCharName) ||
            snapshot.Transform.MapId != StableMapId(monster.m_PEnvir?.sMapName ?? monster.m_sMapName) ||
            snapshot.SpawnLink.SpawnDefinitionId != binding.SpawnDefinitionId ||
            snapshot.SpawnLink.HomeX != binding.Spawn.nX || snapshot.SpawnLink.HomeY != binding.Spawn.nY ||
            snapshot.SpawnLink.HomeRange != binding.Spawn.nRange)
        {
            return false;
        }

        int targetObjectId = snapshot.Target.ExternalObjectId;
        if (targetObjectId > 0)
        {
            if (monster.m_TargetCret?.ObjectId == targetObjectId)
            {
                target = monster.m_TargetCret;
            }
            else if (_bindings.TryGetValue(targetObjectId, out AuthorityBinding targetBinding))
            {
                target = targetBinding.Monster;
            }
            else if (!_knownTargets.TryGetValue(targetObjectId, out target) || target?.ObjectId != targetObjectId)
            {
                return false;
            }
        }

        int ownerObjectId = snapshot.Summon.MasterExternalObjectId;
        if (ownerObjectId <= 0)
        {
            return true;
        }
        if (monster.m_Master?.ObjectId == ownerObjectId)
        {
            owner = monster.m_Master;
            return true;
        }
        if (_bindings.TryGetValue(ownerObjectId, out AuthorityBinding ownerBinding))
        {
            owner = ownerBinding.Monster;
            return true;
        }
        return _knownOwners.TryGetValue(ownerObjectId, out owner) && owner?.ObjectId == ownerObjectId;
    }

    private static void ApplyHydration(in AuthorityHydration hydration, int currentTick)
    {
        AnimalObject monster = hydration.Monster;
        EcsMonsterSnapshot snapshot = hydration.Snapshot;
        monster.m_nCurrX = ToInt16(snapshot.Transform.X);
        monster.m_nCurrY = ToInt16(snapshot.Transform.Y);
        monster.m_btDirection = snapshot.Transform.Direction;
        monster.m_nTargetX = ToInt16(snapshot.Movement.DestinationX);
        monster.m_nTargetY = ToInt16(snapshot.Movement.DestinationY);
        monster.m_nRunTime = snapshot.Movement.Speed;
        monster.m_dwRunTick = unchecked(snapshot.Movement.NextMoveTick - snapshot.Movement.Speed);

        TAbility ability = monster.m_WAbil;
        ability.HP = ToUInt16(snapshot.Health.Current);
        ability.MaxHP = ToUInt16(snapshot.Health.Maximum);
        ability.DC = snapshot.Combat.Attack;
        ability.AC = snapshot.Combat.Defense;
        ability.MAC = snapshot.Combat.MagicDefense;
        monster.m_btHitPoint = ToByte(snapshot.Combat.Accuracy);
        monster.m_btSpeedPoint = ToByte(snapshot.Combat.Agility);
        monster.m_TargetCret = hydration.Target;

        SummonLinkComponent summon = snapshot.Summon;
        monster.m_Master = hydration.Owner;
        monster.m_dwMasterRoyaltyTick = summon.RoyaltyTick;
        monster.m_dwMasterTick = summon.MasterTick;
        monster.m_nKillMonCount = summon.KillCount;
        monster.m_btSlaveExpLevel = summon.ExperienceLevel;
        monster.m_btSlaveMakeLevel = summon.MakeLevel;
        monster.m_btAttatckMode = summon.AttackMode;
        monster.m_boHideMasterName = (summon.Flags & SummonLinkComponent.HideMasterNameMask) != 0;
        monster.m_boNoSlaveLevelUp = (summon.Flags & SummonLinkComponent.NoLevelUpMask) != 0;
        monster.m_boSlaveRelax = (summon.Flags & SummonLinkComponent.RelaxedMask) != 0;

        monster.m_dwSearchTime = snapshot.AiState.ThinkInterval;
        monster.m_dwSearchTick = unchecked(snapshot.AiState.NextThinkTick - snapshot.AiState.ThinkInterval);
        monster.m_nProcessRunCount = unchecked((short)(snapshot.AiState.Flags & ushort.MaxValue));
        monster.m_boIsVisibleActive = (snapshot.AiState.Flags & VisibleActiveFlag) != 0;
        int attackInterval = Math.Max(0, monster.m_nNextHitTime);
        int remaining = Math.Clamp(snapshot.Cooldown.AttackRemainingMilliseconds, 0, attackInterval);
        bool attackReady = (snapshot.Cooldown.ReadyFlags & CooldownComponent.AttackReadyMask) != 0;
        monster.m_dwHitTick = attackReady
            ? unchecked(currentTick - attackInterval - 1)
            : unchecked(currentTick - (attackInterval - remaining));

        uint status = snapshot.Status.Flags;
        monster.m_boDeath = (status & 1U) != 0;
        monster.m_boGhost = (status & 2U) != 0;
        monster.m_boRunAwayMode = (status & 4U) != 0;
        monster.m_boInvisible = (status & 8U) != 0;
        monster.m_boCanReAlive = (status & 16U) != 0;
    }

    private LegacyMonsterProjection CreateProjection(AnimalObject monster, MonGenInfo spawn, int spawnDefinitionId, int currentTick)
    {
        TAbility ability = monster.m_WAbil;
        var status = 0U;
        if (monster.m_boDeath) status |= 1U;
        if (monster.m_boGhost) status |= 2U;
        if (monster.m_boRunAwayMode) status |= 4U;
        if (monster.m_boInvisible) status |= 8U;
        if (monster.m_boCanReAlive) status |= 16U;
        int aiFlags = unchecked((ushort)monster.m_nProcessRunCount);
        if (monster.m_boIsVisibleActive) aiFlags |= VisibleActiveFlag;
        int attackInterval = Math.Max(0, monster.m_nNextHitTime);
        int elapsed = unchecked(currentTick - monster.m_dwHitTick);
        int attackRemaining = elapsed >= 0 ? Math.Max(0, attackInterval - elapsed) : attackInterval;
        byte cooldownReadyFlags = (byte)(
            (elapsed > attackInterval ? CooldownComponent.AttackReadyMask : 0) |
            CooldownComponent.SkillReadyMask);
        byte summonFlags = 0;
        if (monster.m_boHideMasterName) summonFlags |= SummonLinkComponent.HideMasterNameMask;
        if (monster.m_boNoSlaveLevelUp) summonFlags |= SummonLinkComponent.NoLevelUpMask;
        if (monster.m_boSlaveRelax) summonFlags |= SummonLinkComponent.RelaxedMask;
        return new LegacyMonsterProjection(
            monster.ObjectId, ResolveTemplateId(monster.m_sCharName), StableMapId(monster.m_PEnvir?.sMapName ?? monster.m_sMapName),
            monster.m_nCurrX, monster.m_nCurrY, monster.m_btDirection, monster.m_nTargetX, monster.m_nTargetY,
            Math.Max(0, monster.m_nRunTime), unchecked(monster.m_dwRunTick + monster.m_nRunTime),
            ability?.HP ?? 0, ability?.MaxHP ?? 0, ability?.DC ?? 0, ability?.AC ?? 0, ability?.MAC ?? 0,
            monster.m_btHitPoint, monster.m_btSpeedPoint, monster.m_TargetCret?.ObjectId ?? 0,
            unchecked(monster.m_dwSearchTick + monster.m_dwSearchTime), Math.Max(0, monster.m_dwSearchTime),
            attackRemaining, 0, spawnDefinitionId, spawn?.nX ?? monster.m_nCurrX, spawn?.nY ?? monster.m_nCurrY,
            spawn?.nRange ?? 0, status, aiFlags, 0, cooldownReadyFlags,
            monster.m_Master?.ObjectId ?? 0, monster.m_dwMasterRoyaltyTick, monster.m_dwMasterTick,
            monster.m_nKillMonCount, monster.m_btSlaveExpLevel, monster.m_btSlaveMakeLevel,
            monster.m_btAttatckMode, summonFlags);
    }

    private void PruneKnownTargets()
    {
        var removedCount = 0;
        foreach (int objectId in _knownTargets.Keys)
        {
            if (_seenTargetIds.Contains(objectId)) continue;
            EnsureRemovedTargetCapacity(removedCount + 1);
            _removedTargetIds[removedCount++] = objectId;
        }
        for (var index = 0; index < removedCount; index++)
        {
            _knownTargets.Remove(_removedTargetIds[index]);
        }
    }

    private void PruneKnownOwners()
    {
        var removedCount = 0;
        foreach (int objectId in _knownOwners.Keys)
        {
            if (_seenOwnerIds.Contains(objectId)) continue;
            EnsureRemovedOwnerCapacity(removedCount + 1);
            _removedOwnerIds[removedCount++] = objectId;
        }
        for (var index = 0; index < removedCount; index++)
        {
            _knownOwners.Remove(_removedOwnerIds[index]);
        }
    }

    private void FallBackToShadow(string reason)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_scriptCommandGate, 63, "GameSvr/Simulation/MonsterEcsShadowHost.cs :: _scriptCommandGate"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_authorityActive) return;
                Volatile.Write(ref _authorityActive, false);
                _authorityFallbacks++;
                AuthorityFallbackReason = reason;
                Interlocked.Add(ref _scriptCommandDiscarded, _runner.ClearScriptCommands());
            }
        }
    }

    private int ResolveTemplateId(string name)
    {
        if (!string.IsNullOrWhiteSpace(name) && _templateIds.TryGetValue(name, out var id)) return id;
        string normalized = M2Share.FilterShowName(name ?? string.Empty);
        return _templateIds.TryGetValue(normalized, out id) ? id : 0;
    }

    private void EnsureHydrationCapacity(int required)
    {
        if (required <= _hydrations.Length) return;
        Array.Resize(ref _hydrations, Grow(_hydrations.Length, required));
    }

    private void EnsureRemovedTargetCapacity(int required)
    {
        if (required <= _removedTargetIds.Length) return;
        Array.Resize(ref _removedTargetIds, Grow(_removedTargetIds.Length, required));
    }

    private void EnsureRemovedOwnerCapacity(int required)
    {
        if (required <= _removedOwnerIds.Length) return;
        Array.Resize(ref _removedOwnerIds, Grow(_removedOwnerIds.Length, required));
    }

    private static int Grow(int current, int required)
    {
        int capacity = checked(current * 2);
        while (capacity < required) capacity = checked(capacity * 2);
        return capacity;
    }

    private static short ToInt16(int value) => (short)Math.Clamp(value, short.MinValue, short.MaxValue);
    private static ushort ToUInt16(int value) => (ushort)Math.Clamp(value, ushort.MinValue, ushort.MaxValue);
    private static byte ToByte(int value) => (byte)Math.Clamp(value, byte.MinValue, byte.MaxValue);

    internal static int StableMapId(string mapName)
    {
        var hash = 2166136261U;
        foreach (char value in mapName ?? string.Empty)
        {
            hash ^= char.ToUpperInvariant(value);
            hash *= 16777619U;
        }
        return unchecked((int)hash);
    }

    private readonly record struct AuthorityBinding(AnimalObject Monster, MonGenInfo Spawn, int SpawnDefinitionId);
    private readonly record struct AuthorityHydration(
        AnimalObject Monster,
        EcsMonsterSnapshot Snapshot,
        TBaseObject Target,
        TBaseObject Owner);
}
