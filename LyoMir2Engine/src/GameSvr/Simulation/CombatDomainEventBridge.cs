using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum CombatDomainEventRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record CombatDomainEventOptions(
    CombatDomainEventRolloutMode Mode,
    int Capacity,
    int MaxEventsPerDrain)
{
    private const int DefaultCapacity = 2_048;
    private const int DefaultMaxEventsPerDrain = 8_192;

    public static CombatDomainEventOptions Disabled { get; } = new(
        CombatDomainEventRolloutMode.Disabled,
        DefaultCapacity,
        DefaultMaxEventsPerDrain);

    public static CombatDomainEventOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_COMBAT_EVENTS_MODE") ?? string.Empty;
        CombatDomainEventRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => CombatDomainEventRolloutMode.Shadow,
            "AUTHORITY" => CombatDomainEventRolloutMode.Authority,
            _ => CombatDomainEventRolloutMode.Disabled
        };
        return new CombatDomainEventOptions(
            mode,
            ReadBoundedInt("LYOMIR_COMBAT_EVENTS_CAPACITY", DefaultCapacity, 16, 65_536),
            ReadBoundedInt("LYOMIR_COMBAT_EVENTS_MAX_DRAIN", DefaultMaxEventsPerDrain, 16, 131_072));
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct CombatDomainEventMetrics(
    long Submitted,
    long Processed,
    long StagesProcessed,
    long CapacityRejections,
    long GenerationRejections,
    long StageAborts,
    long AuthorityApplied,
    long LegacyFallbacks,
    long ShadowChecks,
    long ShadowMismatches,
    long BudgetExhaustions);

internal sealed partial class VisibilityGridShadowHost : ICombatDomainEventConsumer
{
    private const uint CombatDomainShadowFlag = 1;
    private CombatDomainEventOptions _combatDomainEventOptions = CombatDomainEventOptions.Disabled;
    private BoundedCombatDomainEventBuffer _combatDomainEventBuffer;
    private uint _nextCombatDomainEventSequence;
    private uint _combatDomainEventResultSequence;
    private bool _combatDomainEventResultBegan;
    private bool _combatDomainEventAuthorityDegraded;
    private long _combatDomainEventsSubmitted;
    private long _combatDomainEventsProcessed;
    private long _combatDomainEventStagesProcessed;
    private long _combatDomainEventCapacityRejections;
    private long _combatDomainEventGenerationRejections;
    private long _combatDomainEventStageAborts;
    private long _combatDomainEventAuthorityApplied;
    private long _combatDomainEventLegacyFallbacks;
    private long _combatDomainEventShadowChecks;
    private long _combatDomainEventShadowMismatches;
    private long _combatDomainEventBudgetExhaustions;

    internal CombatDomainEventMetrics CombatDomainMetrics => new(
        Interlocked.Read(ref _combatDomainEventsSubmitted),
        Interlocked.Read(ref _combatDomainEventsProcessed),
        Interlocked.Read(ref _combatDomainEventStagesProcessed),
        Interlocked.Read(ref _combatDomainEventCapacityRejections),
        Interlocked.Read(ref _combatDomainEventGenerationRejections),
        Interlocked.Read(ref _combatDomainEventStageAborts),
        Interlocked.Read(ref _combatDomainEventAuthorityApplied),
        Interlocked.Read(ref _combatDomainEventLegacyFallbacks),
        Interlocked.Read(ref _combatDomainEventShadowChecks),
        Interlocked.Read(ref _combatDomainEventShadowMismatches),
        Interlocked.Read(ref _combatDomainEventBudgetExhaustions));

    private void InitializeCombatDomainEvents(CombatDomainEventOptions options)
    {
        _combatDomainEventOptions = options;
        if (options.Mode != CombatDomainEventRolloutMode.Disabled)
        {
            _combatDomainEventBuffer = new BoundedCombatDomainEventBuffer(options.Capacity);
        }
    }

