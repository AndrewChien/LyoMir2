using System.Text.Json;
using AdminContracts;
using GameSvr.Scripting;
using Robot.GameSvrAdapter;

namespace GameSvr;

internal readonly record struct GameAdminRobotHostActiveSummary(
    int ActiveCount,
    int ConfigLoadFailed,
    int ConfigWarnings,
    string ConfigFailureSample);

internal static class GameAdminRobotHostOverviewService
{
    private const int MaximumTelemetryBytes = 1024 * 1024;
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    internal static GameServerAdminRobotHostOverviewDto Build(
        UserEngine engine,
        IReadOnlyList<GameServerAdminActiveRobotDto> active,
        int queueCount,
        DateTimeOffset? nowUtc = null,
        string telemetryPath = null)
    {
        int configLoadFailed = active.Count(static robot => !robot.AiConfigLoaded);
        int configWarnings = active.Sum(static robot => robot.AiConfigWarningCount);
        string configFailureSample = active.FirstOrDefault(static robot => !robot.AiConfigLoaded)?.AiConfigLoadMessage
            ?? string.Empty;
        return Build(
            engine,
            new GameAdminRobotHostActiveSummary(
                active.Count,
                configLoadFailed,
                configWarnings,
                configFailureSample),
            queueCount,
            nowUtc,
            telemetryPath);
    }

    internal static GameServerAdminRobotHostOverviewDto Build(
        UserEngine engine,
        GameAdminRobotHostActiveSummary active,
        int queueCount,
        DateTimeOffset? nowUtc = null,
        string telemetryPath = null)
    {
        DateTimeOffset now = nowUtc ?? DateTimeOffset.UtcNow;
        RobotHostSelection selection = RobotHostingPolicy.FromEnvironment();
        var faults = new List<GameServerAdminRobotFaultDto>();
        if (!selection.IsValid)
        {
            faults.Add(Fault(
                "HostingPolicy",
                "InvalidHostMode",
                "Error",
                $"环境变量 {RobotHostingPolicy.EnvironmentVariableName} 的值“{selection.ConfiguredValue}”无效，已安全回退到进程内模式。"));
        }

        GameServerAdminInProcessRobotStatusDto inProcess = BuildInProcess(
            engine,
            active,
            queueCount,
            selection.UsesInProcessAdapter,
            faults);
        GameServerAdminProtocolRobotStatusDto protocol = BuildProtocol(
            selection.UsesProtocolAdapter,
            now,
            telemetryPath,
            faults);

        return new GameServerAdminRobotHostOverviewDto
        {
            GeneratedAtUtc = now,
            SelectedMode = selection.Mode.ToString(),
            ConfiguredValue = selection.ConfiguredValue ?? string.Empty,
            IsExplicit = selection.IsExplicit,
            IsValid = selection.IsValid,
            InProcess = inProcess,
            Protocol = protocol,
            Faults = faults
        };
    }

