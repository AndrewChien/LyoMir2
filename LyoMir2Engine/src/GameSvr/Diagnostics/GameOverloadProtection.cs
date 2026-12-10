using System.Globalization;
using AdminContracts;
using GameSvr.Runtime;

namespace GameSvr;

internal enum GameOverloadLevel
{
    Normal = 0,
    LightDegradation = 1,
    HeavyThrottling = 2,
    ProtectiveLoginRejection = 3
}

internal sealed record GameOverloadOptions
{
    public TimeSpan LightEntryDelay { get; init; } = TimeSpan.FromSeconds(3);

    public TimeSpan HeavyEntryDelay { get; init; } = TimeSpan.FromSeconds(5);

    public TimeSpan ProtectiveEntryDelay { get; init; } = TimeSpan.FromSeconds(10);

    public TimeSpan RecoveryStepDelay { get; init; } = TimeSpan.FromSeconds(30);

    public GameOverloadRuntimeProfile LightProfile { get; init; } = new(
        GameOverloadLevel.LightDegradation,
        AiBudgetPercent: 50,
        AiDecisionCap: 128,
        MonsterSpawnCapPerTick: 128,
        MinimumBroadcastBatchBytes: 64 * 1024,
        MinimumBroadcastBatchMessages: 256,
        AllowRobotLogin: true,
        HumanLoginRatePerSecond: 0,
        RejectNewHumanLogins: false);

    public GameOverloadRuntimeProfile HeavyProfile { get; init; } = new(
        GameOverloadLevel.HeavyThrottling,
        AiBudgetPercent: 25,
        AiDecisionCap: 32,
        MonsterSpawnCapPerTick: 32,
        MinimumBroadcastBatchBytes: 128 * 1024,
        MinimumBroadcastBatchMessages: 512,
        AllowRobotLogin: false,
        HumanLoginRatePerSecond: 4,
        RejectNewHumanLogins: false);

    public GameOverloadRuntimeProfile ProtectiveProfile { get; init; } = new(
        GameOverloadLevel.ProtectiveLoginRejection,
        AiBudgetPercent: 10,
        AiDecisionCap: 1,
        MonsterSpawnCapPerTick: 8,
        MinimumBroadcastBatchBytes: 256 * 1024,
        MinimumBroadcastBatchMessages: 1024,
        AllowRobotLogin: false,
        HumanLoginRatePerSecond: 0,
        RejectNewHumanLogins: true);

    public static GameOverloadOptions FromEnvironment()
    {
        return new GameOverloadOptions
        {
            LightEntryDelay = TimeSpan.FromSeconds(ReadBoundedInt("LYOMIR2_OVERLOAD_LIGHT_ENTRY_SECONDS", 3, 0, 3600)),
            HeavyEntryDelay = TimeSpan.FromSeconds(ReadBoundedInt("LYOMIR2_OVERLOAD_HEAVY_ENTRY_SECONDS", 5, 0, 3600)),
            ProtectiveEntryDelay = TimeSpan.FromSeconds(ReadBoundedInt("LYOMIR2_OVERLOAD_PROTECTIVE_ENTRY_SECONDS", 10, 0, 3600)),
            RecoveryStepDelay = TimeSpan.FromSeconds(ReadBoundedInt("LYOMIR2_OVERLOAD_RECOVERY_STEP_SECONDS", 30, 1, 86_400)),
            LightProfile = CreateProfileFromEnvironment(
                GameOverloadLevel.LightDegradation,
                "LIGHT",
                50,
                128,
                128,
                64 * 1024,
                256,
                allowRobotLogin: true,
                humanLoginRatePerSecond: 0,
                rejectNewHumanLogins: false),
            HeavyProfile = CreateProfileFromEnvironment(
                GameOverloadLevel.HeavyThrottling,
                "HEAVY",
                25,
                32,
                32,
                128 * 1024,
                512,
                allowRobotLogin: false,
                humanLoginRatePerSecond: 4,
                rejectNewHumanLogins: false),
            ProtectiveProfile = CreateProfileFromEnvironment(
                GameOverloadLevel.ProtectiveLoginRejection,
                "PROTECTIVE",
                10,
                1,
                8,
                256 * 1024,
                1024,
                allowRobotLogin: false,
                humanLoginRatePerSecond: 0,
                rejectNewHumanLogins: true)
        };
    }