    private void DisposeCombatDomainEvents()
    {
        CombatDomainEventBridge.Uninstall(this);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 57, "GameSvr/Simulation/CombatDomainEventBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_combatDomainEventBuffer?.ActiveCount == 0)
                {
                    _combatDomainEventBuffer.Clear();
                }
                _combatDomainEventBuffer = null;
            }
        }
        GameServerMetrics.PublishCombatDomainEvents(default);
    }

    internal bool TryApplyCombatDomainDeathAuthority(TBaseObject target)
    {
        if (_combatDomainEventOptions.Mode != CombatDomainEventRolloutMode.Authority || target == null)
        {
            return false;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 57, "GameSvr/Simulation/CombatDomainEventBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_combatDomainEventAuthorityDegraded ||
                    !_handles.TryGetValue(target, out EntityId targetEntity) ||
                    !_registry.IsAlive(targetEntity))
                {
                    Interlocked.Increment(ref _combatDomainEventLegacyFallbacks);
                    PublishCombatDomainEventMetrics();
                    return false;
                }

                EntityId sourceEntity = default;
                TBaseObject source = target.m_LastHiter;
                if (source != null &&
                    (!_handles.TryGetValue(source, out sourceEntity) || !_registry.IsAlive(sourceEntity)))
                {
                    Interlocked.Increment(ref _combatDomainEventLegacyFallbacks);
                    PublishCombatDomainEventMetrics();
                    return false;
                }

                uint sequence = NextCombatDomainEventSequence();
                CombatDomainEvent combatEvent = new(
                    targetEntity,
                    sourceEntity,
                    sequence,
                    CombatDomainEventKind.Death,
                    0,
                    0,
                    0);
                if (!_combatDomainEventBuffer.TryEnqueue(combatEvent))
                {
                    _combatDomainEventAuthorityDegraded = true;
                    Interlocked.Increment(ref _combatDomainEventCapacityRejections);
                    Interlocked.Increment(ref _combatDomainEventLegacyFallbacks);
                    PublishCombatDomainEventMetrics();
                    return false;
                }

                Interlocked.Increment(ref _combatDomainEventsSubmitted);
                DrainCombatDomainEventsLocked(1);
                if (_combatDomainEventResultSequence != sequence || !_combatDomainEventResultBegan)
                {
                    _combatDomainEventAuthorityDegraded = true;
                    Interlocked.Increment(ref _combatDomainEventLegacyFallbacks);
                    PublishCombatDomainEventMetrics();
                    return false;
                }

                Interlocked.Increment(ref _combatDomainEventAuthorityApplied);
                PublishCombatDomainEventMetrics();
                return true;
            }
        }
    }

    internal void ObserveCombatDomainDeath(TBaseObject target, bool beforeDeath)
    {
        if (_combatDomainEventOptions.Mode != CombatDomainEventRolloutMode.Shadow || target == null)
        {
            return;
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 57, "GameSvr/Simulation/CombatDomainEventBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_handles.TryGetValue(target, out EntityId targetEntity) || !_registry.IsAlive(targetEntity))
                {
                    Interlocked.Increment(ref _combatDomainEventGenerationRejections);
                    PublishCombatDomainEventMetrics();
                    return;
                }

                EntityId sourceEntity = default;
                if (target.m_LastHiter != null)
                {
                    _handles.TryGetValue(target.m_LastHiter, out sourceEntity);
                }
                CombatDomainEvent combatEvent = new(
                    targetEntity,
                    sourceEntity,
                    NextCombatDomainEventSequence(),
                    CombatDomainEventKind.Death,
                    beforeDeath ? 1 : 0,
                    target.m_boDeath ? 1 : 0,
                    CombatDomainShadowFlag);
                if (!_combatDomainEventBuffer.TryEnqueue(combatEvent))
                {
                    Interlocked.Increment(ref _combatDomainEventCapacityRejections);
                    PublishCombatDomainEventMetrics();
                    return;
                }

                Interlocked.Increment(ref _combatDomainEventsSubmitted);
                DrainCombatDomainEventsLocked(1);
                PublishCombatDomainEventMetrics();
            }
        }
    }

    internal bool EnqueueCombatDomainDeathForTests(TBaseObject target)
    {
        if (_combatDomainEventBuffer == null || target == null)
        {
            return false;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 57, "GameSvr/Simulation/CombatDomainEventBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_handles.TryGetValue(target, out EntityId targetEntity) || !_registry.IsAlive(targetEntity))
                {
                    return false;
                }
                CombatDomainEvent combatEvent = new(
                    targetEntity,
                    default,
                    NextCombatDomainEventSequence(),
                    CombatDomainEventKind.Death,
                    0,
                    0,
                    0);
                if (!_combatDomainEventBuffer.TryEnqueue(combatEvent))
                {
                    return false;
                }
                Interlocked.Increment(ref _combatDomainEventsSubmitted);
                return true;
            }
        }
    }

    internal void DrainCombatDomainEventBoundary()
    {
        if (_combatDomainEventBuffer == null)
        {
            return;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 57, "GameSvr/Simulation/CombatDomainEventBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                DrainCombatDomainEventsLocked(_combatDomainEventOptions.MaxEventsPerDrain);
                PublishCombatDomainEventMetrics();
            }
        }
    }

    private void DrainCombatDomainEventsLocked(int maxEvents)
    {
        if (_combatDomainEventBuffer == null || _combatDomainEventBuffer.PendingCount == 0)
        {
            return;
        }

        CombatDomainEventDrainResult result = _combatDomainEventBuffer.Drain(this, maxEvents);
        if (result.BudgetExhausted)
        {
            Interlocked.Increment(ref _combatDomainEventBudgetExhaustions);
            _combatDomainEventAuthorityDegraded =
                _combatDomainEventOptions.Mode == CombatDomainEventRolloutMode.Authority;
        }
    }

    bool ICombatDomainEventConsumer.TryBegin(in CombatDomainEvent combatEvent)
    {
        _combatDomainEventResultSequence = combatEvent.Sequence;
        _combatDomainEventResultBegan = false;
        if (!_registry.IsAlive(combatEvent.Target) ||
            !TryResolve(combatEvent.Target, out object value) ||
            value is not TBaseObject)
        {
            Interlocked.Increment(ref _combatDomainEventGenerationRejections);
            return false;
        }

        _combatDomainEventResultBegan = true;
        if ((combatEvent.Flags & CombatDomainShadowFlag) != 0)
        {
            Interlocked.Increment(ref _combatDomainEventShadowChecks);
            if ((((TBaseObject)value).m_boDeath ? 1 : 0) != combatEvent.Data1)
            {
                Interlocked.Increment(ref _combatDomainEventShadowMismatches);
            }
        }
        return true;
    }

    bool ICombatDomainEventConsumer.ProcessStage(
        in CombatDomainEvent combatEvent,
        CombatDomainEventStage stage)
    {
        Interlocked.Increment(ref _combatDomainEventStagesProcessed);
        if ((combatEvent.Flags & CombatDomainShadowFlag) != 0)
        {
            return true;
        }
        if (!_registry.IsAlive(combatEvent.Target) ||
            !TryResolve(combatEvent.Target, out object value) ||
            value is not TBaseObject target)
        {
            Interlocked.Increment(ref _combatDomainEventGenerationRejections);
            Interlocked.Increment(ref _combatDomainEventStageAborts);
            return false;
        }

        RandomStreamSystem randomSystem = stage switch
        {
            CombatDomainEventStage.OwnedSlaveScript => RandomStreamSystem.Script,
            CombatDomainEventStage.DeathScript => RandomStreamSystem.Script,
            CombatDomainEventStage.KillProgressionQuestAndNotice => RandomStreamSystem.Script,
            CombatDomainEventStage.Drop => RandomStreamSystem.Loot,
            CombatDomainEventStage.WorldAndNetwork => RandomStreamSystem.Network,
            _ => RandomStreamSystem.Combat
        };
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(randomSystem);
        bool completed = target.ApplyDeathDomainEventStage(stage);
        if (!completed && stage != CombatDomainEventStage.DeathState)
        {
            Interlocked.Increment(ref _combatDomainEventStageAborts);
        }
        return completed;
    }

    void ICombatDomainEventConsumer.End(in CombatDomainEvent combatEvent, bool completed)
    {
        _combatDomainEventResultSequence = combatEvent.Sequence;
        _combatDomainEventResultBegan = true;
        Interlocked.Increment(ref _combatDomainEventsProcessed);
    }

    private uint NextCombatDomainEventSequence()
    {
        _nextCombatDomainEventSequence++;
        if (_nextCombatDomainEventSequence == 0) _nextCombatDomainEventSequence = 1;
        return _nextCombatDomainEventSequence;
    }

    private void PublishCombatDomainEventMetrics() =>
        GameServerMetrics.PublishCombatDomainEvents(CombatDomainMetrics);
}

internal static class CombatDomainEventBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryApplyDeath(TBaseObject target) =>
        Volatile.Read(ref _host)?.TryApplyCombatDomainDeathAuthority(target) == true;

    public static void ObserveDeath(TBaseObject target, bool beforeDeath) =>
        Volatile.Read(ref _host)?.ObserveCombatDomainDeath(target, beforeDeath);
}