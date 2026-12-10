using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum BuffSchedulerRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record BuffSchedulerOptions(
    BuffSchedulerRolloutMode Mode,
    int Capacity,
    int MaxOwners,
    int BucketCount,
    int ResolutionMilliseconds,
    int MaxDuePerTick)
{
    private const int DefaultCapacity = 262_144;
    private const int DefaultMaxOwners = 131_072;
    private const int DefaultBuckets = 2_048;
    private const int DefaultResolutionMilliseconds = 20;
    private const int DefaultMaxDuePerTick = 16_384;

    public static BuffSchedulerOptions Disabled { get; } =
        new(BuffSchedulerRolloutMode.Disabled, 1, 1, 2, 20, 1);

    public static BuffSchedulerOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_BUFF_SCHEDULER_MODE") ?? string.Empty;
        BuffSchedulerRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => BuffSchedulerRolloutMode.Shadow,
            "AUTHORITY" => BuffSchedulerRolloutMode.Authority,
            _ => BuffSchedulerRolloutMode.Disabled
        };
        return new BuffSchedulerOptions(
            mode,
            ReadBoundedInt("LYOMIR_BUFF_SCHEDULER_CAPACITY", DefaultCapacity, 1_024, 2_097_152),
            ReadBoundedInt("LYOMIR_BUFF_SCHEDULER_MAX_OWNERS", DefaultMaxOwners, 1_024, 1_048_576),
            ReadBoundedInt("LYOMIR_BUFF_SCHEDULER_BUCKETS", DefaultBuckets, 64, 65_536),
            ReadBoundedInt("LYOMIR_BUFF_SCHEDULER_RESOLUTION_MS", DefaultResolutionMilliseconds, 1, 1_000),
            ReadBoundedInt("LYOMIR_BUFF_SCHEDULER_MAX_DUE_PER_TICK", DefaultMaxDuePerTick, 64, 262_144));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct BuffSchedulerMetrics(
    long Advances,
    long BucketsVisited,
    long EntriesInspected,
    long Expired,
    long Scheduled,
    long Cancelled,
    long ActorsHydrated,
    long AuthorityActors,
    long LegacyActors,
    long ShadowDue,
    long ShadowDivergences,
    long Fallbacks,
    int ActiveEntries,
    int TrackedActors,
    string FallbackReason);

internal sealed class CompactBuffSchedulerHost : IDisposable
{
    internal const int StatusKindCount = CompactBuffStateStore.StatusKindCount;
    internal const int AbilityKindOffset = 12;
    internal const int AbilityKindCount = CompactBuffStateStore.AbilityKindCount;
    internal const int PoisonPulseKind = 18;
    internal const int KindCount = 19;

    private readonly object _sync = new();
    private readonly BuffSchedulerOptions _options;
    private readonly EntityRegistry _registry;
    private readonly CompactBuffTimerWheel _wheel;
    private readonly CompactBuffStateStore _states;
    private readonly CompactBuffExpiration[] _expirations;
    private readonly Dictionary<TBaseObject, EntityId> _handles;
    private readonly TBaseObject[] _actors;
    private readonly uint[] _dueMasks;
    private BuffSchedulerRolloutMode _effectiveMode;
    private int _lastTick;
    private long _nowMilliseconds;
    private bool _clockStarted;
    private bool _disposed;
    private string _fallbackReason = string.Empty;
    private long _advances;
    private long _bucketsVisited;
    private long _entriesInspected;
    private long _expired;
    private long _scheduled;
    private long _cancelled;
    private long _actorsHydrated;
    private long _authorityActors;
    private long _legacyActors;
    private long _shadowDue;
    private long _shadowDivergences;
    private long _fallbacks;

    public CompactBuffSchedulerHost(BuffSchedulerOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _effectiveMode = options.Mode;
        _registry = new EntityRegistry(options.MaxOwners);
        _states = new CompactBuffStateStore(options.MaxOwners);
        _wheel = new CompactBuffTimerWheel(
            options.Capacity,
            options.MaxOwners,
            options.BucketCount,
            options.ResolutionMilliseconds);
        _expirations = new CompactBuffExpiration[Math.Min(options.Capacity, options.MaxDuePerTick)];
        _handles = new Dictionary<TBaseObject, EntityId>(Math.Min(options.MaxOwners, 16_384), ReferenceEqualityComparer.Instance);
        _actors = new TBaseObject[options.MaxOwners];
        _dueMasks = new uint[options.MaxOwners];
    }