    public GameOverloadRuntimeProfile ProfileFor(GameOverloadLevel level) => level switch
    {
        GameOverloadLevel.LightDegradation => LightProfile,
        GameOverloadLevel.HeavyThrottling => HeavyProfile,
        GameOverloadLevel.ProtectiveLoginRejection => ProtectiveProfile,
        _ => GameOverloadRuntimeProfile.Normal
    };

    private static GameOverloadRuntimeProfile CreateProfileFromEnvironment(
        GameOverloadLevel level,
        string prefix,
        int aiBudgetPercent,
        int aiDecisionCap,
        int monsterSpawnCapPerTick,
        int minimumBroadcastBatchBytes,
        int minimumBroadcastBatchMessages,
        bool allowRobotLogin,
        int humanLoginRatePerSecond,
        bool rejectNewHumanLogins)
    {
        return new GameOverloadRuntimeProfile(
            level,
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_AI_PERCENT", aiBudgetPercent, 1, 100),
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_AI_CAP", aiDecisionCap, 1, GameRuntimeTuningCoordinator.MaximumAiDecisionsPerTick),
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_SPAWN_CAP", monsterSpawnCapPerTick, 1, GameRuntimeTuningCoordinator.MaximumMonsterSpawnsPerTick),
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_BROADCAST_BYTES", minimumBroadcastBatchBytes, GameRuntimeTuningCoordinator.MinimumBroadcastBatchBytes, GameRuntimeTuningCoordinator.MaximumBroadcastBatchBytes),
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_BROADCAST_MESSAGES", minimumBroadcastBatchMessages, GameRuntimeTuningCoordinator.MinimumBroadcastBatchMessages, GameRuntimeTuningCoordinator.MaximumBroadcastBatchMessages),
            allowRobotLogin,
            ReadBoundedInt($"LYOMIR2_OVERLOAD_{prefix}_HUMAN_LOGINS_PER_SECOND", humanLoginRatePerSecond, 0, 10_000),
            rejectNewHumanLogins);
    }

    private static int ReadBoundedInt(string name, int fallback, int minimum, int maximum)
    {
        return int.TryParse(
                   Environment.GetEnvironmentVariable(name),
                   NumberStyles.Integer,
                   CultureInfo.InvariantCulture,
                   out int value)
               && value >= minimum
               && value <= maximum
            ? value
            : fallback;
    }
}

internal readonly record struct GameOverloadRuntimeProfile(
    GameOverloadLevel Level,
    int AiBudgetPercent,
    int AiDecisionCap,
    int MonsterSpawnCapPerTick,
    int MinimumBroadcastBatchBytes,
    int MinimumBroadcastBatchMessages,
    bool AllowRobotLogin,
    int HumanLoginRatePerSecond,
    bool RejectNewHumanLogins)
{
    public static GameOverloadRuntimeProfile Normal { get; } = new(
        GameOverloadLevel.Normal,
        AiBudgetPercent: 100,
        AiDecisionCap: GameRuntimeTuningCoordinator.MaximumAiDecisionsPerTick,
        MonsterSpawnCapPerTick: 0,
        MinimumBroadcastBatchBytes: 0,
        MinimumBroadcastBatchMessages: 0,
        AllowRobotLogin: true,
        HumanLoginRatePerSecond: 0,
        RejectNewHumanLogins: false);
}

internal readonly record struct GameOverloadLoginDecision(
    bool Accepted,
    GameOverloadLevel Level,
    string Reason,
    long RejectionSequence);

internal readonly record struct GameOverloadTransition(
    bool Changed,
    long Version,
    GameOverloadLevel Before,
    GameOverloadLevel After,
    string Reason,
    IReadOnlyList<string> Signals);

internal sealed class GameOverloadProtection
{
    private const int LoginCountBits = 20;
    private const long LoginCountMask = (1L << LoginCountBits) - 1;

