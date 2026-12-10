using RobotSvr.Host;

namespace Robot.Core.Tests;

public sealed class M8RobotSvrAcceptanceTests
{
    [Fact]
    public void RobotSvrRunsEveryWorkloadThroughARealHostedService()
    {
        string application = Read("src", "RobotSvr", "Host", "RobotSvrApplication.cs");
        string hosted = Read("src", "RobotSvr", "Host", "RobotSvrHostedService.cs");

        Assert.Contains("AddHostedService<RobotSvrHostedService>", application, StringComparison.Ordinal);
        Assert.Contains("host.RunAsync", application, StringComparison.Ordinal);
        Assert.Contains("RunLiveProtocolWorkloadAsync", application, StringComparison.Ordinal);
        Assert.Contains("RobotReplayRunner", application, StringComparison.Ordinal);
        Assert.Contains("RobotSvrApplication.ExecuteWorkloadAsync", hosted, StringComparison.Ordinal);
        Assert.Contains("StopApplication()", hosted, StringComparison.Ordinal);
        Assert.Contains("private int _exitCode = 1", hosted, StringComparison.Ordinal);
    }

    [Fact]
    public void LiveSessionsUseSharedRuntimePerceptionAndProtocolAdapter()
    {
        string session = Read("src", "RobotSvr", "Host", "ProtocolRobotSession.cs");
        string perception = Read("src", "RobotSvr", "Host", "ProtocolRobotPerceptionState.cs");
        string adapter = Read("src", "Robot.ProtocolAdapter", "ProtocolRobotDecisionAdapter.cs");

        Assert.Contains("new RobotRuntime(configuration)", session, StringComparison.Ordinal);
        Assert.Contains("new ProtocolRobotPerceptionState", session, StringComparison.Ordinal);
        Assert.Contains("new ProtocolRobotDecisionAdapter(runtime)", session, StringComparison.Ordinal);
        Assert.Contains("RobotDecisionPipeline.Decide", adapter, StringComparison.Ordinal);
        Assert.Contains("RobotMapCapabilities.None", perception, StringComparison.Ordinal);
        Assert.Contains("MaximumVisibleActors", perception, StringComparison.Ordinal);
        Assert.DoesNotContain("PathFind", perception, StringComparison.Ordinal);
        Assert.DoesNotContain("Damage", perception, StringComparison.Ordinal);
    }

    [Fact]
    public void FleetUsesSharedBoundedSchedulingAdmissionAndRateGates()
    {
        string scheduler = Read("src", "RobotSvr", "Host", "ProtocolRobotFleetScheduler.cs");
        string admission = Read("src", "RobotSvr", "Host", "ProtocolRobotLoginAdmission.cs");
        string options = Read("src", "RobotSvr", "Host", "ProtocolRobotFleetOptions.cs");
        string resilient = Read("src", "RobotSvr", "Host", "ResilientProtocolRobotSession.cs");

        Assert.Contains("new PeriodicTimer", scheduler, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<DecisionWorkItem>", scheduler, StringComparison.Ordinal);
        Assert.Contains("SingleReader = true", scheduler, StringComparison.Ordinal);
        Assert.Contains("Channel.CreateBounded<LoginRequest>", admission, StringComparison.Ordinal);
        Assert.Contains("ProtocolRobotRateGate", scheduler, StringComparison.Ordinal);
        Assert.Contains("ProtocolRobotRateGate", admission, StringComparison.Ordinal);
        Assert.Contains("MaximumConnections = 10000", options, StringComparison.Ordinal);
        Assert.Contains("MaximumQueueCapacity = 100000", options, StringComparison.Ordinal);
        Assert.Contains("ReconnectMaxAttempts", resilient, StringComparison.Ordinal);
    }

    [Fact]
    public void WorkloadKindsSeparateCompatibilityLoadAndIndependentHosting()
    {
        Assert.Equal(
            ProtocolRobotWorkloadKind.IndependentHost,
            CreateFleetOptions(connectionCount: 1, durationSeconds: null).WorkloadKind);
        Assert.Equal(
            ProtocolRobotWorkloadKind.CompatibilityValidation,
            CreateFleetOptions(connectionCount: 1, durationSeconds: 5).WorkloadKind);
        Assert.Equal(
            ProtocolRobotWorkloadKind.ExternalLoad,
            CreateFleetOptions(connectionCount: 2, durationSeconds: 5).WorkloadKind);
    }

    [Fact]
    public void HeadlessHostAndM8AcceptanceDoNotRestoreLegacyClientAuthority()
    {
        string root = FindRepositoryRoot();
        string project = File.ReadAllText(Path.Combine(root, "src", "RobotSvr", "RobotSvr.csproj"));
        string todo = File.ReadAllText(Path.Combine(root, "极致性能与统一假人架构改造TODO.md"));

        Assert.False(Directory.Exists(Path.Combine(root, "src", "RobotSvr", "Objects")));
        Assert.False(Directory.Exists(Path.Combine(root, "src", "RobotSvr", "Scenes")));
        Assert.False(Directory.Exists(Path.Combine(root, "src", "RobotSvr", "Maps")));
        Assert.False(File.Exists(Path.Combine(root, "src", "RobotSvr", "ClMain.cs")));
        Assert.False(File.Exists(Path.Combine(root, "src", "RobotSvr", "MShare.cs")));
        Assert.DoesNotContain("UseWindowsForms", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UseWPF", project, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("- [x] M8：改造 RobotSvr 为共享核心的协议适配器/压测器。", todo,
            StringComparison.Ordinal);
        Assert.Contains("不复制服务端地图、怪物、掉落或战斗权威", todo, StringComparison.Ordinal);
    }

    private static ProtocolRobotFleetOptions CreateFleetOptions(int connectionCount, int? durationSeconds) =>
        new(
            new ProtocolLoginOptions(
                "127.0.0.1",
                7000,
                "account{0}",
                "password{0}",
                "character{0}",
                ServerName: null,
                DecisionIntervalMilliseconds: 20),
            connectionCount,
            StartIndex: 0,
            StartupConcurrency: 1,
            durationSeconds);

    private static string Read(params string[] segments) => File.ReadAllText(
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
