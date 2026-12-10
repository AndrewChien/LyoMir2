using System.Text.Json;
using Performance.LoadTests.Gateway;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GatewayNetworkPressureTests
{
    [Fact]
    public async Task FiveProductionGatewayRisksPassAndReleaseAllState()
    {
        string outputPath = Path.Combine(
            Path.GetTempPath(),
            $"gateway-pressure-{Guid.NewGuid():N}.json");
        var options = new GatewayNetworkPressureOptions(
            Connections: 32,
            MessagesPerConnection: 8,
            PayloadBytes: 256,
            Trials: 2,
            Seed: 20260715,
            TimeoutSeconds: 15,
            outputPath);
        var runner = new GatewayNetworkPressureRunner();

        GatewayNetworkPressureReport report = await runner.RunAsync(options);

        Assert.Equal(1, report.SchemaVersion);
        Assert.True(report.Passed, string.Join(Environment.NewLine, report.FailedChecks));
        Assert.True(report.Deterministic);
        Assert.Equal("none", report.FailureCategory);
        Assert.Equal(10, report.Scenarios.Count);
        Assert.Equal(
            [
                "connection-storm",
                "malicious-packets",
                "reconnect-generation",
                "send-backlog",
                "slow-client-isolation"
            ],
            report.Scenarios.Select(static scenario => scenario.Id).Distinct().Order().ToArray());
        Assert.All(report.Scenarios, scenario =>
        {
            Assert.True(scenario.Completed);
            Assert.True(scenario.Passed, string.Join(Environment.NewLine, scenario.FailedChecks));
            Assert.Equal(0, scenario.FinalQueueMessages);
            Assert.Equal(0, scenario.FinalQueueBytes);
            Assert.Equal(0, scenario.LeakedConnectionStates);
            Assert.Equal(scenario.PoolRents, scenario.PoolReturns);
            Assert.Equal("none", scenario.FailureCategory);
        });
    }

    [Fact]
    public void AutomationPlanPublishesFreshRunnerAndUsesStructuredArguments()
    {
        string root = FindRepositoryRoot();
        string planPath = Path.Combine(root, "game-test.config.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(planPath));
        JsonElement plan = document.RootElement;

        Assert.Equal(1, plan.GetProperty("configVersion").GetInt32());
        Assert.Equal("${RepoRoot}\\.game-test\\artifacts", plan.GetProperty("artifactRoot").GetString());
        Assert.Equal("${RepoRoot}\\.game-test\\publish", plan.GetProperty("publishRoot").GetString());
        JsonElement[] steps = plan.GetProperty("steps").EnumerateArray().ToArray();
        JsonElement build = Assert.Single(steps, step => step.GetProperty("id").GetString() == "build-load-tests");
        JsonElement pressure = Assert.Single(steps, step => step.GetProperty("id").GetString() == "gateway-network-pressure");
        Assert.Equal("command", build.GetProperty("kind").GetString());
        Assert.Equal("dotnet", build.GetProperty("file").GetString());
        Assert.Contains("publish", ReadArguments(build));
        Assert.Contains("tests/Performance/LoadTests/Performance.LoadTests.csproj", ReadArguments(build));
        Assert.Equal("command", pressure.GetProperty("kind").GetString());
        Assert.Contains("--gateway-network-pressure", ReadArguments(pressure));
        Assert.Contains("${RunRoot}\\gateway-network-pressure.json", ReadArguments(pressure));
        Assert.Equal(
            ["build-load-tests"],
            pressure.GetProperty("dependsOn").EnumerateArray()
                .Select(static item => item.GetString() ?? string.Empty)
                .ToArray());
    }

    [Fact]
    public void PressureRunnerUsesProductionFlowControlAndReceiveStateMachine()
    {
        string root = FindRepositoryRoot();
        string runner = File.ReadAllText(
            Path.Combine(
                root,
                "tests", "Performance",
                "LoadTests",
                "Gateway",
                "GatewayNetworkPressureRunner.cs"));
        string sendQueue = File.ReadAllText(Path.Combine(root, "src", "GameGate", "SendQueue.cs"));
        string serverManager = File.ReadAllText(
            Path.Combine(root, "src", "GameGate", "Services", "ServerManager.cs"));

        Assert.Contains("new SendQueue(", runner, StringComparison.Ordinal);
        Assert.Contains("new ServerManager(", runner, StringComparison.Ordinal);
        Assert.Contains("new InternalGatewayReceiveStateMachine(", runner, StringComparison.Ordinal);
        Assert.Contains("ReferenceEqualityComparer.Instance", sendQueue, StringComparison.Ordinal);
        Assert.Contains("if (!TryReserveIngress(session, payload.Length))", serverManager, StringComparison.Ordinal);
        Assert.Contains("payload.CopyTo(owned);", serverManager, StringComparison.Ordinal);
        Assert.DoesNotContain("class SendQueue", runner, StringComparison.Ordinal);
        Assert.DoesNotContain("class ServerManager", runner, StringComparison.Ordinal);
    }

    private static string[] ReadArguments(JsonElement step) => step
        .GetProperty("arguments")
        .EnumerateArray()
        .Select(static item => item.GetString() ?? string.Empty)
        .ToArray();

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
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