    private readonly GameOverloadOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly GameOverloadAuditLedger _auditLedger;
    private DecisionState _decision;
    private AppliedState _applied;
    private long _loginWindow;
    private long _transitionsTotal;
    private long _humanLoginsAdmitted;
    private long _humanLoginsThrottled;
    private long _humanLoginsProtectiveRejected;
    private long _robotLoginDeferrals;

    public GameOverloadProtection()
        : this(GameOverloadOptions.FromEnvironment(), TimeProvider.System, null)
    {
    }

    internal GameOverloadProtection(GameOverloadOptions options, TimeProvider timeProvider)
        : this(options, timeProvider, null)
    {
    }

    internal GameOverloadProtection(GameOverloadAuditLedger auditLedger)
        : this(GameOverloadOptions.FromEnvironment(), TimeProvider.System, auditLedger)
    {
    }

    internal GameOverloadProtection(
        GameOverloadOptions options,
        TimeProvider timeProvider,
        GameOverloadAuditLedger auditLedger)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _auditLedger = auditLedger;
        DateTimeOffset now = _timeProvider.GetUtcNow();
        _decision = DecisionState.Startup(now);
        _applied = AppliedState.Startup(now);
    }

    public GameServerOverloadSnapshotDto GetSnapshot()
    {
        DecisionState decision = Volatile.Read(ref _decision);
        AppliedState applied = Volatile.Read(ref _applied);
        long nowTimestamp = _timeProvider.GetTimestamp();
        return CreateSnapshot(decision, applied, nowTimestamp);
    }

    public GameOverloadTransition Evaluate(GameServerAdminMetricsSnapshotDto metrics)
    {
        ArgumentNullException.ThrowIfNull(metrics);
        Classification classification = Classify(metrics);
        while (true)
        {
            DecisionState current = Volatile.Read(ref _decision);
            long nowTimestamp = _timeProvider.GetTimestamp();
            DateTimeOffset nowUtc = _timeProvider.GetUtcNow();
            DecisionState next = Advance(current, classification, nowTimestamp, nowUtc, out GameOverloadTransition transition);
            if (ReferenceEquals(Interlocked.CompareExchange(ref _decision, next, current), current))
            {
                if (transition.Changed)
                {
                    Interlocked.Increment(ref _transitionsTotal);
                    EnqueueAudit(
                        "Requested",
                        transition.Version,
                        transition.Before,
                        transition.After,
                        worldTick: 0,
                        transition.Reason,
                        transition.Signals,
                        appliedActions: null);
                }

                return transition;
            }
        }
    }

    public bool TryApplyPending(
        long worldTick,
        Func<GameOverloadRuntimeProfile, GameServerRuntimeTuningValuesDto> apply,
        out GameServerOverloadSnapshotDto snapshot)
    {
        ArgumentNullException.ThrowIfNull(apply);
        DecisionState decision = Volatile.Read(ref _decision);
        AppliedState applied = Volatile.Read(ref _applied);
        if (decision.Version <= applied.Version)
        {
            snapshot = CreateSnapshot(Volatile.Read(ref _decision), applied, _timeProvider.GetTimestamp());
            return false;
        }

        GameOverloadRuntimeProfile profile = _options.ProfileFor(decision.RequestedLevel);
        GameServerRuntimeTuningValuesDto effective = apply(profile);
        var nextApplied = new AppliedState(
            decision.Version,
            decision.RequestedLevel,
            _timeProvider.GetUtcNow(),
            worldTick,
            effective);
        Volatile.Write(ref _applied, nextApplied);
        EnqueueAudit(
            "Applied",
            nextApplied.Version,
            applied.Level,
            nextApplied.Level,
            worldTick,
            decision.Reason,
            decision.Signals,
            ToActions(profile, effective));
        snapshot = CreateSnapshot(Volatile.Read(ref _decision), nextApplied, _timeProvider.GetTimestamp());
        return true;
    }

    public void UpdateAppliedEffectiveValues(GameServerRuntimeTuningValuesDto values)
    {
        ArgumentNullException.ThrowIfNull(values);
        while (true)
        {
            AppliedState current = Volatile.Read(ref _applied);
            AppliedState next = current with { EffectiveValues = values };
            if (ReferenceEquals(Interlocked.CompareExchange(ref _applied, next, current), current))
            {
                return;
            }
        }
    }

    public void RecordManualBaselineRecomputed(GameServerRuntimeTuningValuesDto effectiveValues)
    {
        ArgumentNullException.ThrowIfNull(effectiveValues);
        AppliedState applied = Volatile.Read(ref _applied);
        if (applied.Level == GameOverloadLevel.Normal)
        {
            return;
        }

        EnqueueAudit(
            "EffectiveActionsUpdated",
            applied.Version,
            applied.Level,
            applied.Level,
            applied.WorldTick,
            "过载期间人工运行参数基线变化，已重新计算有效覆盖值。",
            Array.Empty<string>(),
            ToActions(_options.ProfileFor(applied.Level), effectiveValues));
    }

    public GameOverloadLoginDecision TryAdmitHumanLogin()
    {
        DecisionState decision = Volatile.Read(ref _decision);
        GameOverloadRuntimeProfile profile = _options.ProfileFor(decision.RequestedLevel);
        if (profile.RejectNewHumanLogins)
        {
            long rejected = Interlocked.Increment(ref _humanLoginsProtectiveRejected);
            return new GameOverloadLoginDecision(
                false,
                decision.RequestedLevel,
                "服务器处于保护性拒绝登录状态，请稍后重试。",
                rejected);
        }

        if (profile.HumanLoginRatePerSecond > 0 && !TryAcquireLoginSlot(profile.HumanLoginRatePerSecond))
        {
            long throttled = Interlocked.Increment(ref _humanLoginsThrottled);
            return new GameOverloadLoginDecision(
                false,
                decision.RequestedLevel,
                $"服务器处于重度限流状态，新登录限制为每秒 {profile.HumanLoginRatePerSecond} 个。",
                throttled);
        }

        Interlocked.Increment(ref _humanLoginsAdmitted);
        return new GameOverloadLoginDecision(true, decision.RequestedLevel, string.Empty, 0);
    }

    public bool AllowRobotLogin =>
        _options.ProfileFor(Volatile.Read(ref _decision).RequestedLevel).AllowRobotLogin;

    public bool RejectNewHumanLogins =>
        _options.ProfileFor(Volatile.Read(ref _decision).RequestedLevel).RejectNewHumanLogins;

    public GameOverloadRuntimeProfile CurrentAppliedProfile =>
        _options.ProfileFor(Volatile.Read(ref _applied).Level);

    public void RecordPendingHumanLoginsRejected(int count)
    {
        if (count > 0)
        {
            Interlocked.Add(ref _humanLoginsProtectiveRejected, count);
        }
    }

    public void RecordRobotLoginDeferred() => Interlocked.Increment(ref _robotLoginDeferrals);

    internal GameOverloadRuntimeProfile ProfileForValidation(GameOverloadLevel level) =>
        _options.ProfileFor(level);

    internal static GameServerRuntimeTuningValuesDto ComputeEffectiveValues(
        GameRuntimeTuningValues manual,
        GameOverloadRuntimeProfile profile)
    {
        int scaledAi = Math.Max(1, manual.NonCriticalAiDecisionsPerTick * profile.AiBudgetPercent / 100);
        int effectiveAi = Math.Min(scaledAi, profile.AiDecisionCap);
        int effectiveSpawns = profile.MonsterSpawnCapPerTick <= 0
            ? manual.MaxMonsterSpawnsPerTick
            : manual.MaxMonsterSpawnsPerTick <= 0
                ? profile.MonsterSpawnCapPerTick
                : Math.Min(manual.MaxMonsterSpawnsPerTick, profile.MonsterSpawnCapPerTick);
        return new GameServerRuntimeTuningValuesDto
        {
            NonCriticalAiDecisionsPerTick = effectiveAi,
            BroadcastMaxBatchBytes = Math.Clamp(
                Math.Max(manual.BroadcastMaxBatchBytes, profile.MinimumBroadcastBatchBytes),
                GameRuntimeTuningCoordinator.MinimumBroadcastBatchBytes,
                GameRuntimeTuningCoordinator.MaximumBroadcastBatchBytes),
            BroadcastMaxBatchMessages = Math.Clamp(
                Math.Max(manual.BroadcastMaxBatchMessages, profile.MinimumBroadcastBatchMessages),
                GameRuntimeTuningCoordinator.MinimumBroadcastBatchMessages,
                GameRuntimeTuningCoordinator.MaximumBroadcastBatchMessages),
            MaxMonsterSpawnsPerTick = effectiveSpawns
        };
    }

    private DecisionState Advance(
        DecisionState current,
        Classification classification,
        long nowTimestamp,
        DateTimeOffset nowUtc,
        out GameOverloadTransition transition)
    {
        GameOverloadLevel requested = current.RequestedLevel;
        if (classification.Level > requested)
        {
            bool sameCandidate = current.DesiredLevel == classification.Level && current.CandidateTimestamp != 0;
            long candidateTimestamp = sameCandidate ? current.CandidateTimestamp : Math.Max(1, nowTimestamp);
            DateTimeOffset candidateSinceUtc = sameCandidate ? current.CandidateSinceUtc!.Value : nowUtc;
            TimeSpan elapsed = _timeProvider.GetElapsedTime(candidateTimestamp, nowTimestamp);
            if (elapsed >= EntryDelay(classification.Level))
            {
                DecisionState transitioned = current with
                {
                    Version = checked(current.Version + 1),
                    RequestedLevel = classification.Level,
                    DesiredLevel = classification.Level,
                    RequestedAtUtc = nowUtc,
                    CandidateTimestamp = 0,
                    CandidateSinceUtc = null,
                    RecoveryTimestamp = 0,
                    RecoverySinceUtc = null,
                    Reason = classification.Reason,
                    Signals = classification.Signals
                };
                transition = CreateTransition(current, transitioned);
                return transitioned;
            }

            transition = default;
            return current with
            {
                DesiredLevel = classification.Level,
                CandidateTimestamp = candidateTimestamp,
                CandidateSinceUtc = candidateSinceUtc,
                RecoveryTimestamp = 0,
                RecoverySinceUtc = null,
                Reason = classification.Reason,
                Signals = classification.Signals
            };
        }

        if (classification.Level < requested)
        {
            bool sameRecovery = current.DesiredLevel == classification.Level && current.RecoveryTimestamp != 0;
            long recoveryTimestamp = sameRecovery ? current.RecoveryTimestamp : Math.Max(1, nowTimestamp);
            DateTimeOffset recoverySinceUtc = sameRecovery ? current.RecoverySinceUtc!.Value : nowUtc;
            TimeSpan elapsed = _timeProvider.GetElapsedTime(recoveryTimestamp, nowTimestamp);
            if (elapsed >= _options.RecoveryStepDelay)
            {
                GameOverloadLevel recoveredLevel = requested - 1;
                string reason = $"过载信号持续恢复，自动从 {DisplayName(requested)} 降至 {DisplayName(recoveredLevel)}。";
                DecisionState transitioned = current with
                {
                    Version = checked(current.Version + 1),
                    RequestedLevel = recoveredLevel,
                    DesiredLevel = classification.Level,
                    RequestedAtUtc = nowUtc,
                    CandidateTimestamp = 0,
                    CandidateSinceUtc = null,
                    RecoveryTimestamp = 0,
                    RecoverySinceUtc = null,
                    Reason = reason,
                    Signals = classification.Signals
                };
                transition = CreateTransition(current, transitioned);
                return transitioned;
            }

            transition = default;
            return current with
            {
                DesiredLevel = classification.Level,
                CandidateTimestamp = 0,
                CandidateSinceUtc = null,
                RecoveryTimestamp = recoveryTimestamp,
                RecoverySinceUtc = recoverySinceUtc,
                Reason = classification.Reason,
                Signals = classification.Signals
            };
        }

        transition = default;
        return current with
        {
            DesiredLevel = classification.Level,
            CandidateTimestamp = 0,
            CandidateSinceUtc = null,
            RecoveryTimestamp = 0,
            RecoverySinceUtc = null,
            Reason = classification.Reason,
            Signals = classification.Signals
        };
    }

    private Classification Classify(GameServerAdminMetricsSnapshotDto metrics)
    {
        var signals = new List<string>(8);
        int warningCount = 0;
        int criticalCount = 0;
        int criticalPendingCount = 0;
        foreach (GameServerAdminAlertDto alert in metrics.Alerts.Items)
        {
            if (alert.IsActive)
            {
                signals.Add(alert.Id + ":" + alert.Severity.ToLowerInvariant());
                if (string.Equals(alert.Severity, "Critical", StringComparison.OrdinalIgnoreCase))
                {
                    criticalCount++;
                }
                else
                {
                    warningCount++;
                }
            }
            else if (alert.State == "Pending" && string.Equals(alert.Severity, "Critical", StringComparison.OrdinalIgnoreCase))
            {
                signals.Add(alert.Id + ":pending");
                criticalPendingCount++;
            }
        }

        // Tick P99.9 is a long-window tail signal: keep a lone spike at heavy throttling so it cannot lock out every human login.
        bool protectiveEmergency = HasProtectiveEmergency(metrics, signals, out bool tickLatencyEmergency);
        GameOverloadLevel level = protectiveEmergency || criticalCount >= 2
            ? GameOverloadLevel.ProtectiveLoginRejection
            : tickLatencyEmergency || criticalCount >= 1 || warningCount >= 2
                ? GameOverloadLevel.HeavyThrottling
                : warningCount >= 1 || criticalPendingCount >= 1
                    ? GameOverloadLevel.LightDegradation
                    : GameOverloadLevel.Normal;
        string reason = level == GameOverloadLevel.Normal
            ? "当前没有满足过载策略的活动信号。"
            : $"目标级别为 {DisplayName(level)}，信号：{string.Join(",", signals)}。";
        return new Classification(level, reason, signals.ToArray());
    }

    private static bool HasProtectiveEmergency(
        GameServerAdminMetricsSnapshotDto metrics,
        ICollection<string> signals,
        out bool tickLatencyEmergency)
    {
        bool emergency = false;
        tickLatencyEmergency = false;
        GameServerAdminAlertDto tick = FindAlert(metrics.Alerts, "tick_latency_p999");
        if (tick != null
            && tick.ObservedSampleCount >= tick.RequiredSampleCount
            && tick.Threshold > 0
            && metrics.Tick.Latency.P999Milliseconds >= tick.Threshold * 2)
        {
            signals.Add("tick_latency_p999:emergency");
            tickLatencyEmergency = true;
        }

        GameServerAdminAlertDto gc = FindAlert(metrics.Alerts, "gc_long_pause");
        if (gc != null && gc.Threshold > 0 && metrics.Gc.PauseLatency.MaximumMilliseconds >= gc.Threshold * 5)
        {
            signals.Add("gc_long_pause:emergency");
            emergency = true;
        }

        GameServerAdminAlertDto backlog = FindAlert(metrics.Alerts, "sustained_queue_backlog");
        int nonPersistenceDepth = Math.Max(
            Math.Max(metrics.Queues.WorldInputDepth, metrics.Queues.WorldOutputDepth),
            Math.Max(
                Math.Max(metrics.Queues.NetworkSendDepth, metrics.Queues.NetworkReceiveDepth),
                metrics.Queues.LogDepth));
        if (backlog != null && backlog.Threshold > 0 && nonPersistenceDepth >= backlog.Threshold * 4)
        {
            signals.Add("sustained_queue_backlog:emergency");
            emergency = true;
        }

        GameServerAdminAlertDto database = FindAlert(metrics.Alerts, "database_queue");
        if (database != null
            && database.Threshold > 0
            && metrics.Queues.DatabaseSaveDepth >= database.Threshold * 4)
        {
            signals.Add("database_queue:emergency");
            emergency = true;
        }

        return emergency;
    }

    private bool TryAcquireLoginSlot(int limit)
    {
        long second = Math.Max(0, _timeProvider.GetTimestamp() / Math.Max(1, _timeProvider.TimestampFrequency));
        while (true)
        {
            long current = Volatile.Read(ref _loginWindow);
            long currentSecond = current >> LoginCountBits;
            long currentCount = current & LoginCountMask;
            long nextCount = currentSecond == second ? currentCount + 1 : 1;
            if (nextCount > limit)
            {
                return false;
            }

            long next = (second << LoginCountBits) | nextCount;
            if (Interlocked.CompareExchange(ref _loginWindow, next, current) == current)
            {
                return true;
            }
        }
    }

    private GameServerOverloadSnapshotDto CreateSnapshot(
        DecisionState decision,
        AppliedState applied,
        long nowTimestamp)
    {
        return new GameServerOverloadSnapshotDto
        {
            GeneratedAtUtc = _timeProvider.GetUtcNow(),
            RequestedVersion = decision.Version,
            AppliedVersion = applied.Version,
            Pending = decision.Version > applied.Version,
            RequestedLevel = (int)decision.RequestedLevel,
            RequestedState = StateKey(decision.RequestedLevel),
            AppliedLevel = (int)applied.Level,
            AppliedState = StateKey(applied.Level),
            DesiredLevel = (int)decision.DesiredLevel,
            DesiredState = StateKey(decision.DesiredLevel),
            RequestedAtUtc = decision.RequestedAtUtc,
            AppliedAtUtc = applied.AppliedAtUtc,
            AppliedAtWorldTick = applied.WorldTick,
            CandidateSinceUtc = decision.CandidateSinceUtc,
            RecoverySinceUtc = decision.RecoverySinceUtc,
            CandidateDurationSeconds = ElapsedSeconds(decision.CandidateTimestamp, nowTimestamp),
            RecoveryDurationSeconds = ElapsedSeconds(decision.RecoveryTimestamp, nowTimestamp),
            Reason = decision.Reason,
            Signals = decision.Signals,
            AppliedActions = ToActions(_options.ProfileFor(applied.Level), applied.EffectiveValues),
            Policy = CreatePolicyDto(),
            Counters = new GameServerOverloadCountersDto
            {
                TransitionsTotal = Interlocked.Read(ref _transitionsTotal),
                HumanLoginsAdmittedTotal = Interlocked.Read(ref _humanLoginsAdmitted),
                HumanLoginsThrottledTotal = Interlocked.Read(ref _humanLoginsThrottled),
                HumanLoginsProtectiveRejectedTotal = Interlocked.Read(ref _humanLoginsProtectiveRejected),
                RobotLoginDeferralsTotal = Interlocked.Read(ref _robotLoginDeferrals)
            }
        };
    }

    private GameServerOverloadPolicyDto CreatePolicyDto() => new()
    {
        LightEntrySeconds = _options.LightEntryDelay.TotalSeconds,
        HeavyEntrySeconds = _options.HeavyEntryDelay.TotalSeconds,
        ProtectiveEntrySeconds = _options.ProtectiveEntryDelay.TotalSeconds,
        RecoveryStepSeconds = _options.RecoveryStepDelay.TotalSeconds,
        Levels = Enum.GetValues<GameOverloadLevel>()
            .Select(level =>
            {
                GameOverloadRuntimeProfile profile = _options.ProfileFor(level);
                return new GameServerOverloadLevelPolicyDto
                {
                    Level = (int)level,
                    State = StateKey(level),
                    DisplayName = DisplayName(level),
                    AiBudgetPercent = profile.AiBudgetPercent,
                    AiDecisionCap = profile.AiDecisionCap,
                    MonsterSpawnCapPerTick = profile.MonsterSpawnCapPerTick,
                    MinimumBroadcastBatchBytes = profile.MinimumBroadcastBatchBytes,
                    MinimumBroadcastBatchMessages = profile.MinimumBroadcastBatchMessages,
                    AllowRobotLogin = profile.AllowRobotLogin,
                    HumanLoginRatePerSecond = profile.HumanLoginRatePerSecond,
                    RejectNewHumanLogins = profile.RejectNewHumanLogins
                };
            })
            .ToArray()
    };

    private static GameServerOverloadActionsDto ToActions(
        GameOverloadRuntimeProfile profile,
        GameServerRuntimeTuningValuesDto effective)
    {
        return new GameServerOverloadActionsDto
        {
            NonCriticalAiDecisionsPerTick = effective.NonCriticalAiDecisionsPerTick,
            BroadcastMaxBatchBytes = effective.BroadcastMaxBatchBytes,
            BroadcastMaxBatchMessages = effective.BroadcastMaxBatchMessages,
            MaxMonsterSpawnsPerTick = effective.MaxMonsterSpawnsPerTick,
            AllowRobotLogin = profile.AllowRobotLogin,
            HumanLoginRatePerSecond = profile.HumanLoginRatePerSecond,
            RejectNewHumanLogins = profile.RejectNewHumanLogins
        };
    }

    private static GameServerAdminAlertDto FindAlert(GameServerAdminAlertsDto alerts, string id) =>
        alerts.Items.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.Ordinal));

    private TimeSpan EntryDelay(GameOverloadLevel level) => level switch
    {
        GameOverloadLevel.LightDegradation => _options.LightEntryDelay,
        GameOverloadLevel.HeavyThrottling => _options.HeavyEntryDelay,
        GameOverloadLevel.ProtectiveLoginRejection => _options.ProtectiveEntryDelay,
        _ => TimeSpan.Zero
    };

    private double ElapsedSeconds(long startTimestamp, long nowTimestamp) =>
        startTimestamp == 0
            ? 0
            : Math.Max(0, _timeProvider.GetElapsedTime(startTimestamp, nowTimestamp).TotalSeconds);

    internal static string StateKey(GameOverloadLevel level) => level switch
    {
        GameOverloadLevel.LightDegradation => "LightDegradation",
        GameOverloadLevel.HeavyThrottling => "HeavyThrottling",
        GameOverloadLevel.ProtectiveLoginRejection => "ProtectiveLoginRejection",
        _ => "Normal"
    };

    internal static string DisplayName(GameOverloadLevel level) => level switch
    {
        GameOverloadLevel.LightDegradation => "轻度降级",
        GameOverloadLevel.HeavyThrottling => "重度限流",
        GameOverloadLevel.ProtectiveLoginRejection => "保护性拒绝登录",
        _ => "正常"
    };

    private static GameOverloadTransition CreateTransition(DecisionState before, DecisionState after) => new(
        true,
        after.Version,
        before.RequestedLevel,
        after.RequestedLevel,
        after.Reason,
        after.Signals);

    private void EnqueueAudit(
        string stage,
        long version,
        GameOverloadLevel before,
        GameOverloadLevel after,
        long worldTick,
        string reason,
        IReadOnlyList<string> signals,
        GameServerOverloadActionsDto appliedActions)
    {
        if (_auditLedger == null)
        {
            return;
        }

        _auditLedger.TryEnqueue(_auditLedger.CreateEvent(
            stage,
            version,
            before,
            after,
            worldTick,
            reason,
            signals,
            appliedActions));
    }

    private sealed record DecisionState(
        long Version,
        GameOverloadLevel RequestedLevel,
        GameOverloadLevel DesiredLevel,
        DateTimeOffset RequestedAtUtc,
        long CandidateTimestamp,
        DateTimeOffset? CandidateSinceUtc,
        long RecoveryTimestamp,
        DateTimeOffset? RecoverySinceUtc,
        string Reason,
        IReadOnlyList<string> Signals)
    {
        public static DecisionState Startup(DateTimeOffset now) => new(
            0,
            GameOverloadLevel.Normal,
            GameOverloadLevel.Normal,
            now,
            0,
            null,
            0,
            null,
            "启动默认状态。",
            Array.Empty<string>());
    }

    private sealed record AppliedState(
        long Version,
        GameOverloadLevel Level,
        DateTimeOffset AppliedAtUtc,
        long WorldTick,
        GameServerRuntimeTuningValuesDto EffectiveValues)
    {
        public static AppliedState Startup(DateTimeOffset now) => new(
            0,
            GameOverloadLevel.Normal,
            now,
            0,
            new GameServerRuntimeTuningValuesDto());
    }

    private readonly record struct Classification(
        GameOverloadLevel Level,
        string Reason,
        IReadOnlyList<string> Signals);
}
