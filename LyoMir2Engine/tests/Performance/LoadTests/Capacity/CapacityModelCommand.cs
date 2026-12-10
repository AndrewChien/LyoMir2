using System.Globalization;
using System.Text.Json;

namespace Performance.LoadTests.Capacity;

internal static class CapacityModelCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (!args.Contains("--capacity-model", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string outputPath = ReadOption(args, "--output")
            ?? Path.Combine("Performance", "Results", "capacity-model-latest.json");
        CapacityModelOptions defaults = CapacityModelOptions.Default(outputPath);
        var options = defaults with
        {
            EntityCounts = ParseCounts(ReadOption(args, "--entity-counts"), defaults.EntityCounts),
            PlayerCounts = ParseCounts(ReadOption(args, "--player-counts"), defaults.PlayerCounts),
            RobotCounts = ParseCounts(ReadOption(args, "--robot-counts"), defaults.RobotCounts),
            MemoryCounts = ParseCounts(ReadOption(args, "--memory-counts"), defaults.MemoryCounts),
            ScenarioTicks = ReadIntOption(args, "--scenario-ticks") ?? defaults.ScenarioTicks,
            ScenarioTrials = ReadIntOption(args, "--scenario-trials") ?? defaults.ScenarioTrials,
            TickP99LimitMilliseconds = ReadDoubleOption(args, "--tick-p99-ms")
                ?? defaults.TickP99LimitMilliseconds,
            RobotDecisionIntervalMilliseconds = ReadIntOption(args, "--robot-decision-interval-ms")
                ?? defaults.RobotDecisionIntervalMilliseconds,
            RobotDecisionP99LimitMilliseconds = ReadDoubleOption(args, "--robot-decision-p99-ms")
                ?? defaults.RobotDecisionP99LimitMilliseconds,
            CpuBudgetFraction = ReadPercentOption(args, "--cpu-budget-percent")
                ?? defaults.CpuBudgetFraction,
            MemoryBudgetFraction = ReadPercentOption(args, "--memory-budget-percent")
                ?? defaults.MemoryBudgetFraction,
            OutputPath = outputPath
        };

        string fullOutputPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath) ?? Environment.CurrentDirectory);
        var runner = new CapacityModelRunner();
        CapacityModelReport report = await runner.RunAsync(options).ConfigureAwait(false);
        await File.WriteAllTextAsync(
            fullOutputPath,
            JsonSerializer.Serialize(
                report,
                CapacityModelReport.CapacityModelJsonContext.Default.CapacityModelReport)
                .ReplaceLineEndings("\n")
                + "\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false)).ConfigureAwait(false);

        string stem = Path.Combine(
            Path.GetDirectoryName(fullOutputPath) ?? Environment.CurrentDirectory,
            Path.GetFileNameWithoutExtension(fullOutputPath));
        string cpuCsvPath = stem + "-cpu.csv";
        string memoryCsvPath = stem + "-memory.csv";
        WriteCpuCsv(cpuCsvPath, report);
        WriteMemoryCsv(memoryCsvPath, report);
        Console.WriteLine($"Capacity JSON: {fullOutputPath}");
        Console.WriteLine($"Capacity CPU CSV: {cpuCsvPath}");
        Console.WriteLine($"Capacity memory CSV: {memoryCsvPath}");
        Console.WriteLine($"Capacity model passed: {report.Passed}");
        return report.Passed ? 0 : 3;
    }

    private static void WriteCpuCsv(string path, CapacityModelReport report)
    {
        using var writer = new StreamWriter(
            path,
            append: false,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.NewLine = "\n";
        writer.WriteLine(
            "kind,profile,count,trial,tickP99Milliseconds,tickP999Milliseconds,operationsPerSecond," +
            "cpuPercent,stateHash,tierPassed,validatedCapacityPerCore,planningCapacityPerCore,isLowerBound," +
            "decisionsPerSecond,cpuCoreEquivalents,decisionsPerSecondPerCore,peakQueueDepth,queueCapacity");
        foreach (CapacityCpuProfile profile in report.CpuProfiles)
        {
            foreach (CapacityCpuTier tier in profile.Tiers)
            {
                foreach (CapacityCpuTrial trial in tier.Trials)
                {
                    writer.WriteLine(string.Join(',',
                        "cpu-proxy",
                        profile.Id,
                        tier.ActorCount,
                        trial.Trial,
                        Format(trial.TickP99Milliseconds),
                        Format(trial.TickP999Milliseconds),
                        Format(trial.OperationsPerSecond),
                        Format(trial.CpuPercent),
                        trial.StateHash.ToString("X16", CultureInfo.InvariantCulture),
                        tier.Passed,
                        profile.ValidatedCapacityPerCore,
                        profile.PlanningCapacityPerCore,
                        profile.IsLowerBound,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty,
                        string.Empty));
                }
            }
        }

        foreach (CapacityRobotTier tier in report.RobotProfile.Tiers)
        {
            writer.WriteLine(string.Join(',',
                "robot",
                report.RobotProfile.Id,
                tier.RobotCount,
                string.Empty,
                Format(tier.DecisionLatencyP99Milliseconds),
                string.Empty,
                string.Empty,
                Format(tier.CpuPercent),
                string.Empty,
                tier.Passed,
                report.RobotProfile.MaximumValidatedConcurrentRobots,
                report.RobotProfile.PlanningCapacityPerCore,
                report.RobotProfile.ConcurrentCapacityIsLowerBound,
                Format(tier.DecisionsPerSecond),
                Format(tier.CpuCoreEquivalents),
                Format(tier.DecisionsPerSecondPerCore),
                tier.PeakQueueDepth,
                tier.QueueCapacity));
        }
    }

    private static void WriteMemoryCsv(string path, CapacityModelReport report)
    {
        using var writer = new StreamWriter(
            path,
            append: false,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        writer.NewLine = "\n";
        writer.WriteLine(
            "profile,count,managedBytesBefore,managedBytesAfter,managedDeltaBytes,privateBytesBefore," +
            "privateBytesAfter,privateDeltaBytes,threadsBefore,threadsAfter,samplePassed," +
            "managedBytesPerSessionSlope,privateBytesPerSessionSlope,maximumManagedRelativeDeviation," +
            "maximumPrivateRelativeDeviation,planningBytesPerSession,planningSessionsPerGiB,profilePassed");
        foreach (CapacityMemoryProfile profile in report.MemoryProfiles)
        {
            foreach (CapacityMemorySample sample in profile.Samples)
            {
                writer.WriteLine(string.Join(',',
                    profile.Id,
                    sample.SessionCount,
                    sample.ManagedBytesBefore,
                    sample.ManagedBytesAfter,
                    sample.ManagedDeltaBytes,
                    sample.PrivateBytesBefore,
                    sample.PrivateBytesAfter,
                    sample.PrivateDeltaBytes,
                    sample.ThreadCountBefore,
                    sample.ThreadCountAfter,
                    sample.Passed,
                    Format(profile.ManagedBytesPerSessionSlope),
                    Format(profile.PrivateBytesPerSessionSlope),
                    Format(profile.MaximumManagedRelativeDeviation),
                    Format(profile.MaximumPrivateRelativeDeviation),
                    profile.PlanningBytesPerSession,
                    profile.PlanningSessionsPerGiB,
                    profile.Passed));
            }
        }
    }

    private static int[] ParseCounts(string? value, int[] defaults)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return defaults;
        }

        return value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(static item => int.Parse(item, NumberStyles.None, CultureInfo.InvariantCulture))
            .ToArray();
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int? ReadIntOption(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        return value is null ? null : int.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private static double? ReadDoubleOption(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        return value is null ? null : double.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private static double? ReadPercentOption(string[] args, string name)
    {
        double? value = ReadDoubleOption(args, name);
        return value / 100d;
    }

    private static string Format(double value) => value.ToString("0.######", CultureInfo.InvariantCulture);
}