    public BuffSchedulerRolloutMode EffectiveMode => _effectiveMode;

    internal ulong AuthorityStateHash
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _states.ComputeStateHash();
                }
            }
        }
    }

    public BuffSchedulerMetrics Metrics
    {
        get
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return new BuffSchedulerMetrics(
                        _advances, _bucketsVisited, _entriesInspected, _expired, _scheduled, _cancelled,
                        _actorsHydrated, _authorityActors, _legacyActors, _shadowDue, _shadowDivergences,
                        _fallbacks, _wheel.Count, _handles.Count, _fallbackReason);
                }
            }
        }
    }

    public void Advance(int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode == BuffSchedulerRolloutMode.Disabled) return;
                if (_effectiveMode == BuffSchedulerRolloutMode.Authority && !HydrateAuthorityActors()) return;
                UpdateClock(currentTick);
                CompactBuffAdvanceResult result = _wheel.Advance(_nowMilliseconds, _expirations);
                _advances++;
                _bucketsVisited += result.BucketsVisited;
                _entriesInspected += result.EntriesInspected;
                _expired += result.Expired;
                for (var index = 0; index < result.Expired; index++)
                {
                    CompactBuffHandle handle = _expirations[index].Handle;
                    var entity = new EntityId(handle.OwnerIndex, handle.OwnerGeneration);
                    if (!_registry.IsAlive(entity) || (uint)handle.Kind >= KindCount) continue;
                    _dueMasks[handle.OwnerIndex] |= 1u << handle.Kind;
                }
                if (result.OutputTruncated) Degrade("due-buffer-capacity");
            }
        }
    }

    public void CompleteAuthorityTick(int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode != BuffSchedulerRolloutMode.Authority) return;
                UpdateClock(currentTick);
                foreach (KeyValuePair<TBaseObject, EntityId> pair in _handles)
                {
                    if (!CanAccessAuthorityState(pair.Key, pair.Value))
                    {
                        Degrade("state-commit-identity");
                        return;
                    }
                }
                foreach (KeyValuePair<TBaseObject, EntityId> pair in _handles)
                {
                    SynchronizeActor(pair.Value, pair.Key, currentTick);
                    if (_effectiveMode != BuffSchedulerRolloutMode.Authority) return;
                }
            }
        }
    }

    public bool TryTakeAuthorityDue(TBaseObject actor, int currentTick, out uint dueMask)
    {
        dueMask = 0;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode != BuffSchedulerRolloutMode.Authority) return false;
                UpdateClock(currentTick);
                if (!EnsureHydrated(actor, currentTick)) return false;
                if (_effectiveMode != BuffSchedulerRolloutMode.Authority) return false;
                EntityId entity = _handles[actor];
                dueMask = _dueMasks[entity.Index];
                _dueMasks[entity.Index] = 0;
                _authorityActors++;
                return true;
            }
        }
    }

    public void PrepareLegacy(TBaseObject actor, int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode == BuffSchedulerRolloutMode.Disabled) return;
                UpdateClock(currentTick);
                EnsureHydrated(actor, currentTick);
                _legacyActors++;
            }
        }
    }

    public void CompleteShadow(TBaseObject actor, int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode != BuffSchedulerRolloutMode.Shadow || !_handles.TryGetValue(actor, out EntityId entity)) return;
                UpdateClock(currentTick);
                uint due = _dueMasks[entity.Index];
                _dueMasks[entity.Index] = 0;
                if (due != 0)
                {
                    _shadowDue += System.Numerics.BitOperations.PopCount(due);
                    for (var kind = 0; kind < KindCount; kind++)
                    {
                        if ((due & (1u << kind)) == 0) continue;
                        if (kind < StatusKindCount)
                        {
                            ushort value = actor.m_wStatusTimeArr[kind];
                            if (value > 0 && value < 60000 && unchecked(currentTick - actor.m_dwStatusArrTick[kind]) > 1000)
                                _shadowDivergences++;
                        }
                        else if (kind < PoisonPulseKind)
                        {
                            int index = kind - AbilityKindOffset;
                            if (actor.m_wStatusArrValue[index] > 0 && currentTick > actor.m_dwStatusArrTimeOutTick[index])
                                _shadowDivergences++;
                        }
                    }
                }
                SynchronizeActor(entity, actor, currentTick);
            }
        }
    }

    public void NotifyStatusTimeChanged(TBaseObject actor, int statusIndex, int currentTick)
    {
        if ((uint)statusIndex >= StatusKindCount) return;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode == BuffSchedulerRolloutMode.Disabled) return;
                UpdateClock(currentTick);
                if (!EnsureHydrated(actor, currentTick) || !_handles.TryGetValue(actor, out EntityId entity)) return;
                if (!CommitAuthorityState(entity, actor)) return;
                SynchronizeStatus(entity, actor, statusIndex, currentTick);
                if (statusIndex == Grobal2.POISON_DECHEALTH) SynchronizePoisonPulse(entity, actor, currentTick);
            }
        }
    }

    public void NotifyAbilityStatusChanged(TBaseObject actor, int statusIndex, int currentTick)
    {
        if ((uint)statusIndex >= AbilityKindCount) return;
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode == BuffSchedulerRolloutMode.Disabled) return;
                UpdateClock(currentTick);
                if (!EnsureHydrated(actor, currentTick) || !_handles.TryGetValue(actor, out EntityId entity)) return;
                if (!CommitAuthorityState(entity, actor)) return;
                SynchronizeAbility(entity, actor, statusIndex, currentTick);
            }
        }
    }

    public void RescheduleKind(TBaseObject actor, int kind, int currentTick)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed || _effectiveMode == BuffSchedulerRolloutMode.Disabled || !_handles.TryGetValue(actor, out EntityId entity)) return;
                UpdateClock(currentTick);
                if (!CommitAuthorityState(entity, actor)) return;
                if (kind < StatusKindCount) SynchronizeStatus(entity, actor, kind, currentTick);
                else if (kind < PoisonPulseKind) SynchronizeAbility(entity, actor, kind - AbilityKindOffset, currentTick);
                else if (kind == PoisonPulseKind) SynchronizePoisonPulse(entity, actor, currentTick);
            }
        }
    }

    public void ResetActor(TBaseObject actor)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_handles.TryGetValue(actor, out EntityId entity)) RemoveActor(actor, entity);
                actor.m_buffSchedulerHydrated = false;
            }
        }
    }

    private bool EnsureHydrated(TBaseObject actor, int currentTick)
    {
        if (actor.m_buffSchedulerHydrated)
        {
            if (_handles.ContainsKey(actor)) return true;
            if (!EnsureActor(actor, out EntityId replacement)) return false;
            SynchronizeActor(replacement, actor, currentTick);
            return _effectiveMode != BuffSchedulerRolloutMode.Disabled;
        }
        if (!EnsureActor(actor, out EntityId entity)) return false;
        SynchronizeActor(entity, actor, currentTick);
        actor.m_buffSchedulerHydrated = true;
        _actorsHydrated++;
        return true;
    }

    private bool EnsureActor(TBaseObject actor, out EntityId entity)
    {
        if (_handles.TryGetValue(actor, out entity)) return true;
        if (_handles.Count >= _options.MaxOwners)
        {
            Degrade("owner-capacity");
            return false;
        }
        entity = _registry.Create();
        if ((uint)entity.Index >= (uint)_actors.Length)
        {
            _registry.Destroy(entity);
            Degrade("owner-index-capacity");
            return false;
        }
        _handles.Add(actor, entity);
        _actors[entity.Index] = actor;
        return true;
    }

    private void SynchronizeActor(EntityId entity, TBaseObject actor, int currentTick)
    {
        if (!CommitAuthorityState(entity, actor)) return;
        for (var index = 0; index < StatusKindCount; index++) SynchronizeStatus(entity, actor, index, currentTick);
        for (var index = 0; index < AbilityKindCount; index++) SynchronizeAbility(entity, actor, index, currentTick);
        SynchronizePoisonPulse(entity, actor, currentTick);
    }

    private void SynchronizeStatus(EntityId entity, TBaseObject actor, int index, int currentTick)
    {
        ushort value = actor.m_wStatusTimeArr[index];
        if (value == 0 || value >= 60000)
        {
            Cancel(entity, (byte)index);
            return;
        }
        int elapsed = unchecked(currentTick - actor.m_dwStatusArrTick[index]);
        int delay = elapsed > 1000 ? 1 : Math.Max(1, 1001 - Math.Max(0, elapsed));
        Schedule(entity, (byte)index, delay);
    }

    private void SynchronizeAbility(EntityId entity, TBaseObject actor, int index, int currentTick)
    {
        if (actor.m_wStatusArrValue[index] == 0)
        {
            Cancel(entity, (byte)(AbilityKindOffset + index));
            return;
        }
        int remaining = unchecked(actor.m_dwStatusArrTimeOutTick[index] - currentTick);
        int delay = remaining < 0 ? 1 : remaining == int.MaxValue ? int.MaxValue : remaining + 1;
        Schedule(entity, (byte)(AbilityKindOffset + index), Math.Max(1, delay));
    }

    private void SynchronizePoisonPulse(EntityId entity, TBaseObject actor, int currentTick)
    {
        if (actor.m_wStatusTimeArr[Grobal2.POISON_DECHEALTH] == 0)
        {
            Cancel(entity, PoisonPulseKind);
            return;
        }
        int interval = Math.Max(1, M2Share.g_Config?.dwPosionDecHealthTime ?? 1000);
        int elapsed = unchecked(currentTick - actor.m_dwPoisoningTick);
        int delay = elapsed > interval ? 1 : Math.Max(1, interval + 1 - Math.Max(0, elapsed));
        Schedule(entity, PoisonPulseKind, delay);
    }

    private void Schedule(EntityId entity, byte kind, int delay)
    {
        if (_wheel.TryUpsert(entity.Index, entity.Generation, kind, _nowMilliseconds, delay, out _))
        {
            _scheduled++;
            return;
        }
        Degrade("entry-capacity-or-clock");
    }

    private void Cancel(EntityId entity, byte kind)
    {
        if (_wheel.Cancel(entity.Index, entity.Generation, kind)) _cancelled++;
    }

    private void UpdateClock(int currentTick)
    {
        if (!_clockStarted)
        {
            _clockStarted = true;
            _lastTick = currentTick;
            return;
        }
        int elapsed = unchecked(currentTick - _lastTick);
        _lastTick = currentTick;
        if (elapsed > 0) _nowMilliseconds = checked(_nowMilliseconds + elapsed);
    }

    private void Degrade(string reason)
    {
        if (_effectiveMode == BuffSchedulerRolloutMode.Disabled) return;
        _effectiveMode = BuffSchedulerRolloutMode.Disabled;
        _fallbackReason = reason;
        _fallbacks++;
    }

    private bool HydrateAuthorityActors()
    {
        foreach (KeyValuePair<TBaseObject, EntityId> pair in _handles)
        {
            if (!CanAccessAuthorityState(pair.Key, pair.Value) ||
                !_states.IsAlive(pair.Value, pair.Key.ObjectId))
            {
                Degrade("state-hydration-identity");
                return false;
            }
        }

        foreach (KeyValuePair<TBaseObject, EntityId> pair in _handles)
        {
            TBaseObject actor = pair.Key;
            if (!_states.TryHydrate(
                    pair.Value,
                    actor.ObjectId,
                    actor.m_wStatusTimeArr,
                    actor.m_dwStatusArrTick,
                    actor.m_wStatusArrValue,
                    actor.m_dwStatusArrTimeOutTick,
                    out int poisoningTick,
                    out byte greenPoisoningPoint))
            {
                Degrade("state-hydration-copy");
                return false;
            }
            actor.m_dwPoisoningTick = poisoningTick;
            actor.BuffSchedulerGreenPoisoningPoint = greenPoisoningPoint;
        }
        return true;
    }

    private bool CommitAuthorityState(EntityId entity, TBaseObject actor)
    {
        if (!CanAccessAuthorityState(actor, entity) ||
            !_states.TryCommit(
                entity,
                actor.ObjectId,
                actor.m_wStatusTimeArr,
                actor.m_dwStatusArrTick,
                actor.m_wStatusArrValue,
                actor.m_dwStatusArrTimeOutTick,
                actor.m_dwPoisoningTick,
                actor.BuffSchedulerGreenPoisoningPoint))
        {
            Degrade("state-commit-copy");
            return false;
        }
        return true;
    }

    private bool CanAccessAuthorityState(TBaseObject actor, EntityId entity) =>
        actor != null && actor.ObjectId > 0 && _registry.IsAlive(entity) &&
        (uint)entity.Index < (uint)_actors.Length && ReferenceEquals(_actors[entity.Index], actor) &&
        actor.m_wStatusTimeArr?.Length == StatusKindCount &&
        actor.m_dwStatusArrTick?.Length == StatusKindCount &&
        actor.m_wStatusArrValue?.Length == AbilityKindCount &&
        actor.m_dwStatusArrTimeOutTick?.Length == AbilityKindCount;

    private void RemoveActor(TBaseObject actor, EntityId entity)
    {
        _cancelled += _wheel.CancelOwner(entity.Index, entity.Generation);
        _states.TryRemove(entity, actor.ObjectId);
        _dueMasks[entity.Index] = 0;
        _actors[entity.Index] = null;
        _handles.Remove(actor);
        _registry.Destroy(entity);
    }

    public void Dispose()
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 59, "GameSvr/Simulation/CompactBuffSchedulerHost.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_disposed) return;
                _disposed = true;
                foreach (KeyValuePair<TBaseObject, EntityId> pair in _handles)
                    pair.Key.m_buffSchedulerHydrated = false;
                _handles.Clear();
            }
        }
    }
}

