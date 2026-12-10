using System.Text.Json;
using System.Text.RegularExpressions;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class FinalArchitectureAcceptanceTests
{
    [Fact]
    public void CompletedCriteriaHaveEvidenceAndOperationalDrillsAreComplete()
    {
        string root = FindRepositoryRoot();
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "FinalArchitectureAcceptance.json"));
        JsonElement inventory = document.RootElement;

        Assert.Equal(1, inventory.GetProperty("schemaVersion").GetInt32());
        Assert.True(inventory.GetProperty("fullyComplete").GetBoolean());
        Assert.Empty(inventory.GetProperty("remainingCriteria").EnumerateArray());

        AssertCompletedEvidence(root, inventory.GetProperty("hardConstraints"));
        AssertCompletedEvidence(root, inventory.GetProperty("definitionOfDone"));

        JsonElement[] final = inventory.GetProperty("finalAcceptance").EnumerateArray().ToArray();
        JsonElement operational = Assert.Single(final,
            item => item.GetProperty("id").GetString() == "operational-drills");
        Assert.True(operational.GetProperty("complete").GetBoolean());
        Assert.Contains(operational.GetProperty("excludedParts").EnumerateArray(),
            item => item.GetString() == "24-hour full-server soak (cancelled by user on 2026-07-16)");
        Assert.Empty(operational.GetProperty("missingParts").EnumerateArray());
        Assert.Contains(operational.GetProperty("completedParts").EnumerateArray(),
            item => item.GetString() == "real socket disconnection and recovery");
        Assert.Contains(operational.GetProperty("completedParts").EnumerateArray(),
            item => item.GetString() == "real database outage and recovery");
        Assert.Contains(operational.GetProperty("completedParts").EnumerateArray(),
            item => item.GetString() == "production-style process restart recovery");

        foreach (JsonElement criterion in final)
        {
            Assert.True(criterion.GetProperty("complete").GetBoolean(),
                criterion.GetProperty("id").GetString());
            AssertEvidenceExists(root, criterion.GetProperty("evidence"));
        }
    }

    [Fact]
    public void OperationalRecoveryBaselineProvesAllInScopeScenariosAndExcludesLongSoak()
    {
        using JsonDocument baseline = ParseJson(
            "Performance",
            "Baselines",
            "operational-recovery-drill-20260716.json");
        JsonElement root = baseline.RootElement;
        JsonElement gate = root.GetProperty("gate");

        Assert.True(gate.GetProperty("passed").GetBoolean());
        Assert.True(gate.GetProperty("ownedProcessCleanupPassed").GetBoolean());
        Assert.Equal(5, gate.GetProperty("scenarioCount").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("database").GetProperty("version").GetString()));

        JsonElement[] scenarios = root.GetProperty("scenarios").EnumerateArray().ToArray();
        Assert.Equal(5, scenarios.Length);
        Assert.All(scenarios, scenario => Assert.True(
            scenario.GetProperty("passed").GetBoolean(),
            scenario.GetProperty("id").GetString()));

        JsonElement socket = FindScenario(scenarios, "real-socket-disconnection-and-recovery")
            .GetProperty("measurements");
        Assert.True(socket.GetProperty("worldTickDuringOutage").GetInt64() >
                    socket.GetProperty("worldTickBeforeOutage").GetInt64());
        Assert.True(socket.GetProperty("dbRoleConnectionsAfterRecovery").GetInt32() >= 2);

        JsonElement database = FindScenario(scenarios, "real-database-outage-and-recovery")
            .GetProperty("measurements");
        Assert.True(database.GetProperty("worldTickDuringOutage").GetInt64() >
                    database.GetProperty("worldTickBeforeOutage").GetInt64());
        long boundedFailure = database.GetProperty("boundedFailureMilliseconds").GetInt64();
        Assert.InRange(
            boundedFailure,
            1,
            gate.GetProperty("boundedFailureHardLimitMilliseconds").GetInt64());

        JsonElement restart = FindScenario(scenarios, "production-style-process-restart-recovery")
            .GetProperty("measurements");
        Assert.NotEqual(
            restart.GetProperty("initialProcessId").GetInt32(),
            restart.GetProperty("restartedProcessId").GetInt32());
        Assert.True(restart.GetProperty("dbRoleConnectionsAfterRestart").GetInt32() >= 2);

        JsonElement excluded = Assert.Single(root.GetProperty("scope").GetProperty("excludedScenarios")
            .EnumerateArray());
        Assert.Equal("24-hour-full-server-soak", excluded.GetProperty("id").GetString());
        Assert.Equal("excluded", excluded.GetProperty("status").GetString());

        using JsonDocument plan = ParseJson("game-test.operational-drills.config.json");
        JsonElement step = Assert.Single(plan.RootElement.GetProperty("steps").EnumerateArray());
        Assert.Equal("pwsh.exe", step.GetProperty("file").GetString());
        Assert.Equal(JsonValueKind.Array, step.GetProperty("arguments").ValueKind);
        Assert.DoesNotContain(step.GetProperty("arguments").EnumerateArray(),
            argument => argument.GetString()?.Contains("soak", StringComparison.OrdinalIgnoreCase) == true);

        string script = Read("tests", "Performance", "LoadTests", "Invoke-OperationalRecovery.ps1");
        Assert.Contains("B7C11D38657F16B837E68199D73670510AADB78F42DFA5D5FDEA31A7AAB342E3", script,
            StringComparison.Ordinal);
        Assert.Contains("taskkill.exe /PID $process.Id /T /F", script, StringComparison.Ordinal);
    }

    [Fact]
    public void RawGatesBoundariesManagedSolutionOperationsAndCiSupportAcceptance()
    {
        using JsonDocument performance = ParseJson(
            "Performance",
            "Baselines",
            "final-performance-gate-20260716.json");
        using JsonDocument gc = ParseJson(
            "Performance",
            "Baselines",
            "gc-soak-gate-20260716.json");
        using JsonDocument robot = ParseJson(
            "Performance",
            "Baselines",
            "robot-linearity-gate-20260716.json");
        using JsonDocument bounded = ParseJson(
            "Architecture",
            "Inventories",
            "BoundedBoundaryInventory.json");
        using JsonDocument ecs = ParseJson(
            "Architecture",
            "Inventories",
            "TargetEcsDomainBoundary.json");
        using JsonDocument shards = ParseJson(
            "Architecture",
            "Inventories",
            "TargetMapShardProductionBoundary.json");

        Assert.True(performance.RootElement.GetProperty("Gate").GetProperty("Passed").GetBoolean());
        Assert.True(gc.RootElement.GetProperty("Gate").GetProperty("Passed").GetBoolean());
        Assert.True(robot.RootElement.GetProperty("Passed").GetBoolean());
        Assert.Equal(0, bounded.RootElement.GetProperty("activeCreateUnboundedCount").GetInt32());
        Assert.True(ecs.RootElement.GetProperty("complete").GetBoolean());
        Assert.True(shards.RootElement.GetProperty("complete").GetBoolean());

        string solution = Read("LyoMir2.sln");
        Match[] projectMatches = Regex.Matches(
                solution,
                "Project\\(.*?\\) = .*?, \\\"(?<path>[^\\\"]+\\.[^\\\"]*proj)\\\"",
                RegexOptions.CultureInvariant)
            .Cast<Match>()
            .ToArray();
        Assert.NotEmpty(projectMatches);
        Assert.All(projectMatches, match => Assert.EndsWith(
            ".csproj",
            match.Groups["path"].Value,
            StringComparison.OrdinalIgnoreCase));
        Assert.Contains("RobotSvr\\RobotSvr.csproj", solution, StringComparison.Ordinal);

        string runbook = Read("docs", "Architecture", "ProductionOperationsRunbook.md");
        Assert.Contains("## 上线前门禁", runbook, StringComparison.Ordinal);
        Assert.Contains("## 生产域控制", runbook, StringComparison.Ordinal);
        Assert.Contains("## 受控停止与重启恢复", runbook, StringComparison.Ordinal);
        Assert.Contains("## 最终故障演练", runbook, StringComparison.Ordinal);
        Assert.Contains("长稳测试已按用户指示取消", runbook, StringComparison.Ordinal);
        Assert.Contains("Socket 断网", runbook, StringComparison.Ordinal);
        Assert.Contains("数据库故障", runbook, StringComparison.Ordinal);

        string workflow = Read(".github", "workflows", "performance-regression.yml");
        Assert.Contains("runs-on: [self-hosted, Windows, X64, lyomir2-performance]", workflow,
            StringComparison.Ordinal);
        Assert.Contains("Deterministic replay", workflow, StringComparison.Ordinal);
        Assert.Contains("Run S1-S4", workflow, StringComparison.Ordinal);
        Assert.Contains("Compare master baseline", workflow, StringComparison.Ordinal);
    }

    private static void AssertCompletedEvidence(string root, JsonElement criteria)
    {
        Assert.NotEmpty(criteria.EnumerateArray());
        foreach (JsonElement criterion in criteria.EnumerateArray())
        {
            Assert.True(criterion.GetProperty("complete").GetBoolean(),
                criterion.GetProperty("id").GetString());
            AssertEvidenceExists(root, criterion.GetProperty("evidence"));
        }
    }

    private static JsonElement FindScenario(IEnumerable<JsonElement> scenarios, string id) =>
        Assert.Single(scenarios, scenario => scenario.GetProperty("id").GetString() == id);

    private static void AssertEvidenceExists(string root, JsonElement evidence)
    {
        Assert.NotEmpty(evidence.EnumerateArray());
        foreach (JsonElement item in evidence.EnumerateArray())
        {
            string relativePath = item.GetString() ?? string.Empty;
            string path = Path.Combine(
                root,
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(path), relativePath);
        }
    }

    private static JsonDocument ParseJson(params string[] segments) =>
        JsonDocument.Parse(Read(segments));

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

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

        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