    private static GameServerAdminInProcessRobotStatusDto BuildInProcess(
        UserEngine engine,
        GameAdminRobotHostActiveSummary active,
        int queueCount,
        bool selected,
        List<GameServerAdminRobotFaultDto> faults)
    {
        if (engine is null)
        {
            if (selected)
            {
                faults.Add(Fault("InProcess", "UserEngineUnavailable", "Error", "GameSvr UserEngine 尚未就绪，无法采集进程内机器人状态与预算。"));
            }

            return new GameServerAdminInProcessRobotStatusDto
            {
                Selected = selected,
                Available = false,
                State = selected ? "Unavailable" : "Standby",
                ActiveCount = active.ActiveCount,
                QueueCount = queueCount
            };
        }

        RobotDecisionBudgetSnapshot budget = engine.RobotDecisionBudgetSnapshotForValidation;
        RobotLifecycleSnapshot lifecycle = engine.RobotLifecycle.Snapshot();
        RobotCoreAuthorityMetricSnapshot core = RobotPlayObject.GetSharedRobotCoreMetrics();
        string state = selected ? "Running" : active.ActiveCount > 0 || queueCount > 0 ? "Draining" : "Standby";

        if (active.ConfigLoadFailed > 0)
        {
            faults.Add(Fault(
                "InProcess",
                "AiConfigLoadFailed",
                "Error",
                $"{active.ConfigLoadFailed} 个活动假人未成功加载 AI 配置。{active.ConfigFailureSample}"));
        }

        if (active.ConfigWarnings > 0)
        {
            faults.Add(Fault("InProcess", "AiConfigWarnings", "Warning", $"活动假人共有 {active.ConfigWarnings} 条 AI 配置警告。"));
        }

        if (lifecycle.HotReload.LastReloadFailed > 0)
        {
            faults.Add(Fault(
                "InProcess",
                "HotReloadFailed",
                "Error",
                $"最近一次配置热重载失败 {lifecycle.HotReload.LastReloadFailed} 项，变更路径：{lifecycle.HotReload.LastChangedPath}"));
        }

        if (core.CommandsRejected > 0)
        {
            faults.Add(Fault("InProcess", "CoreCommandRejected", "Warning", $"共享 Robot.Core 权威命令累计被有界世界输入队列拒绝 {core.CommandsRejected} 次。"));
        }

        if (budget.TotalScheduleRejected > 0)
        {
            faults.Add(Fault("InProcess", "DecisionScheduleRejected", "Warning", $"假人决策累计被有界世界输入队列拒绝 {budget.TotalScheduleRejected} 次。"));
        }

        return new GameServerAdminInProcessRobotStatusDto
        {
            Selected = selected,
            Available = true,
            State = state,
            ActiveCount = active.ActiveCount,
            QueueCount = queueCount,
            WorldInputPipeline = "Bounded",
            CoreAuthority = "Authoritative",
            CoreDecisions = core.Decisions,
            CoreCommandsAccepted = core.CommandsAccepted,
            CoreCommandsRejected = core.CommandsRejected,
            DecisionBudget = new GameServerAdminRobotDecisionBudgetDto
            {
                Enabled = true,
                WorldTick = budget.WorldTick,
                MaxDecisionsPerTick = budget.MaxDecisionsPerTick,
                ScheduledThisTick = budget.ScheduledThisTick,
                RemainingThisTick = budget.RemainingThisTick,
                LifecycleScheduledThisTick = budget.LifecycleScheduledThisTick,
                FastScheduledThisTick = budget.FastScheduledThisTick,
                NormalScheduledThisTick = budget.NormalScheduledThisTick,
                SlowScheduledThisTick = budget.SlowScheduledThisTick,
                TotalScheduled = budget.TotalScheduled,
                TotalBudgetDeferred = budget.TotalBudgetDeferred,
                TotalCadenceDeferred = budget.TotalCadenceDeferred,
                TotalScheduleRejected = budget.TotalScheduleRejected
            },
            Lifecycle = new GameServerAdminRobotLifecycleDto
            {
                UnifiedServiceEnabled = lifecycle.UnifiedServiceEnabled,
                RuntimeStateDirty = lifecycle.RuntimeStateDirty,
                LastRuntimeSaveTick = lifecycle.LastRuntimeSaveTick,
                QueueOperations = lifecycle.QueueOperations,
                RuntimeRestoreOperations = lifecycle.RuntimeRestoreOperations,
                RuntimeSaveOperations = lifecycle.RuntimeSaveOperations,
                CharacterLoadOperations = lifecycle.CharacterLoadOperations,
                HotReloadRunning = lifecycle.HotReload.Running,
                WatchedFileCount = lifecycle.HotReload.WatchedFileCount,
                WatchedDirectoryCount = lifecycle.HotReload.WatchedDirectoryCount,
                ReloadCount = lifecycle.HotReload.ReloadCount,
                LastReloadSucceeded = lifecycle.HotReload.LastReloadSucceeded,
                LastReloadFailed = lifecycle.HotReload.LastReloadFailed,
                LastChangedPath = lifecycle.HotReload.LastChangedPath
            }
        };
    }

