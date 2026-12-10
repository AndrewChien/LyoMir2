using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class ArchitectureDecisionCoverageTests
{
    private static readonly string[] ExpectedCategories =
    [
        "ecs",
        "map-sharding",
        "network",
        "persistence",
        "unified-robot-decision"
    ];

    [Fact]
    public void CoverageRegisterAccountsForEveryCoreDecisionAndProductionAnchor()
    {
        string root = FindRepositoryRoot();
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "ArchitectureDecisionCoverage.json"));
        JsonElement inventory = document.RootElement;

        Assert.Equal(1, inventory.GetProperty("schemaVersion").GetInt32());
        Assert.True(inventory.GetProperty("complete").GetBoolean());
        JsonElement[] categories = inventory.GetProperty("categories").EnumerateArray().ToArray();
        Assert.Equal(ExpectedCategories, categories
            .Select(category => category.GetProperty("id").GetString())
            .ToArray());

        foreach (JsonElement category in categories)
        {
            AssertAcceptedAdr(root, category.GetProperty("primaryDecision").GetString());
            Assert.NotEmpty(category.GetProperty("supportingDecisions").EnumerateArray());
            foreach (JsonElement decision in category.GetProperty("supportingDecisions").EnumerateArray())
            {
                AssertAcceptedAdr(root, decision.GetString());
            }

            AssertExistingFiles(root, category.GetProperty("productionAnchors"), ".cs");
            AssertExistingJsonFiles(root, category.GetProperty("inventories"));
            AssertExistingFiles(root, category.GetProperty("acceptanceReports"), ".md");
            Assert.NotEmpty(category.GetProperty("rollbackControls").EnumerateArray());
        }
    }

    [Fact]
    public void GovernanceIndexPreservesEvidenceRulesAndUnexecutedOperationalLimits()
    {
        using JsonDocument document = JsonDocument.Parse(Read(
            "docs", "Architecture",
            "Inventories",
            "ArchitectureDecisionCoverage.json"));
        JsonElement inventory = document.RootElement;
        JsonElement governance = inventory.GetProperty("governance");

        Assert.Equal("docs/Architecture/ADR/README.md", governance.GetProperty("index").GetString());
        Assert.Equal("docs/Architecture/ADR/ADR-0170-architecture-decision-coverage.md",
            governance.GetProperty("coverageDecision").GetString());
        Assert.Equal("tests/Performance/Baselines/architecture-decision-coverage-20260716.md",
            governance.GetProperty("acceptance").GetString());
        Assert.Contains("must update", governance.GetProperty("reopenRule").GetString(),
            StringComparison.Ordinal);

        string index = Read("docs", "Architecture", "ADR", "README.md");
        string decision = Read(
            "docs", "Architecture",
            "ADR",
            "ADR-0170-architecture-decision-coverage.md");
        Assert.Contains("ECS", index, StringComparison.Ordinal);
        Assert.Contains("地图分片", index, StringComparison.Ordinal);
        Assert.Contains("网络", index, StringComparison.Ordinal);
        Assert.Contains("持久化", index, StringComparison.Ordinal);
        Assert.Contains("统一假人决策", index, StringComparison.Ordinal);
        Assert.Contains("- 状态：已接受", decision, StringComparison.Ordinal);
        Assert.Contains("## 风险与控制", decision, StringComparison.Ordinal);
        Assert.Contains("## 指标、性能与回滚", decision, StringComparison.Ordinal);

        string[] notClaimed = inventory.GetProperty("notClaimed")
            .EnumerateArray()
            .Select(item => item.GetString() ?? string.Empty)
            .ToArray();
        Assert.Contains("24-hour production soak", notClaimed);
        Assert.Contains("real socket disconnection drill", notClaimed);
        Assert.Contains("real database outage drill", notClaimed);
        Assert.Contains("production restart recovery drill", notClaimed);
    }

    private static void AssertAcceptedAdr(string root, string? relativePath)
    {
        string path = ResolveExistingPath(root, relativePath, ".md");
        string content = File.ReadAllText(path);
        Assert.Matches("(?m)^- 状态：已(?:接受|实施)", content);
    }

    private static void AssertExistingFiles(
        string root,
        JsonElement paths,
        string expectedExtension)
    {
        Assert.NotEmpty(paths.EnumerateArray());
        foreach (JsonElement item in paths.EnumerateArray())
        {
            ResolveExistingPath(root, item.GetString(), expectedExtension);
        }
    }

    private static void AssertExistingJsonFiles(string root, JsonElement paths)
    {
        Assert.NotEmpty(paths.EnumerateArray());
        foreach (JsonElement item in paths.EnumerateArray())
        {
            string path = ResolveExistingPath(root, item.GetString(), ".json");
            using JsonDocument referenced = JsonDocument.Parse(File.ReadAllText(path));
            Assert.Equal(JsonValueKind.Object, referenced.RootElement.ValueKind);
        }
    }

    private static string ResolveExistingPath(
        string root,
        string? relativePath,
        string expectedExtension)
    {
        Assert.False(string.IsNullOrWhiteSpace(relativePath));
        Assert.Equal(expectedExtension, Path.GetExtension(relativePath));
        string path = Path.Combine(
            root,
            relativePath!.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(path), relativePath);
        return path;
    }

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
