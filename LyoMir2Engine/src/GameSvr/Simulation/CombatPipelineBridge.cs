using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum CombatPipelineRolloutMode : byte
{
    Disabled = 0,
    Shadow = 1,
    Authority = 2
}

internal sealed record CombatPipelineOptions(
    CombatPipelineRolloutMode Mode,
    int HitCapacity,
    int DamageCapacity,
    int DeathCapacity,
    int MaxCommandsPerDrain)
{
    private const int DefaultHitCapacity = 4_096;
    private const int DefaultDamageCapacity = 8_192;
    private const int DefaultDeathCapacity = 2_048;
    private const int DefaultMaxCommandsPerDrain = 32_768;

    public static CombatPipelineOptions Disabled { get; } = new(
        CombatPipelineRolloutMode.Disabled,
        DefaultHitCapacity,
        DefaultDamageCapacity,
        DefaultDeathCapacity,
        DefaultMaxCommandsPerDrain);

    public static CombatPipelineOptions FromEnvironment()
    {
        string value = Environment.GetEnvironmentVariable("LYOMIR_COMBAT_PIPELINE_MODE") ?? string.Empty;
        CombatPipelineRolloutMode mode = value.Trim().ToUpperInvariant() switch
        {
            "SHADOW" => CombatPipelineRolloutMode.Shadow,
            "AUTHORITY" => CombatPipelineRolloutMode.Authority,
            _ => CombatPipelineRolloutMode.Disabled
        };
        return new CombatPipelineOptions(
            mode,
            ReadCombatBoundedInt("LYOMIR_COMBAT_PIPELINE_HIT_CAPACITY", DefaultHitCapacity, 64, 262_144),
            ReadCombatBoundedInt("LYOMIR_COMBAT_PIPELINE_DAMAGE_CAPACITY", DefaultDamageCapacity, 64, 262_144),
            ReadCombatBoundedInt("LYOMIR_COMBAT_PIPELINE_DEATH_CAPACITY", DefaultDeathCapacity, 16, 65_536),
            ReadCombatBoundedInt("LYOMIR_COMBAT_PIPELINE_MAX_DRAIN", DefaultMaxCommandsPerDrain, 64, 524_288));
    }

    private static int ReadCombatBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int parsed) && parsed >= minimum && parsed <= maximum
            ? parsed
            : fallback;
    }
}

internal readonly record struct CombatPipelineMetrics(
    long HitsSubmitted,
    long DamagesSubmitted,
    long DeathsSubmitted,
    long HitsProcessed,
    long DamagesProcessed,
    long DeathsProcessed,
    long CapacityRejections,
    long GenerationRejections,
    long AuthorityApplied,
    long LegacyFallbacks,
    long ShadowChecks,
    long ShadowMismatches,
    long BudgetExhaustions);

internal sealed partial class VisibilityGridShadowHost : ICombatPipelineConsumer
{
    private const uint CombatShadowFlag = 1;
    private const uint CombatHitReactionFlag = 1 << 1;
    private const uint CombatPhysicalCalculationFlag = 1 << 2;
    private const uint CombatMagicCalculationFlag = 1 << 3;
    private const uint CombatAllowReflectFlag = 1 << 4;
    private const uint CombatAllowAttackBonusFlag = 1 << 5;
    private CombatPipelineOptions _combatOptions = CombatPipelineOptions.Disabled;
    private BoundedCombatPipeline _combatPipeline;
    private uint _nextCombatSequence;
    private bool _combatAuthorityDegraded;
    private uint _combatHitResultSequence;
    private int _combatHitResultValue;
    private long _combatHitsSubmitted;
    private long _combatDamagesSubmitted;
    private long _combatDeathsSubmitted;
    private long _combatHitsProcessed;
    private long _combatDamagesProcessed;
    private long _combatDeathsProcessed;
    private long _combatCapacityRejections;
    private long _combatGenerationRejections;
    private long _combatAuthorityApplied;
    private long _combatLegacyFallbacks;
    private long _combatShadowChecks;
    private long _combatShadowMismatches;
    private long _combatBudgetExhaustions;