    private static GameServerAdminProtocolRobotStatusDto BuildProtocol(
        bool selected,
        DateTimeOffset now,
        string telemetryPath,
        List<GameServerAdminRobotFaultDto> faults)
    {
        string path;
        try
        {
            path = ProtocolRobotTelemetryContract.ResolveStatusFilePath(telemetryPath);
        }
        catch (Exception exception)
        {
            faults.Add(Fault("Protocol", "TelemetryPathInvalid", "Error", $"协议机器人遥测路径无效：{exception.Message}"));
            return new GameServerAdminProtocolRobotStatusDto
            {
                Selected = selected,
                State = selected ? "Unavailable" : "Standby"
            };
        }

        if (!File.Exists(path))
        {
            if (selected)
            {
                faults.Add(Fault("Protocol", "TelemetryMissing", "Error", $"协议模式已选中，但尚未发现 RobotSvr 遥测文件：{path}"));
            }

            return new GameServerAdminProtocolRobotStatusDto
            {
                Selected = selected,
                State = selected ? "Unavailable" : "Standby",
                StatusFilePath = path
            };
        }

        ProtocolRobotTelemetryDocument telemetry;
        try
        {
            byte[] payload = File.ReadAllBytes(path);
            if (payload.Length == 0 || payload.Length > MaximumTelemetryBytes)
            {
                throw new InvalidDataException($"遥测文件大小 {payload.Length} 字节不在允许范围内。" );
            }

            telemetry = JsonSerializer.Deserialize<ProtocolRobotTelemetryDocument>(payload, JsonOptions)
                ?? throw new InvalidDataException("遥测 JSON 为空。" );
            if (telemetry.SchemaVersion != ProtocolRobotTelemetryDocument.CurrentSchemaVersion)
            {
                throw new InvalidDataException($"不支持遥测架构版本 {telemetry.SchemaVersion}。" );
            }
        }
        catch (Exception exception)
        {
            faults.Add(Fault("Protocol", "TelemetryInvalid", selected ? "Error" : "Warning", $"无法读取 RobotSvr 遥测：{exception.Message}"));
            return new GameServerAdminProtocolRobotStatusDto
            {
                Selected = selected,
                State = selected ? "Unavailable" : "Standby",
                StatusFilePath = path
            };
        }

        bool stale = string.Equals(telemetry.State, "Running", StringComparison.OrdinalIgnoreCase)
            && now - telemetry.HeartbeatAtUtc > ProtocolRobotTelemetryContract.ResolveStaleAfter();
        string state = stale ? "Stale" : telemetry.State;
        if (stale)
        {
            faults.Add(Fault(
                "Protocol",
                "HeartbeatStale",
                "Error",
                $"RobotSvr 心跳已过期，最后心跳：{telemetry.HeartbeatAtUtc:O}。",
                telemetry.HeartbeatAtUtc));
        }
        else if (selected && !string.Equals(telemetry.State, "Running", StringComparison.OrdinalIgnoreCase))
        {
            faults.Add(Fault(
                "Protocol",
                "HostNotRunning",
                telemetry.State == "Faulted" ? "Error" : "Warning",
                $"协议模式已选中，但 RobotSvr 当前状态为 {telemetry.State}。",
                telemetry.FinishedAtUtc ?? telemetry.HeartbeatAtUtc));
        }

        if (telemetry.FailedCount > 0 || !string.IsNullOrWhiteSpace(telemetry.LastError))
        {
            faults.Add(Fault(
                "Protocol",
                "SessionFailures",
                "Error",
                $"协议机器人失败 {telemetry.FailedCount} 个；最近错误：{telemetry.LastError}",
                telemetry.FinishedAtUtc ?? telemetry.HeartbeatAtUtc));
        }

        return new GameServerAdminProtocolRobotStatusDto
        {
            Selected = selected,
            TelemetryAvailable = true,
            IsStale = stale,
            State = state,
            StatusFilePath = path,
            ProcessId = telemetry.ProcessId,
            WorkloadKind = telemetry.WorkloadKind,
            StartedAtUtc = telemetry.StartedAtUtc,
            HeartbeatAtUtc = telemetry.HeartbeatAtUtc,
            FinishedAtUtc = telemetry.FinishedAtUtc,
            Endpoint = telemetry.Endpoint,
            RequestedCount = telemetry.RequestedCount,
            MaxConnections = telemetry.MaxConnections,
            LoginRatePerSecond = telemetry.LoginRatePerSecond,
            ActionRatePerSecond = telemetry.ActionRatePerSecond,
            QueueCapacity = telemetry.QueueCapacity,
            ShutdownGraceSeconds = telemetry.ShutdownGraceSeconds,
            ConnectedCount = telemetry.ConnectedCount,
            CompletedCount = telemetry.CompletedCount,
            FailedCount = telemetry.FailedCount,
            CanceledBeforeConnectCount = telemetry.CanceledBeforeConnectCount,
            CommandCount = telemetry.CommandCount,
            ElapsedMilliseconds = telemetry.ElapsedMilliseconds,
            GracefulShutdownCompleted = telemetry.GracefulShutdownCompleted,
            PeakLoginQueueDepth = telemetry.PeakLoginQueueDepth,
            PeakActionQueueDepth = telemetry.PeakActionQueueDepth,
            ThrottledLoginCount = telemetry.ThrottledLoginCount,
            ThrottledActionCount = telemetry.ThrottledActionCount
        };
    }

    private static GameServerAdminRobotFaultDto Fault(
        string source,
        string code,
        string severity,
        string message,
        DateTimeOffset? occurredAtUtc = null)
    {
        return new GameServerAdminRobotFaultDto
        {
            Source = source,
            Code = code,
            Severity = severity,
            Message = message,
            OccurredAtUtc = occurredAtUtc
        };
    }
}
