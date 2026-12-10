using System.Text.Json;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameSvrSimulationProjectBoundaryTests
{
    [Fact]
    public void IndependentProjectOwnsReusableSimulationCoresWithoutGameServerDependency()
    {
        string project = Read("src", "GameSvr.Simulation", "GameSvr.Simulation.csproj");
        string solution = Read("LyoMir2.sln");
        string shardCore = Read("src", "GameSvr.Simulation", "MapShardWorkerPoolCore.cs");
        string fixedTickCore = Read("src", "GameSvr.Simulation", "FixedTickScheduler.cs");
        string replayCore = Read("src", "GameSvr.Simulation", "DeterministicReplay.cs");
        string shardHost = Read("src", "GameSvr", "Simulation", "MapShardWorkerPool.cs");
        string fixedTickHost = Read("src", "GameSvr", "Simulation", "FixedTickSchedulerHost.cs");
        string loadProject = Read("tests", "Performance", "LoadTests", "Performance.LoadTests.csproj");
        string replayCommand = Read("tests", "Performance", "LoadTests", "Replay", "DeterministicReplayCommand.cs");
        string inventory = Read("docs", "Architecture", "Inventories", "GameSvrSimulationBoundary.json");

        Assert.Contains("GameSvr.Simulation", solution, StringComparison.Ordinal);
        Assert.DoesNotContain("..\\GameSvr\\GameSvr.csproj", project, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("GameServerMetrics", shardCore, StringComparison.Ordinal);
        Assert.DoesNotContain("Envirnoment", shardCore, StringComparison.Ordinal);
        Assert.DoesNotContain("GameServerMetrics", fixedTickCore, StringComparison.Ordinal);
        Assert.Contains("public sealed class MapShardWorkerPoolCore", shardCore, StringComparison.Ordinal);
        Assert.Contains("public sealed class FixedTickScheduler", fixedTickCore, StringComparison.Ordinal);
        Assert.Contains("public static class DeterministicReplayEngine", replayCore, StringComparison.Ordinal);
        Assert.Contains("new MapShardWorkerPoolCore", shardHost, StringComparison.Ordinal);
        Assert.Contains("GameServerFixedTickSchedulerTelemetry", fixedTickHost, StringComparison.Ordinal);
        Assert.Contains("GameSvr.Simulation\\GameSvr.Simulation.csproj", loadProject, StringComparison.Ordinal);
        Assert.Contains("using GameSvr.Simulation.Replay;", replayCommand, StringComparison.Ordinal);
        Assert.False(File.Exists(Path.Combine(FindRepositoryRoot(), "tests", "Performance", "LoadTests", "Replay", "DeterministicReplay.cs")));

        using JsonDocument document = JsonDocument.Parse(inventory);
        JsonElement root = document.RootElement;
        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(5, root.GetProperty("responsibilities").GetArrayLength());
        Assert.Contains(root.GetProperty("forbiddenProjectReferences").EnumerateArray(),
            item => item.GetString() == "src/GameSvr/GameSvr.csproj");
        foreach (JsonElement responsibility in root.GetProperty("responsibilities").EnumerateArray())
        {
            string path = responsibility.GetProperty("productionCore").GetString() ?? string.Empty;
            Assert.True(File.Exists(Path.Combine(FindRepositoryRoot(), path.Replace('/', Path.DirectorySeparatorChar))), path);
        }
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
