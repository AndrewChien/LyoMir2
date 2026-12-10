using System.Text.Json;
using System.Text.Json.Serialization;
using GameSvr.Simulation;

namespace Performance.LoadTests.Sharding;

internal static class MapShardWorkStealingAuditCommand
{
    public static int Run(string[] args)
    {
        if (!args.Contains("--map-shard-work-stealing-audit", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string output = ReadOption(args, "--output")
            ?? Path.Combine("Performance", "Results", "map-shard-work-stealing-audit.json");
        var options = MapShardWorkStealingEvaluationOptions.Default;
        MapShardWorkStealingAuditScenario[] scenarios =
        [
            Evaluate("balanced", 4, BuildBalanced()),
            Evaluate("movable-skew", 4, BuildMovableSkew()),
            Evaluate("single-hot-shard", 4, BuildSingleHotShard())
        ];
        var report = new MapShardWorkStealingAuditReport(
            DateTimeOffset.UtcNow,
            options,
            "评估只生成建议，不启用生产工作窃取；同一分片继续由稳定 Worker 和单写者租约串行执行。",
            scenarios);

        string fullOutput = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        jsonOptions.Converters.Add(new JsonStringEnumConverter());
        File.WriteAllText(
            fullOutput,
            JsonSerializer.Serialize(report, jsonOptions));
        Console.WriteLine(
            $"Map shard work-stealing audit: scenarios={scenarios.Length}, " +
            $"candidates={scenarios.Count(item => item.Evaluation.Recommendation == MapShardWorkStealingRecommendation.CandidateForCanary)}, " +
            $"output={fullOutput}");
        return 0;
    }

    private static MapShardWorkStealingAuditScenario Evaluate(
        string name,
        int workerCount,
        MapShardLoadObservation[] observations)
    {
        return new MapShardWorkStealingAuditScenario(
            name,
            observations,
            MapShardWorkStealingPolicy.Evaluate(workerCount, observations));
    }

    private static MapShardLoadObservation[] BuildBalanced()
    {
        return Enumerable.Range(0, 16)
            .Select(index => new MapShardLoadObservation(
                $"balanced-{index:D2}",
                index % 4,
                64,
                100d))
            .ToArray();
    }

    private static MapShardLoadObservation[] BuildMovableSkew()
    {
        var observations = new List<MapShardLoadObservation>(16);
        for (int index = 0; index < 16; index++)
        {
            int worker = index < 8 ? 0 : 1 + ((index - 8) % 3);
            observations.Add(new MapShardLoadObservation(
                $"movable-{index:D2}",
                worker,
                64,
                index < 8 ? 140d : 60d));
        }
        return observations.ToArray();
    }

    private static MapShardLoadObservation[] BuildSingleHotShard()
    {
        var observations = Enumerable.Range(0, 15)
            .Select(index => new MapShardLoadObservation(
                $"ordinary-{index:D2}",
                1 + (index % 3),
                64,
                40d))
            .ToList();
        observations.Add(new MapShardLoadObservation("single-hot", 0, 64, 1_400d));
        return observations.ToArray();
    }

    private static string? ReadOption(IReadOnlyList<string> args, string name)
    {
        for (int index = 0; index < args.Count - 1; index++)
        {
            if (string.Equals(args[index], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[index + 1];
            }
        }
        return null;
    }
}

internal sealed record MapShardWorkStealingAuditReport(
    DateTimeOffset GeneratedAtUtc,
    MapShardWorkStealingEvaluationOptions Options,
    string SafetyBoundary,
    IReadOnlyList<MapShardWorkStealingAuditScenario> Scenarios);

internal sealed record MapShardWorkStealingAuditScenario(
    string Name,
    IReadOnlyList<MapShardLoadObservation> Observations,
    MapShardWorkStealingEvaluation Evaluation);