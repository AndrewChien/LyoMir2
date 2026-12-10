using System.Text.Json;
using GameSvr.Simulation;
using Performance.LoadTests.Sharding;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase3MapShardWorkStealingEvaluationTests
{
    [Fact]
    public void BalancedWorkersKeepStableAffinity()
    {
        MapShardLoadObservation[] observations = Enumerable.Range(0, 16)
            .Select(index => new MapShardLoadObservation($"balanced-{index}", index % 4, 64, 100d))
            .ToArray();

        MapShardWorkStealingEvaluation result = MapShardWorkStealingPolicy.Evaluate(4, observations);

        Assert.Equal(MapShardWorkStealingRecommendation.KeepStableAffinity, result.Recommendation);
        Assert.Equal(1d, result.WorkerImbalanceRatio, 6);
        Assert.Contains("倾斜未达到", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void IndependentShardSkewBecomesCanaryCandidate()
    {
        var observations = new List<MapShardLoadObservation>();
        for (int index = 0; index < 16; index++)
        {
            int worker = index < 8 ? 0 : 1 + ((index - 8) % 3);
            observations.Add(new MapShardLoadObservation(
                $"movable-{index}",
                worker,
                64,
                index < 8 ? 140d : 60d));
        }

        MapShardWorkStealingEvaluation result = MapShardWorkStealingPolicy.Evaluate(4, observations);

        Assert.Equal(MapShardWorkStealingRecommendation.CandidateForCanary, result.Recommendation);
        Assert.True(result.WorkerImbalanceRatio >= 1.5d);
        Assert.True(result.LargestShardBusyShare <= 0.25d);
        Assert.True(result.EstimatedMovableBusyMilliseconds > 0d);
    }

    [Fact]
    public void SingleHotShardCannotBeSolvedByWorkStealing()
    {
        var observations = Enumerable.Range(0, 15)
            .Select(index => new MapShardLoadObservation($"ordinary-{index}", 1 + index % 3, 64, 40d))
            .ToList();
        observations.Add(new MapShardLoadObservation("single-hot", 0, 64, 1_400d));

        MapShardWorkStealingEvaluation result = MapShardWorkStealingPolicy.Evaluate(4, observations);

        Assert.Equal(MapShardWorkStealingRecommendation.KeepStableAffinity, result.Recommendation);
        Assert.True(result.LargestShardBusyShare > 0.25d);
        Assert.Contains("单一热点分片", result.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void InsufficientSamplesDoNotRecommendSchedulerChange()
    {
        MapShardWorkStealingEvaluation result = MapShardWorkStealingPolicy.Evaluate(
            4,
            new[] { new MapShardLoadObservation("only", 0, 1, 1d) });

        Assert.Equal(MapShardWorkStealingRecommendation.InsufficientData, result.Recommendation);
    }

    [Fact]
    public void AuditCommandProducesAllDecisionBranches()
    {
        string root = FindRepositoryRoot();
        string output = Path.Combine(Path.GetTempPath(), $"lyomir2-work-stealing-{Guid.NewGuid():N}.json");
        try
        {
            int exitCode = MapShardWorkStealingAuditCommand.Run(
                new[] { "--map-shard-work-stealing-audit", "--output", output });

            Assert.Equal(0, exitCode);
            using JsonDocument document = JsonDocument.Parse(File.ReadAllText(output));
            JsonElement scenarios = document.RootElement.GetProperty("Scenarios");
            Assert.Equal(3, scenarios.GetArrayLength());
            string[] recommendations = scenarios.EnumerateArray()
                .Select(item => item.GetProperty("Evaluation").GetProperty("Recommendation").GetString() ?? string.Empty)
                .ToArray();
            Assert.Contains("KeepStableAffinity", recommendations);
            Assert.Contains("CandidateForCanary", recommendations);

            string pool = File.ReadAllText(Path.Combine(root, "src", "GameSvr.Simulation", "MapShardWorkerPoolCore.cs"));
            Assert.Contains("GetAssignedWorker", pool, StringComparison.Ordinal);
            Assert.DoesNotContain("TrySteal", pool, StringComparison.Ordinal);
        }
        finally
        {
            File.Delete(output);
        }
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
        throw new DirectoryNotFoundException("找不到 LyoMir2.sln。");
    }
}
