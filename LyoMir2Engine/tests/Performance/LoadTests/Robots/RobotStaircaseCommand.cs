using System.Text.Json;

namespace Performance.LoadTests.Robots;

internal static class RobotStaircaseCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        if (!args.Contains("--robot-staircase", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string outputPath = ReadOption(args, "--output")
            ?? Path.Combine("Performance", "Results", "robot-staircase-latest.json");
        int[] counts = ParseCounts(ReadOption(args, "--robot-counts"));
        RobotStaircaseOptions defaults = RobotStaircaseOptions.Default(outputPath);
        var options = defaults with
        {
            RobotCounts = counts,
            DecisionsPerRobot = ReadIntOption(args, "--decisions-per-robot") ?? defaults.DecisionsPerRobot,
            DecisionIntervalMilliseconds = ReadIntOption(args, "--decision-interval-ms")
                ?? defaults.DecisionIntervalMilliseconds,
            ActionRatePerSecond = ReadIntOption(args, "--action-rate-per-second")
                ?? defaults.ActionRatePerSecond,
            TimeoutSeconds = ReadIntOption(args, "--timeout-seconds") ?? defaults.TimeoutSeconds
        };
        string fullOutputPath = Path.GetFullPath(options.OutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath) ?? Environment.CurrentDirectory);
        var runner = new RobotStaircaseLoadRunner();
        RobotStaircaseReport report = await runner.RunAsync(options).ConfigureAwait(false);
        string json = JsonSerializer.Serialize(
            report,
            RobotStaircaseReport.RobotStaircaseJsonContext.Default.RobotStaircaseReport)
            .ReplaceLineEndings("\n");
        File.WriteAllText(
            fullOutputPath,
            json + "\n",
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        string csvPath = Path.ChangeExtension(fullOutputPath, ".csv");
        RobotStaircaseLoadRunner.WriteCsv(csvPath, report);
        Console.WriteLine($"JSON: {fullOutputPath}");
        Console.WriteLine($"CSV: {csvPath}");
        return report.Passed ? 0 : 3;
    }

    private static int[] ParseCounts(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return [1000, 5000, 10000];
        }

        return value.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(static item => int.Parse(item, System.Globalization.CultureInfo.InvariantCulture))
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
        return value is null
            ? null
            : int.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
    }
}