internal static class BuffSchedulerBridge
{
    private static CompactBuffSchedulerHost _host;

    public static BuffSchedulerRolloutMode EffectiveMode =>
        Volatile.Read(ref _host)?.EffectiveMode ?? BuffSchedulerRolloutMode.Disabled;

    public static BuffSchedulerMetrics Metrics => Volatile.Read(ref _host)?.Metrics ?? default;

    public static void Install(CompactBuffSchedulerHost host) =>
        Interlocked.Exchange(ref _host, host);

    public static void Uninstall(CompactBuffSchedulerHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static void Advance(int currentTick) => Volatile.Read(ref _host)?.Advance(currentTick);

    public static bool TryTakeAuthorityDue(TBaseObject actor, int currentTick, out uint dueMask)
    {
        CompactBuffSchedulerHost host = Volatile.Read(ref _host);
        if (host == null)
        {
            dueMask = 0;
            return false;
        }
        return host.TryTakeAuthorityDue(actor, currentTick, out dueMask);
    }

    public static void PrepareLegacy(TBaseObject actor, int currentTick) =>
        Volatile.Read(ref _host)?.PrepareLegacy(actor, currentTick);

    public static void CompleteShadow(TBaseObject actor, int currentTick) =>
        Volatile.Read(ref _host)?.CompleteShadow(actor, currentTick);

    public static void NotifyStatusTimeChanged(TBaseObject actor, int statusIndex, int currentTick) =>
        Volatile.Read(ref _host)?.NotifyStatusTimeChanged(actor, statusIndex, currentTick);

    public static void NotifyAbilityStatusChanged(TBaseObject actor, int statusIndex, int currentTick) =>
        Volatile.Read(ref _host)?.NotifyAbilityStatusChanged(actor, statusIndex, currentTick);

    public static void RescheduleKind(TBaseObject actor, int kind, int currentTick) =>
        Volatile.Read(ref _host)?.RescheduleKind(actor, kind, currentTick);

    public static void ResetActor(TBaseObject actor) => Volatile.Read(ref _host)?.ResetActor(actor);
}
