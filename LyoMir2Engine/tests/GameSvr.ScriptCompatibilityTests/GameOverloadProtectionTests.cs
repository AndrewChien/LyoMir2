using AdminContracts;
using GameSvr;
using GameSvr.Runtime;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameOverloadProtectionTests
{
    [Fact]
    public void FourLevelPolicyEntersWithDelayThrottlesAdmissionsAndRecoversOneStepAtATime()
    {
        var timeProvider = new ManualTimeProvider();
        var options = new GameOverloadOptions
        {
            LightEntryDelay = TimeSpan.FromSeconds(2),
            HeavyEntryDelay = TimeSpan.FromSeconds(2),
            ProtectiveEntryDelay = TimeSpan.FromSeconds(2),
            RecoveryStepDelay = TimeSpan.FromSeconds(3),
            HeavyProfile = new GameOverloadRuntimeProfile(
                GameOverloadLevel.HeavyThrottling,
                25,
                32,
                32,
                128 * 1024,
                512,
                false,
                2,
                false)
        };
        var protection = new GameOverloadProtection(options, timeProvider);
        var manual = new GameRuntimeTuningValues(256, 64 * 1024, 256, 0);

        Assert.Equal("Normal", protection.GetSnapshot().RequestedState);

        GameServerAdminMetricsSnapshotDto warning = Metrics(
            Alert("tick_latency_p99", "Warning", active: true));
        Assert.False(protection.Evaluate(warning).Changed);
        Assert.Equal("LightDegradation", protection.GetSnapshot().DesiredState);
        timeProvider.Advance(TimeSpan.FromSeconds(2));
        GameOverloadTransition light = protection.Evaluate(warning);
        Assert.True(light.Changed);
        Assert.Equal(GameOverloadLevel.LightDegradation, light.After);
        Assert.True(protection.GetSnapshot().Pending);

        GameServerRuntimeTuningValuesDto? effective = null;
        Assert.True(protection.TryApplyPending(
            101,
            profile => effective = GameOverloadProtection.ComputeEffectiveValues(manual, profile),
            out GameServerOverloadSnapshotDto lightApplied));
        Assert.NotNull(effective);
        Assert.Equal(128, effective!.NonCriticalAiDecisionsPerTick);
        Assert.Equal(128, effective.MaxMonsterSpawnsPerTick);
        Assert.Equal(101, lightApplied.AppliedAtWorldTick);
        Assert.False(lightApplied.Pending);

        GameServerAdminMetricsSnapshotDto critical = Metrics(
            Alert("tick_latency_p999", "Critical", active: true));
        Assert.False(protection.Evaluate(critical).Changed);
        timeProvider.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(GameOverloadLevel.HeavyThrottling, protection.Evaluate(critical).After);
        Assert.False(protection.AllowRobotLogin);

        Assert.True(protection.TryAdmitHumanLogin().Accepted);
        Assert.True(protection.TryAdmitHumanLogin().Accepted);
        GameOverloadLoginDecision throttled = protection.TryAdmitHumanLogin();
        Assert.False(throttled.Accepted);
        Assert.Equal(GameOverloadLevel.HeavyThrottling, throttled.Level);
        timeProvider.Advance(TimeSpan.FromSeconds(1));
        Assert.True(protection.TryAdmitHumanLogin().Accepted);

        GameServerAdminMetricsSnapshotDto multipleCritical = Metrics(
            Alert("tick_latency_p999", "Critical", active: true),
            Alert("database_queue", "Critical", active: true));
        Assert.False(protection.Evaluate(multipleCritical).Changed);
        timeProvider.Advance(TimeSpan.FromSeconds(2));
        Assert.Equal(
            GameOverloadLevel.ProtectiveLoginRejection,
            protection.Evaluate(multipleCritical).After);
        GameOverloadLoginDecision rejected = protection.TryAdmitHumanLogin();
        Assert.False(rejected.Accepted);
        Assert.Equal(GameOverloadLevel.ProtectiveLoginRejection, rejected.Level);

        GameServerAdminMetricsSnapshotDto normal = Metrics();
        for (int expectedLevel = 2; expectedLevel >= 0; expectedLevel--)
        {
            Assert.False(protection.Evaluate(normal).Changed);
            timeProvider.Advance(TimeSpan.FromSeconds(3));
            GameOverloadTransition recovered = protection.Evaluate(normal);
            Assert.True(recovered.Changed);
            Assert.Equal(expectedLevel, (int)recovered.After);
        }

        GameServerOverloadSnapshotDto restored = protection.GetSnapshot();
        Assert.Equal("Normal", restored.RequestedState);
        Assert.Equal(6, restored.Counters.TransitionsTotal);
        Assert.Equal(3, restored.Counters.HumanLoginsAdmittedTotal);
        Assert.Equal(1, restored.Counters.HumanLoginsThrottledTotal);
        Assert.Equal(1, restored.Counters.HumanLoginsProtectiveRejectedTotal);
    }

    [Fact]
    public void LoneTickLatencyEmergencyStopsAtHeavyThrottlingAndKeepsHumanLoginAvailable()
    {
        var protection = new GameOverloadProtection(
            new GameOverloadOptions
            {
                HeavyEntryDelay = TimeSpan.Zero,
                ProtectiveEntryDelay = TimeSpan.Zero
            },
            new ManualTimeProvider());
        GameServerAdminMetricsSnapshotDto metrics = Metrics(
            Alert("tick_latency_p999", "Critical", active: true)) with
        {
            Tick = new GameServerAdminTickMetricsDto
            {
                Latency = new GameServerAdminLatencyWindowDto
                {
                    P999Milliseconds = 3
                }
            }
        };

        GameOverloadTransition transition = protection.Evaluate(metrics);
        GameServerOverloadSnapshotDto snapshot = protection.GetSnapshot();

        Assert.True(transition.Changed);
        Assert.Equal(GameOverloadLevel.HeavyThrottling, transition.After);
        Assert.Equal("HeavyThrottling", snapshot.RequestedState);
        Assert.Contains("tick_latency_p999:emergency", snapshot.Signals);
        Assert.True(protection.TryAdmitHumanLogin().Accepted);
    }

    [Fact]
    public void DatabaseQueueEmergencyStillEntersProtectiveLoginRejection()
    {
        var protection = new GameOverloadProtection(
            new GameOverloadOptions
            {
                HeavyEntryDelay = TimeSpan.Zero,
                ProtectiveEntryDelay = TimeSpan.Zero
            },
            new ManualTimeProvider());
        GameServerAdminMetricsSnapshotDto metrics = Metrics(
            Alert("database_queue", "Critical", active: true)) with
        {
            Queues = new GameServerAdminQueueMetricsDto
            {
                DatabaseSaveDepth = 4
            }
        };

        GameOverloadTransition transition = protection.Evaluate(metrics);

        Assert.True(transition.Changed);
        Assert.Equal(GameOverloadLevel.ProtectiveLoginRejection, transition.After);
        Assert.Contains("database_queue:emergency", transition.Signals);
        Assert.False(protection.TryAdmitHumanLogin().Accepted);
    }

    [Fact]
    public void EffectiveOverlayNeverRaisesAiOrSpawnsAndRestoresManualBaselineAtNormal()
    {
        var options = new GameOverloadOptions();
        var manual = new GameRuntimeTuningValues(80, 32 * 1024, 64, 20);

        GameServerRuntimeTuningValuesDto light = GameOverloadProtection.ComputeEffectiveValues(
            manual,
            options.LightProfile);
        Assert.Equal(40, light.NonCriticalAiDecisionsPerTick);
        Assert.Equal(20, light.MaxMonsterSpawnsPerTick);
        Assert.Equal(64 * 1024, light.BroadcastMaxBatchBytes);
        Assert.Equal(256, light.BroadcastMaxBatchMessages);

        GameServerRuntimeTuningValuesDto heavy = GameOverloadProtection.ComputeEffectiveValues(
            manual,
            options.HeavyProfile);
        Assert.Equal(20, heavy.NonCriticalAiDecisionsPerTick);
        Assert.Equal(20, heavy.MaxMonsterSpawnsPerTick);
        Assert.Equal(128 * 1024, heavy.BroadcastMaxBatchBytes);
        Assert.Equal(512, heavy.BroadcastMaxBatchMessages);

        GameServerRuntimeTuningValuesDto protective = GameOverloadProtection.ComputeEffectiveValues(
            manual,
            options.ProtectiveProfile);
        Assert.Equal(1, protective.NonCriticalAiDecisionsPerTick);
        Assert.Equal(8, protective.MaxMonsterSpawnsPerTick);

        GameServerRuntimeTuningValuesDto normal = GameOverloadProtection.ComputeEffectiveValues(
            manual,
            GameOverloadRuntimeProfile.Normal);
        Assert.Equal(manual.ToDto(), normal);
    }

    [Fact]
    public void UserEngineRecomputesEffectiveValuesAtWorldBoundaryAndRestoresManualValues()
    {
        var timeProvider = new ManualTimeProvider();
        var options = new GameOverloadOptions
        {
            LightEntryDelay = TimeSpan.Zero,
            RecoveryStepDelay = TimeSpan.FromSeconds(1)
        };
        var protection = new GameOverloadProtection(options, timeProvider);
        var engine = new UserEngine(protection);
        try
        {
            var baselineRequest = new GameServerRuntimeTuningUpdateRequestDto
            {
                ExpectedVersion = engine.GetRuntimeTuningSnapshot().RequestedVersion,
                Values = new GameServerRuntimeTuningValuesDto
                {
                    NonCriticalAiDecisionsPerTick = 256,
                    BroadcastMaxBatchBytes = 64 * 1024,
                    BroadcastMaxBatchMessages = 256,
                    MaxMonsterSpawnsPerTick = 0
                },
                Actor = "test",
                Reason = "deterministic baseline"
            };
            GameServerRuntimeTuningUpdateResultDto baseline = engine.RequestRuntimeTuningUpdate(baselineRequest);
            if (baseline.Accepted)
            {
                engine.ApplyPendingRuntimeTuningForValidation(200);
            }

            GameServerAdminMetricsSnapshotDto warning = Metrics(
                Alert("tick_latency_p99", "Warning", active: true));
            Assert.True(protection.Evaluate(warning).Changed);
            engine.ApplyPendingOverloadProtectionForValidation(201);

            GameServerOverloadSnapshotDto light = protection.GetSnapshot();
            Assert.Equal("LightDegradation", light.AppliedState);
            Assert.Equal(128, light.AppliedActions.NonCriticalAiDecisionsPerTick);
            Assert.Equal(128, light.AppliedActions.MaxMonsterSpawnsPerTick);

            var manualRequest = new GameServerRuntimeTuningUpdateRequestDto
            {
                ExpectedVersion = engine.GetRuntimeTuningSnapshot().RequestedVersion,
                Values = new GameServerRuntimeTuningValuesDto
                {
                    NonCriticalAiDecisionsPerTick = 80,
                    BroadcastMaxBatchBytes = 32 * 1024,
                    BroadcastMaxBatchMessages = 64,
                    MaxMonsterSpawnsPerTick = 20
                },
                Actor = "test",
                Reason = "manual baseline during overload"
            };
            Assert.True(engine.RequestRuntimeTuningUpdate(manualRequest).Accepted);
            engine.ApplyPendingRuntimeTuningForValidation(202);

            GameServerOverloadSnapshotDto recomputed = protection.GetSnapshot();
            Assert.Equal(40, recomputed.AppliedActions.NonCriticalAiDecisionsPerTick);
            Assert.Equal(20, recomputed.AppliedActions.MaxMonsterSpawnsPerTick);
            Assert.Equal(64 * 1024, recomputed.AppliedActions.BroadcastMaxBatchBytes);

            GameServerAdminMetricsSnapshotDto normal = Metrics();
            Assert.False(protection.Evaluate(normal).Changed);
            timeProvider.Advance(TimeSpan.FromSeconds(1));
            Assert.True(protection.Evaluate(normal).Changed);
            engine.ApplyPendingOverloadProtectionForValidation(203);

            GameServerOverloadSnapshotDto restored = protection.GetSnapshot();
            Assert.Equal("Normal", restored.AppliedState);
            Assert.Equal(80, restored.AppliedActions.NonCriticalAiDecisionsPerTick);
            Assert.Equal(20, restored.AppliedActions.MaxMonsterSpawnsPerTick);
            Assert.Equal(32 * 1024, restored.AppliedActions.BroadcastMaxBatchBytes);
            Assert.Equal(64, restored.AppliedActions.BroadcastMaxBatchMessages);
        }
        finally
        {
            engine.Stop();
        }
    }

    [Fact]
    public void ProductionIntegrationKeepsMonitorWorldAndGateOwnershipBoundaries()
    {
        string root = FindRepositoryRoot();
        string monitor = Read(root, "GameSvr", "GameAdminMetricsMonitorService.cs");
        string world = Read(root, "GameSvr", "UsrSystem", "UsrEngn.cs");
        string runtime = Read(root, "GameSvr", "UsrSystem", "UserEngineOverloadProtection.cs");
        string gate = Read(root, "GameSvr", "GameGate", "GateService.cs");

        Assert.Contains("_overloadProtection.Evaluate(snapshot)", monitor, StringComparison.Ordinal);
        Assert.Contains("ApplyPendingOverloadProtection(worldTick)", world, StringComparison.Ordinal);
        Assert.Contains("_overloadProtection.AllowRobotLogin", world, StringComparison.Ordinal);
        Assert.Contains("TryApplyPending(worldTick", runtime, StringComparison.Ordinal);
        Assert.Contains("TryAdmitHumanLogin()", gate, StringComparison.Ordinal);
        Assert.Contains("SendOutConnectMsg", gate, StringComparison.Ordinal);
        Assert.Contains("SendHumanLogOutMsg", gate, StringComparison.Ordinal);
    }

    private static GameServerAdminMetricsSnapshotDto Metrics(params GameServerAdminAlertDto[] alerts) => new()
    {
        Alerts = new GameServerAdminAlertsDto
        {
            ActiveCount = alerts.Count(item => item.IsActive),
            PendingCount = alerts.Count(item => item.State == "Pending"),
            Items = alerts
        }
    };

    private static GameServerAdminAlertDto Alert(string id, string severity, bool active) => new()
    {
        Id = id,
        Severity = severity,
        State = active ? "Firing" : "Normal",
        IsActive = active,
        ObservedValue = 1,
        Threshold = 1,
        ObservedSampleCount = 1,
        RequiredSampleCount = 1
    };

    private static string Read(string root, params string[] path) =>
        File.ReadAllText(Path.Combine(new[] { root }.Concat(path).ToArray()), System.Text.Encoding.UTF8);

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln。");
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 7, 14, 0, 0, 0, TimeSpan.Zero);
        private long _timestamp = 1;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan duration)
        {
            _utcNow += duration;
            _timestamp += duration.Ticks;
        }
    }
}
