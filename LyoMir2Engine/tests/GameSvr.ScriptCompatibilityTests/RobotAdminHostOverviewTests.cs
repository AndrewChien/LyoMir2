using System.Text;
using System.Text.Json;
using AdminContracts;
using Robot.GameSvrAdapter;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotAdminHostOverviewTests
{
    [Theory]
    [InlineData(null, "InProcess", true, false)]
    [InlineData("in-process", "InProcess", true, true)]
    [InlineData("protocol", "Protocol", true, true)]
    [InlineData("invalid-mode", "InProcess", false, true)]
    public void HostingModeIsReportedHonestly(string? configured, string expectedMode, bool valid, bool explicitMode)
    {
        string? previousMode = Environment.GetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName);
        string directory = CreateTemporaryDirectory();
        try
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, configured);
            var overview = GameAdminRobotHostOverviewService.Build(
                null,
                Array.Empty<GameServerAdminActiveRobotDto>(),
                0,
                DateTimeOffset.UtcNow,
                Path.Combine(directory, "missing.json"));

            Assert.Equal(expectedMode, overview.SelectedMode);
            Assert.Equal(valid, overview.IsValid);
            Assert.Equal(explicitMode, overview.IsExplicit);
            Assert.Equal(expectedMode == "InProcess", overview.InProcess.Selected);
            Assert.Equal(expectedMode == "Protocol", overview.Protocol.Selected);
            Assert.Contains(overview.Faults, fault => fault.Code == "UserEngineUnavailable" || expectedMode == "Protocol");
            if (!valid)
            {
                Assert.Contains(overview.Faults, fault => fault.Code == "InvalidHostMode");
            }
        }
        finally
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, previousMode);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void InProcessOverviewContainsRealDecisionLifecycleAndCoreMetrics()
    {
        string? previousMode = Environment.GetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName);
        string directory = CreateTemporaryDirectory();
        var engine = new UserEngine();
        try
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, "inprocess");
            var overview = GameAdminRobotHostOverviewService.Build(
                engine,
                Array.Empty<GameServerAdminActiveRobotDto>(),
                3,
                DateTimeOffset.UtcNow,
                Path.Combine(directory, "missing.json"));

            Assert.True(overview.InProcess.Selected);
            Assert.True(overview.InProcess.Available);
            Assert.Equal("Running", overview.InProcess.State);
            Assert.Equal(3, overview.InProcess.QueueCount);
            Assert.Equal("Bounded", overview.InProcess.WorldInputPipeline);
            Assert.True(overview.InProcess.DecisionBudget.Enabled);
            Assert.Equal(engine.RobotDecisionBudgetSnapshotForValidation.MaxDecisionsPerTick, overview.InProcess.DecisionBudget.MaxDecisionsPerTick);
            Assert.Equal(engine.RobotLifecycle.Snapshot().UnifiedServiceEnabled, overview.InProcess.Lifecycle.UnifiedServiceEnabled);
            Assert.Equal("Authoritative", overview.InProcess.CoreAuthority);
            Assert.False(overview.Protocol.Selected);
            Assert.Equal("Standby", overview.Protocol.State);
            Assert.DoesNotContain(overview.Faults, fault => fault.Code == "TelemetryMissing");
        }
        finally
        {
            engine.RobotLifecycle.Dispose();
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, previousMode);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void ProtocolOverviewReportsActualBudgetHeartbeatCountersAndFailure()
    {
        string? previousMode = Environment.GetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName);
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "status.json");
        DateTimeOffset now = DateTimeOffset.UtcNow;
        try
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, "protocol");
            WriteTelemetry(path, new ProtocolRobotTelemetryDocument
            {
                ProcessId = 9988,
                State = "Faulted",
                WorkloadKind = "Combat",
                StartedAtUtc = now.AddMinutes(-2),
                HeartbeatAtUtc = now.AddSeconds(-1),
                FinishedAtUtc = now.AddSeconds(-1),
                Endpoint = "10.0.0.8:7000",
                RequestedCount = 1000,
                MaxConnections = 1200,
                LoginRatePerSecond = 80,
                ActionRatePerSecond = 240,
                QueueCapacity = 2048,
                ShutdownGraceSeconds = 20,
                ConnectedCount = 990,
                CompletedCount = 989,
                FailedCount = 1,
                CommandCount = 123456,
                ElapsedMilliseconds = 119000,
                GracefulShutdownCompleted = true,
                PeakLoginQueueDepth = 90,
                PeakActionQueueDepth = 180,
                ThrottledLoginCount = 12,
                ThrottledActionCount = 34,
                LastError = "登录失败"
            });

            var overview = GameAdminRobotHostOverviewService.Build(
                null,
                Array.Empty<GameServerAdminActiveRobotDto>(),
                0,
                now,
                path);

            Assert.Equal("Protocol", overview.SelectedMode);
            Assert.True(overview.Protocol.Selected);
            Assert.True(overview.Protocol.TelemetryAvailable);
            Assert.False(overview.Protocol.IsStale);
            Assert.Equal("Faulted", overview.Protocol.State);
            Assert.Equal(9988, overview.Protocol.ProcessId);
            Assert.Equal(1200, overview.Protocol.MaxConnections);
            Assert.Equal(80, overview.Protocol.LoginRatePerSecond);
            Assert.Equal(240, overview.Protocol.ActionRatePerSecond);
            Assert.Equal(2048, overview.Protocol.QueueCapacity);
            Assert.Equal(123456, overview.Protocol.CommandCount);
            Assert.Equal(12, overview.Protocol.ThrottledLoginCount);
            Assert.Equal(34, overview.Protocol.ThrottledActionCount);
            Assert.Contains(overview.Faults, fault => fault.Code == "HostNotRunning");
            Assert.Contains(overview.Faults, fault => fault.Code == "SessionFailures" && fault.Message.Contains("登录失败", StringComparison.Ordinal));
        }
        finally
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, previousMode);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RunningProtocolHeartbeatCanBeFreshStaleMissingOrInvalid()
    {
        string? previousMode = Environment.GetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName);
        string directory = CreateTemporaryDirectory();
        string path = Path.Combine(directory, "status.json");
        DateTimeOffset now = DateTimeOffset.UtcNow;
        try
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, "protocol");
            WriteTelemetry(path, new ProtocolRobotTelemetryDocument
            {
                ProcessId = 7,
                State = "Running",
                StartedAtUtc = now.AddMinutes(-1),
                HeartbeatAtUtc = now.AddSeconds(-2),
                RequestedCount = 10,
                MaxConnections = 20
            });
            GameServerAdminRobotHostOverviewDto fresh = GameAdminRobotHostOverviewService.Build(null, [], 0, now, path);
            Assert.Equal("Running", fresh.Protocol.State);
            Assert.False(fresh.Protocol.IsStale);

            GameServerAdminRobotHostOverviewDto stale = GameAdminRobotHostOverviewService.Build(null, [], 0, now.AddSeconds(20), path);
            Assert.Equal("Stale", stale.Protocol.State);
            Assert.True(stale.Protocol.IsStale);
            Assert.Contains(stale.Faults, fault => fault.Code == "HeartbeatStale");

            File.Delete(path);
            GameServerAdminRobotHostOverviewDto missing = GameAdminRobotHostOverviewService.Build(null, [], 0, now, path);
            Assert.False(missing.Protocol.TelemetryAvailable);
            Assert.Contains(missing.Faults, fault => fault.Code == "TelemetryMissing");

            File.WriteAllText(path, "{broken", new UTF8Encoding(false));
            GameServerAdminRobotHostOverviewDto invalid = GameAdminRobotHostOverviewService.Build(null, [], 0, now, path);
            Assert.False(invalid.Protocol.TelemetryAvailable);
            Assert.Contains(invalid.Faults, fault => fault.Code == "TelemetryInvalid");
        }
        finally
        {
            Environment.SetEnvironmentVariable(RobotHostingPolicy.EnvironmentVariableName, previousMode);
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void AdminDtoRemainsBackwardCompatibleAndPageShowsBothHostLanes()
    {
        GameServerAdminRobotListDto legacy = JsonSerializer.Deserialize<GameServerAdminRobotListDto>("{\"queueCount\":2,\"activeCount\":3}", new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        Assert.Equal(2, legacy.QueueCount);
        Assert.Equal(3, legacy.ActiveCount);
        Assert.NotNull(legacy.HostOverview);

        string root = FindRepositoryRoot();
        string page = File.ReadAllText(Path.Combine(root, "src", "AdminWeb", "Components", "Pages", "Robots.razor"));
        string panel = File.ReadAllText(Path.Combine(root, "src", "AdminWeb", "Components", "RobotHostOverviewPanel.razor"));
        Assert.Contains("RobotHostOverviewPanel", page, StringComparison.Ordinal);
        Assert.Contains("进程内 GameSvr", panel, StringComparison.Ordinal);
        Assert.Contains("协议 RobotSvr", panel, StringComparison.Ordinal);
        Assert.Contains("实时预算", panel, StringComparison.Ordinal);
        Assert.Contains("当前故障", panel, StringComparison.Ordinal);
        Assert.Contains("HeartbeatAtUtc", panel, StringComparison.Ordinal);
    }

    private static void WriteTelemetry(string path, ProtocolRobotTelemetryDocument document)
    {
        byte[] payload = JsonSerializer.SerializeToUtf8Bytes(document, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        File.WriteAllBytes(path, payload);
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "lyomir2-admin-robot-host-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? current = new(AppContext.BaseDirectory);
        while (current is not null)
        {
            if (File.Exists(Path.Combine(current.FullName, "LyoMir2.sln")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("未找到仓库根目录。");
    }
}
