using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class TargetArchitectureMapShardDocumentationAcceptanceTests
{
    [Fact]
    public void ExecutableBoundaryInventoryCoversProductionStagesMessagesAndRollback()
    {
        string root = FindRepositoryRoot();
        string inventoryPath = Path.Combine(
            root,
            "docs", "Architecture",
            "Inventories",
            "TargetMapShardProductionBoundary.json");
        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(inventoryPath));
        JsonElement rootElement = document.RootElement;

        Assert.True(rootElement.GetProperty("complete").GetBoolean());
        Assert.Equal("LYOMIR2_MAP_SHARD_MODE",
            rootElement.GetProperty("productionMode").GetProperty("environmentVariable").GetString());
        Assert.Equal("Authority",
            rootElement.GetProperty("productionMode").GetProperty("default").GetString());
        Assert.Contains("Disabled",
            rootElement.GetProperty("productionMode").GetProperty("rollbackValues")
                .EnumerateArray().Select(item => item.GetString()));

        string[] stages = rootElement.GetProperty("mapOwnedStages")
            .EnumerateArray()
            .Select(item => item.GetString() ?? string.Empty)
            .ToArray();
        Assert.Contains("ready-player-run-and-visibility", stages);
        Assert.Contains("legacy-monster-run-and-visibility", stages);
        Assert.Contains("monster-ai-authority-due-dispatch", stages);
        Assert.Contains("merchant-run-and-visibility", stages);
        Assert.Contains("quest-npc-run-and-visibility", stages);
        Assert.Contains("map-door-maintenance", stages);

        JsonElement[] messages = rootElement.GetProperty("crossShardMessages")
            .EnumerateArray()
            .ToArray();
        Assert.All(messages, message => Assert.True(message.GetProperty("bounded").GetBoolean()));
        string[] domains = messages
            .Select(message => message.GetProperty("domain").GetString() ?? string.Empty)
            .ToArray();
        Assert.Contains("map-shard-transfer", domains);
        Assert.Contains("map-shard-monster-spawn", domains);
        Assert.Contains("map-shard-merchant-registry", domains);
        Assert.Contains("map-shard-magic-event", domains);
        Assert.Contains("map-event-registration", domains);

        Assert.Equal(1, rootElement.GetProperty("hotspotStrategy")
            .GetProperty("concurrentWritersWithinOneMap").GetInt32());
        Assert.Contains("24-hour production soak",
            rootElement.GetProperty("notClaimed").EnumerateArray().Select(item => item.GetString()));
    }

    [Fact]
    public void AdrAcceptanceReportRunbookAndRawBenchmarkArePresent()
    {
        string root = FindRepositoryRoot();
        Assert.True(File.Exists(Path.Combine(
            root, "docs", "Architecture", "ADR", "ADR-0165-target-map-shard-production.md")));
        Assert.True(File.Exists(Path.Combine(
            root, "docs", "Architecture", "MapShardProductionRunbook.md")));
        Assert.True(File.Exists(Path.Combine(
            root, "tests", "Performance", "Baselines", "target-map-shard-production-acceptance-20260716.md")));
        Assert.True(File.Exists(Path.Combine(
            root, "tests", "Performance", "Results", "target-map-shard-production-benchmark-20260716.txt")));
        Assert.True(File.Exists(Path.Combine(
            root, "tests", "Performance", "Results", "target-map-shard-production-benchmark-20260716.csv")));
    }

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
        throw new DirectoryNotFoundException("LyoMir2.sln was not found.");
    }
}
