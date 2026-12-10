using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests.FinalAcceptance;

internal static class FinalPerformanceGateCommand
{
    private const int DefaultSamples = 7;
    private const int DefaultRepeats = 4;
    private const double MinimumAggregateSpeedup = 3.0d;
    private const double MinimumMonsterCombatSpeedup = 5.0d;
    private const double MaximumCpuRatio = 0.60d;
    private const double MaximumAllocationRatio = 0.20d;

    public static int Run(string[] args)
    {
        if (!args.Contains("--final-performance-gate", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        int samples = ReadPositiveInt(args, "--samples", DefaultSamples);
        int repeats = ReadPositiveInt(args, "--repeats", DefaultRepeats);
        string output = ReadOption(args, "--output") ??
            Path.Combine("artifacts", "performance", "final-performance-gate.json");
        ScenarioPair[] pairs =
        [
            new(new LegacyMovementVisibilityScenario(), new MovementVisibilityScenario(), 2.0d, 4.0d),
            new(new LegacyMonsterAiScenario(), new MonsterAiScenario(), 0.5d, 1.0d),
            new(new LegacyGroupBattleScriptScenario(), new GroupBattleScriptScenario(), 0.5d, 1.0d),
            new(new LegacyLoginPersistenceScenario(), new LoginPersistenceScenario(), 20.0d, 25.0d)
        ];

        Warm(pairs);
        Dictionary<string, List<FinalScenarioPairSample>> results = pairs.ToDictionary(
            static pair => pair.Current.Id,
            static _ => new List<FinalScenarioPairSample>(),
            StringComparer.Ordinal);

        for (int sample = 0; sample < samples; sample++)
        {
            foreach (ScenarioPair pair in pairs)
            {
                ScenarioBatchResult legacy;
                ScenarioBatchResult current;
                if ((sample & 1) == 0)
                {
                    legacy = RunBatch(pair.Legacy, repeats);
                    current = RunBatch(pair.Current, repeats);
                }
                else
                {
                    current = RunBatch(pair.Current, repeats);
                    legacy = RunBatch(pair.Legacy, repeats);
                }

                ValidateEquivalent(pair, legacy, current);
                results[pair.Current.Id].Add(new FinalScenarioPairSample(sample + 1, legacy, current));
            }
        }

        FinalPerformanceGateReport report = BuildReport(samples, repeats, pairs, results);
        WriteReport(output, report);
        Console.WriteLine($"Final performance gate: {(report.Gate.Passed ? "PASS" : "FAIL")}, " +
            $"aggregate={report.Gate.AggregateSpeedup:F2}x, monster+combat={report.Gate.MonsterCombatSpeedup:F2}x, " +
            $"cpu={report.Gate.CpuRatio:P2}, allocation={report.Gate.AllocationRatio:P2}, " +
            $"winning={report.Gate.AggregateWinningSamples}/{samples}");
        foreach (string failure in report.Gate.Failures)
        {
            Console.Error.WriteLine("  - " + failure);
        }
        Console.WriteLine("Result: " + Path.GetFullPath(output));
        return report.Gate.Passed ? 0 : 4;
    }

    private static void Warm(IEnumerable<ScenarioPair> pairs)
    {
        foreach (ScenarioPair pair in pairs)
        {
            _ = pair.Legacy.Run(new ScenarioRunOptions(pair.Legacy.DefaultActors, pair.Legacy.DefaultTicks, 20260712));
            _ = pair.Current.Run(new ScenarioRunOptions(pair.Current.DefaultActors, pair.Current.DefaultTicks, 20260712));
        }
        Thread.Sleep(10);
    }

    private static ScenarioBatchResult RunBatch(ILoadScenario scenario, int repeats)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        using Process process = Process.GetCurrentProcess();
        process.Refresh();
        TimeSpan cpuBefore = process.TotalProcessorTime;
        long allocatedBefore = GC.GetTotalAllocatedBytes(precise: true);
        int gen2Before = GC.CollectionCount(2);
        Stopwatch stopwatch = Stopwatch.StartNew();
        long operations = 0;
        ulong stateHash = 0;
        double p50 = 0;
        double p95 = 0;
        double p99 = 0;
        double p999 = 0;
        for (int repeat = 0; repeat < repeats; repeat++)
        {
            ScenarioResult result = scenario.Run(new ScenarioRunOptions(
                scenario.DefaultActors,
                scenario.DefaultTicks,
                20260712));
            if (repeat != 0 && stateHash != result.StateHash)
            {
                throw new InvalidOperationException($"{scenario.Id} 重复运行状态哈希不确定。");
            }
            stateHash = result.StateHash;
            operations += result.Operations;
            p50 = Math.Max(p50, result.Metrics.TickP50Milliseconds);
            p95 = Math.Max(p95, result.Metrics.TickP95Milliseconds);
            p99 = Math.Max(p99, result.Metrics.TickP99Milliseconds);
            p999 = Math.Max(p999, result.Metrics.TickP999Milliseconds);
        }
        stopwatch.Stop();
        process.Refresh();
        return new ScenarioBatchResult(
            scenario.Id,
            repeats,
            operations,
            stateHash,
            Math.Round(stopwatch.Elapsed.TotalMilliseconds, 4),
            Math.Round((process.TotalProcessorTime - cpuBefore).TotalMilliseconds, 4),
            GC.GetTotalAllocatedBytes(precise: true) - allocatedBefore,
            GC.CollectionCount(2) - gen2Before,
            Math.Round(p50, 4),
            Math.Round(p95, 4),
            Math.Round(p99, 4),
            Math.Round(p999, 4));
    }

    private static void ValidateEquivalent(
        ScenarioPair pair,
        ScenarioBatchResult legacy,
        ScenarioBatchResult current)
    {
        if (legacy.Operations != current.Operations || legacy.StateHash != current.StateHash)
        {
            throw new InvalidOperationException(
                $"{pair.Current.Id} legacy/current 不等价：operations {legacy.Operations}/{current.Operations}，" +
                $"hash {legacy.StateHash:X16}/{current.StateHash:X16}。");
        }
    }

    private static FinalPerformanceGateReport BuildReport(
        int samples,
        int repeats,
        IReadOnlyList<ScenarioPair> pairs,
        IReadOnlyDictionary<string, List<FinalScenarioPairSample>> results)
    {
        double[] aggregateSpeedups = new double[samples];
        double[] monsterCombatSpeedups = new double[samples];
        double[] cpuRatios = new double[samples];
        double[] allocationRatios = new double[samples];
        for (int sample = 0; sample < samples; sample++)
        {
            ScenarioBatchResult[] legacy = pairs.Select(pair => results[pair.Current.Id][sample].Legacy).ToArray();
            ScenarioBatchResult[] current = pairs.Select(pair => results[pair.Current.Id][sample].Current).ToArray();
            aggregateSpeedups[sample] = legacy.Sum(static value => value.ElapsedMilliseconds) /
                current.Sum(static value => value.ElapsedMilliseconds);
            monsterCombatSpeedups[sample] =
                (legacy[1].ElapsedMilliseconds + legacy[2].ElapsedMilliseconds) /
                (current[1].ElapsedMilliseconds + current[2].ElapsedMilliseconds);
            cpuRatios[sample] = Ratio(
                current.Sum(static value => value.CpuMilliseconds),
                legacy.Sum(static value => value.CpuMilliseconds));
            allocationRatios[sample] = Ratio(
                current.Sum(static value => (double)value.AllocatedBytes),
                legacy.Sum(static value => (double)value.AllocatedBytes));
        }

        double aggregateSpeedup = Median(aggregateSpeedups);
        double monsterCombatSpeedup = Median(monsterCombatSpeedups);
        double cpuRatio = Median(cpuRatios);
        double allocationRatio = Median(allocationRatios);
        int winningSamples = aggregateSpeedups.Count(static value => value >= MinimumAggregateSpeedup);
        List<string> failures = [];
        if (aggregateSpeedup < MinimumAggregateSpeedup)
        {
            failures.Add($"总吞吐仅提升 {aggregateSpeedup:F2}x，要求至少 {MinimumAggregateSpeedup:F2}x。");
        }
        if (winningSamples < Math.Max(1, samples - 2))
        {
            failures.Add($"只有 {winningSamples}/{samples} 个成对样本达到 3x。");
        }
        if (monsterCombatSpeedup < MinimumMonsterCombatSpeedup)
        {
            failures.Add($"怪物+战斗仅提升 {monsterCombatSpeedup:F2}x，要求至少 {MinimumMonsterCombatSpeedup:F2}x。");
        }
        if (cpuRatio > MaximumCpuRatio)
        {
            failures.Add($"固定操作 CPU 比为 {cpuRatio:P2}，要求不高于 {MaximumCpuRatio:P0}。");
        }
        if (allocationRatio > MaximumAllocationRatio)
        {
            failures.Add($"托管分配比为 {allocationRatio:P2}，要求不高于 {MaximumAllocationRatio:P0}。");
        }

        foreach (ScenarioPair pair in pairs)
        {
            IReadOnlyList<FinalScenarioPairSample> scenarioSamples = results[pair.Current.Id];
            double maxP99 = scenarioSamples.Max(static sample => sample.Current.TickP99Milliseconds);
            double maxP999 = scenarioSamples.Max(static sample => sample.Current.TickP999Milliseconds);
            if (maxP99 > pair.P99BudgetMilliseconds)
            {
                failures.Add($"{pair.Current.Id} P99 {maxP99:F3}ms 超过 {pair.P99BudgetMilliseconds:F3}ms 预算。");
            }
            if (maxP999 > pair.P999BudgetMilliseconds)
            {
                failures.Add($"{pair.Current.Id} P99.9 {maxP999:F3}ms 超过 {pair.P999BudgetMilliseconds:F3}ms 预算。");
            }
            if (scenarioSamples.Sum(static sample => sample.Current.Gen2Collections) != 0)
            {
                failures.Add($"{pair.Current.Id} 当前路径发生 Gen2 GC。");
            }
        }

        FinalGateResult gate = new(
            failures.Count == 0,
            Math.Round(aggregateSpeedup, 4),
            MinimumAggregateSpeedup,
            winningSamples,
            samples,
            Math.Round(monsterCombatSpeedup, 4),
            MinimumMonsterCombatSpeedup,
            Math.Round(cpuRatio, 4),
            MaximumCpuRatio,
            Math.Round(allocationRatio, 4),
            MaximumAllocationRatio,
            failures);
        return new FinalPerformanceGateReport(
            1,
            DateTimeOffset.Now,
            ReadSourceRevision(),
            EnvironmentMetadata.Capture(),
            samples,
            repeats,
            results.Select(pair => new FinalScenarioResult(
                pair.Key,
                pairs.Single(candidate => candidate.Current.Id == pair.Key).Current.Name,
                pairs.Single(candidate => candidate.Current.Id == pair.Key).Current.DefaultActors,
                pairs.Single(candidate => candidate.Current.Id == pair.Key).Current.DefaultTicks,
                20260712,
                pairs.Single(candidate => candidate.Current.Id == pair.Key).P99BudgetMilliseconds,
                pairs.Single(candidate => candidate.Current.Id == pair.Key).P999BudgetMilliseconds,
                pair.Value)).ToArray(),
            aggregateSpeedups.Select(static value => Math.Round(value, 4)).ToArray(),
            monsterCombatSpeedups.Select(static value => Math.Round(value, 4)).ToArray(),
            cpuRatios.Select(static value => Math.Round(value, 4)).ToArray(),
            allocationRatios.Select(static value => Math.Round(value, 4)).ToArray(),
            gate);
    }

    private static void WriteReport(string output, FinalPerformanceGateReport report)
    {
        string fullPath = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(
            fullPath,
            JsonSerializer.Serialize(report, FinalPerformanceGateJsonContext.Default.FinalPerformanceGateReport) +
            Environment.NewLine,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static double Median(double[] values)
    {
        double[] sorted = [.. values];
        Array.Sort(sorted);
        return sorted[sorted.Length / 2];
    }

    private static double Ratio(double numerator, double denominator) => denominator == 0
        ? double.PositiveInfinity
        : numerator / denominator;

    private static string ReadSourceRevision() =>
        Assembly.GetEntryAssembly()?
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?
            .InformationalVersion ?? "unknown";

    private static string? ReadOption(IReadOnlyList<string> args, string name)
    {
        for (int i = 0; i < args.Count - 1; i++)
        {
            if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
            {
                return args[i + 1];
            }
        }
        return null;
    }

    private static int ReadPositiveInt(IReadOnlyList<string> args, string name, int defaultValue)
    {
        string? value = ReadOption(args, name);
        return value is null
            ? defaultValue
            : int.TryParse(value, out int parsed) && parsed > 0
                ? parsed
                : throw new ArgumentException($"{name} 必须是正整数。", name);
    }

    private sealed record ScenarioPair(
        ILoadScenario Legacy,
        ILoadScenario Current,
        double P99BudgetMilliseconds,
        double P999BudgetMilliseconds);
}

internal sealed record ScenarioBatchResult(
    string ScenarioId,
    int Repeats,
    long Operations,
    ulong StateHash,
    double ElapsedMilliseconds,
    double CpuMilliseconds,
    long AllocatedBytes,
    int Gen2Collections,
    double TickP50Milliseconds,
    double TickP95Milliseconds,
    double TickP99Milliseconds,
    double TickP999Milliseconds);

internal sealed record FinalScenarioPairSample(
    int Sample,
    ScenarioBatchResult Legacy,
    ScenarioBatchResult Current);

internal sealed record FinalScenarioResult(
    string ScenarioId,
    string Name,
    int Actors,
    int Ticks,
    int Seed,
    double P99BudgetMilliseconds,
    double P999BudgetMilliseconds,
    IReadOnlyList<FinalScenarioPairSample> Samples);

internal sealed record FinalGateResult(
    bool Passed,
    double AggregateSpeedup,
    double MinimumAggregateSpeedup,
    int AggregateWinningSamples,
    int TotalSamples,
    double MonsterCombatSpeedup,
    double MinimumMonsterCombatSpeedup,
    double CpuRatio,
    double MaximumCpuRatio,
    double AllocationRatio,
    double MaximumAllocationRatio,
    IReadOnlyList<string> Failures);

internal sealed record FinalPerformanceGateReport(
    int SchemaVersion,
    DateTimeOffset GeneratedAt,
    string SourceRevision,
    EnvironmentMetadata Environment,
    int Samples,
    int Repeats,
    IReadOnlyList<FinalScenarioResult> Scenarios,
    IReadOnlyList<double> AggregateSpeedupSamples,
    IReadOnlyList<double> MonsterCombatSpeedupSamples,
    IReadOnlyList<double> CpuRatioSamples,
    IReadOnlyList<double> AllocationRatioSamples,
    FinalGateResult Gate);

[JsonSerializable(typeof(FinalPerformanceGateReport))]
internal sealed partial class FinalPerformanceGateJsonContext : JsonSerializerContext;