    internal CombatPipelineMetrics CombatMetrics => new(
        Interlocked.Read(ref _combatHitsSubmitted),
        Interlocked.Read(ref _combatDamagesSubmitted),
        Interlocked.Read(ref _combatDeathsSubmitted),
        Interlocked.Read(ref _combatHitsProcessed),
        Interlocked.Read(ref _combatDamagesProcessed),
        Interlocked.Read(ref _combatDeathsProcessed),
        Interlocked.Read(ref _combatCapacityRejections),
        Interlocked.Read(ref _combatGenerationRejections),
        Interlocked.Read(ref _combatAuthorityApplied),
        Interlocked.Read(ref _combatLegacyFallbacks),
        Interlocked.Read(ref _combatShadowChecks),
        Interlocked.Read(ref _combatShadowMismatches),
        Interlocked.Read(ref _combatBudgetExhaustions));

    private void InitializeCombatPipeline(CombatPipelineOptions options)
    {
        _combatOptions = options;
        if (options.Mode == CombatPipelineRolloutMode.Disabled)
        {
            return;
        }
        _combatPipeline = new BoundedCombatPipeline(
            options.HitCapacity,
            options.DamageCapacity,
            options.DeathCapacity);
    }

    private void DisposeCombatPipeline()
    {
        CombatPipelineBridge.Uninstall(this);
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                _combatPipeline?.Clear();
                _combatPipeline = null;
            }
        }
        GameServerMetrics.PublishCombatPipeline(default);
    }

    internal bool TryApplyCombatHitAuthority(AnimalObject target, TBaseObject source) =>
        TrySubmitCombatAuthority(target, source, CombatPipelineStage.Hit, 0, CombatHitReactionFlag);

    internal bool TryResolvePhysicalHitAuthority(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        out ushort result)
    {
        bool handled = TryResolveHitAuthority(
            target, source, damage, CombatPhysicalCalculationFlag, allowReflect, allowAttackBonus, out int resolved);
        result = (ushort)Math.Clamp(resolved, 0, ushort.MaxValue);
        return handled;
    }

    internal bool TryResolveMagicHitAuthority(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        out int result) =>
        TryResolveHitAuthority(
            target, source, damage, CombatMagicCalculationFlag, allowReflect, allowAttackBonus, out result);

    internal bool TryApplyCombatDamageAuthority(TBaseObject target, int damage) =>
        TrySubmitCombatAuthority(target, target?.m_LastHiter, CombatPipelineStage.Damage, damage);

    internal bool TryApplyCombatDeathAuthority(TBaseObject target) =>
        TrySubmitCombatAuthority(target, target?.m_LastHiter, CombatPipelineStage.Death, 0);

    internal void ObserveCombatHit(AnimalObject target, TBaseObject source, int beforeTick)
    {
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Shadow || target == null)
        {
            return;
        }
        SubmitCombatShadow(target, source, CombatPipelineStage.Hit, 0, beforeTick, target.m_dwStruckTick, CombatHitReactionFlag);
    }

    internal void ObservePhysicalHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        ushort result) =>
        ObserveHitCalculation(target, source, damage, allowReflect, allowAttackBonus, result, CombatPhysicalCalculationFlag);

    internal void ObserveMagicHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        int result) =>
        ObserveHitCalculation(target, source, damage, allowReflect, allowAttackBonus, result, CombatMagicCalculationFlag);

    internal void ObserveCombatDamage(TBaseObject target, int damage, int beforeHealth)
    {
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Shadow || target == null)
        {
            return;
        }
        SubmitCombatShadow(target, target.m_LastHiter, CombatPipelineStage.Damage, damage, beforeHealth, target.m_WAbil.HP);
    }

    internal void ObserveCombatDeath(TBaseObject target, bool beforeDeath)
    {
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Shadow || target == null)
        {
            return;
        }
        SubmitCombatShadow(target, target.m_LastHiter, CombatPipelineStage.Death, 0, beforeDeath ? 1 : 0, target.m_boDeath ? 1 : 0);
    }

    internal void DrainCombatPipelineBoundary()
    {
        using RandomStreamContext.Scope randomScope = RandomStreamContext.EnterSystem(RandomStreamSystem.Combat);
        if (_combatPipeline == null)
        {
            return;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                DrainCombatPipelineLocked();
            }
        }
    }

    internal bool EnqueueCombatDamageForTests(TBaseObject target, int damage)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_combatPipeline == null || target == null ||
                    !_handles.TryGetValue(target, out EntityId targetEntity) ||
                    !_registry.IsAlive(targetEntity))
                {
                    return false;
                }
                return TryEnqueueCombatLocked(new CombatPipelineCommand(
                    targetEntity,
                    default,
                    NextCombatSequence(),
                    CombatPipelineStage.Damage,
                    damage,
                    0,
                    0,
                    0));
            }
        }
    }

    private bool TrySubmitCombatAuthority(
        TBaseObject target,
        TBaseObject source,
        CombatPipelineStage stage,
        int value,
        uint flags = 0)
    {
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Authority || target == null)
        {
            return false;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_combatAuthorityDegraded ||
                    !_handles.TryGetValue(target, out EntityId targetEntity) ||
                    !_registry.IsAlive(targetEntity))
                {
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }

                EntityId sourceEntity = default;
                if (source != null &&
                    (!_handles.TryGetValue(source, out sourceEntity) || !_registry.IsAlive(sourceEntity)))
                {
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }

                CombatPipelineCommand command = new(
                    targetEntity,
                    sourceEntity,
                    NextCombatSequence(),
                    stage,
                    value,
                    0,
                    0,
                    flags);
                if (!TryEnqueueCombatLocked(command))
                {
                    _combatAuthorityDegraded = true;
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }

                DrainCombatPipelineLocked();
                Interlocked.Increment(ref _combatAuthorityApplied);
                PublishCombatPipelineMetrics();
                return true;
            }
        }
    }

    private bool TryResolveHitAuthority(
        TBaseObject target,
        TBaseObject source,
        int damage,
        uint calculationFlag,
        bool allowReflect,
        bool allowAttackBonus,
        out int result)
    {
        result = 0;
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Authority || target == null)
        {
            return false;
        }
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (_combatAuthorityDegraded ||
                    !_handles.TryGetValue(target, out EntityId targetEntity) ||
                    !_registry.IsAlive(targetEntity))
                {
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }
                EntityId sourceEntity = default;
                if (source != null &&
                    (!_handles.TryGetValue(source, out sourceEntity) || !_registry.IsAlive(sourceEntity)))
                {
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }
                uint flags = calculationFlag;
                if (allowReflect) flags |= CombatAllowReflectFlag;
                if (allowAttackBonus) flags |= CombatAllowAttackBonusFlag;
                uint sequence = NextCombatSequence();
                CombatPipelineCommand command = new(
                    targetEntity, sourceEntity, sequence, CombatPipelineStage.Hit, damage, 0, 0, flags);
                if (!TryEnqueueCombatLocked(command))
                {
                    _combatAuthorityDegraded = true;
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }
                DrainCombatPipelineLocked();
                if (_combatHitResultSequence != sequence)
                {
                    _combatAuthorityDegraded = true;
                    Interlocked.Increment(ref _combatLegacyFallbacks);
                    PublishCombatPipelineMetrics();
                    return false;
                }
                result = _combatHitResultValue;
                Interlocked.Increment(ref _combatAuthorityApplied);
                PublishCombatPipelineMetrics();
                return true;
            }
        }
    }

    private void ObserveHitCalculation(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        int result,
        uint calculationFlag)
    {
        if (_combatOptions.Mode != CombatPipelineRolloutMode.Shadow || target == null)
        {
            return;
        }
        uint flags = calculationFlag;
        if (allowReflect) flags |= CombatAllowReflectFlag;
        if (allowAttackBonus) flags |= CombatAllowAttackBonusFlag;
        SubmitCombatShadow(target, source, CombatPipelineStage.Hit, damage, 0, result, flags);
    }

    private void SubmitCombatShadow(
        TBaseObject target,
        TBaseObject source,
        CombatPipelineStage stage,
        int value,
        int before,
        int after,
        uint flags = 0)
    {
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_sync, 58, "GameSvr/Simulation/CombatPipelineBridge.cs :: _sync"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                if (!_handles.TryGetValue(target, out EntityId targetEntity) ||
                    !_registry.IsAlive(targetEntity))
                {
                    Interlocked.Increment(ref _combatShadowMismatches);
                    PublishCombatPipelineMetrics();
                    return;
                }
                EntityId sourceEntity = default;
                if (source != null &&
                    (!_handles.TryGetValue(source, out sourceEntity) || !_registry.IsAlive(sourceEntity)))
                {
                    Interlocked.Increment(ref _combatShadowMismatches);
                    PublishCombatPipelineMetrics();
                    return;
                }
                CombatPipelineCommand command = new(
                    targetEntity,
                    sourceEntity,
                    NextCombatSequence(),
                    stage,
                    value,
                    before,
                    after,
                    CombatShadowFlag | flags);
                if (TryEnqueueCombatLocked(command))
                {
                    DrainCombatPipelineLocked();
                }
                PublishCombatPipelineMetrics();
            }
        }
    }

    private bool TryEnqueueCombatLocked(in CombatPipelineCommand command)
    {
        if (_combatPipeline == null || !_combatPipeline.TryEnqueue(command))
        {
            Interlocked.Increment(ref _combatCapacityRejections);
            return false;
        }
        switch (command.Stage)
        {
            case CombatPipelineStage.Hit:
                Interlocked.Increment(ref _combatHitsSubmitted);
                break;
            case CombatPipelineStage.Damage:
                Interlocked.Increment(ref _combatDamagesSubmitted);
                break;
            case CombatPipelineStage.Death:
                Interlocked.Increment(ref _combatDeathsSubmitted);
                break;
        }
        return true;
    }

    private void DrainCombatPipelineLocked()
    {
        if (_combatPipeline == null || _combatPipeline.PendingCount == 0)
        {
            return;
        }
        CombatPipelineDrainResult result = _combatPipeline.Drain(this, _combatOptions.MaxCommandsPerDrain);
        if (result.BudgetExhausted)
        {
            _combatAuthorityDegraded = _combatOptions.Mode == CombatPipelineRolloutMode.Authority;
            _combatPipeline.Clear();
            Interlocked.Increment(ref _combatBudgetExhaustions);
        }
    }

    void ICombatPipelineConsumer.ProcessHit(in CombatPipelineCommand command)
    {
        Interlocked.Increment(ref _combatHitsProcessed);
        if (!TryResolveCombatTarget(command, out TBaseObject target))
        {
            return;
        }
        TBaseObject source = ResolveCombatSource(command.Source);
        if (command.Source.IsValid && source == null)
        {
            Interlocked.Increment(ref _combatGenerationRejections);
            return;
        }

        uint operation = command.Flags &
            (CombatHitReactionFlag | CombatPhysicalCalculationFlag | CombatMagicCalculationFlag);
        if ((command.Flags & CombatShadowFlag) != 0)
        {
            Interlocked.Increment(ref _combatShadowChecks);
            bool mismatch = operation switch
            {
                CombatHitReactionFlag => target is not AnimalObject animal || animal.m_dwStruckTick != command.Data1,
                CombatPhysicalCalculationFlag => command.Data1 < 0 || command.Data1 > ushort.MaxValue,
                CombatMagicCalculationFlag => command.Data1 < 0,
                _ => true
            };
            if (mismatch)
            {
                Interlocked.Increment(ref _combatShadowMismatches);
            }
            return;
        }

        switch (operation)
        {
            case CombatHitReactionFlag when target is AnimalObject animal:
                animal.ApplyStruckPipelineCore(source);
                break;
            case CombatPhysicalCalculationFlag:
                _combatHitResultValue = target.ApplyHitStruckDamagePipelineCore(
                    source,
                    command.Value,
                    (command.Flags & CombatAllowReflectFlag) != 0,
                    (command.Flags & CombatAllowAttackBonusFlag) != 0);
                _combatHitResultSequence = command.Sequence;
                break;
            case CombatMagicCalculationFlag:
                _combatHitResultValue = target.ApplyMagStruckDamagePipelineCore(
                    source,
                    command.Value,
                    (command.Flags & CombatAllowReflectFlag) != 0,
                    (command.Flags & CombatAllowAttackBonusFlag) != 0);
                _combatHitResultSequence = command.Sequence;
                break;
            default:
                Interlocked.Increment(ref _combatGenerationRejections);
                break;
        }
    }

    void ICombatPipelineConsumer.ProcessDamage(in CombatPipelineCommand command)
    {
        Interlocked.Increment(ref _combatDamagesProcessed);
        if (!TryResolveCombatTarget(command, out TBaseObject target))
        {
            return;
        }
        if ((command.Flags & CombatShadowFlag) != 0)
        {
            Interlocked.Increment(ref _combatShadowChecks);
            if (target.m_WAbil.HP != command.Data1)
            {
                Interlocked.Increment(ref _combatShadowMismatches);
            }
            return;
        }
        target.ApplyStruckDamagePipelineCore(command.Value);
    }

    void ICombatPipelineConsumer.ProcessDeath(in CombatPipelineCommand command)
    {
        Interlocked.Increment(ref _combatDeathsProcessed);
        if (!TryResolveCombatTarget(command, out TBaseObject target))
        {
            return;
        }
        if ((command.Flags & CombatShadowFlag) != 0)
        {
            Interlocked.Increment(ref _combatShadowChecks);
            if ((target.m_boDeath ? 1 : 0) != command.Data1)
            {
                Interlocked.Increment(ref _combatShadowMismatches);
            }
            return;
        }
        bool beforeDeath = target.m_boDeath;
        if (!TryApplyCombatDomainDeathAuthority(target))
        {
            target.ApplyDeathPipelineCore();
            ObserveCombatDomainDeath(target, beforeDeath);
        }
    }

    private bool TryResolveCombatTarget(in CombatPipelineCommand command, out TBaseObject target)
    {
        if (!_registry.IsAlive(command.Target) ||
            !TryResolve(command.Target, out object value) ||
            value is not TBaseObject actor)
        {
            target = null;
            Interlocked.Increment(ref _combatGenerationRejections);
            return false;
        }
        target = actor;
        return true;
    }

    private TBaseObject ResolveCombatSource(EntityId source)
    {
        if (!source.IsValid)
        {
            return null;
        }
        return _registry.IsAlive(source) && TryResolve(source, out object value)
            ? value as TBaseObject
            : null;
    }

    private uint NextCombatSequence()
    {
        _nextCombatSequence++;
        if (_nextCombatSequence == 0) _nextCombatSequence = 1;
        return _nextCombatSequence;
    }

    private void PublishCombatPipelineMetrics() =>
        GameServerMetrics.PublishCombatPipeline(CombatMetrics);
}

internal static class CombatPipelineBridge
{
    private static VisibilityGridShadowHost _host;

    public static void Install(VisibilityGridShadowHost host)
    {
        ArgumentNullException.ThrowIfNull(host);
        Volatile.Write(ref _host, host);
    }

    public static void Uninstall(VisibilityGridShadowHost host) =>
        Interlocked.CompareExchange(ref _host, null, host);

    public static bool TryApplyHit(AnimalObject target, TBaseObject source) =>
        Volatile.Read(ref _host)?.TryApplyCombatHitAuthority(target, source) == true;

    public static bool TryResolvePhysicalHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        out ushort result)
    {
        VisibilityGridShadowHost host = Volatile.Read(ref _host);
        if (host != null)
        {
            return host.TryResolvePhysicalHitAuthority(
                target, source, damage, allowReflect, allowAttackBonus, out result);
        }
        result = 0;
        return false;
    }

    public static bool TryResolveMagicHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        out int result)
    {
        VisibilityGridShadowHost host = Volatile.Read(ref _host);
        if (host != null)
        {
            return host.TryResolveMagicHitAuthority(
                target, source, damage, allowReflect, allowAttackBonus, out result);
        }
        result = 0;
        return false;
    }

    public static bool TryApplyDamage(TBaseObject target, int damage) =>
        Volatile.Read(ref _host)?.TryApplyCombatDamageAuthority(target, damage) == true;

    public static bool TryApplyDeath(TBaseObject target) =>
        Volatile.Read(ref _host)?.TryApplyCombatDeathAuthority(target) == true;

    public static void ObserveHit(AnimalObject target, TBaseObject source, int beforeTick) =>
        Volatile.Read(ref _host)?.ObserveCombatHit(target, source, beforeTick);

    public static void ObservePhysicalHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        ushort result) =>
        Volatile.Read(ref _host)?.ObservePhysicalHit(
            target, source, damage, allowReflect, allowAttackBonus, result);

    public static void ObserveMagicHit(
        TBaseObject target,
        TBaseObject source,
        int damage,
        bool allowReflect,
        bool allowAttackBonus,
        int result) =>
        Volatile.Read(ref _host)?.ObserveMagicHit(
            target, source, damage, allowReflect, allowAttackBonus, result);

    public static void ObserveDamage(TBaseObject target, int damage, int beforeHealth) =>
        Volatile.Read(ref _host)?.ObserveCombatDamage(target, damage, beforeHealth);

    public static void ObserveDeath(TBaseObject target, bool beforeDeath) =>
        Volatile.Read(ref _host)?.ObserveCombatDeath(target, beforeDeath);
}
