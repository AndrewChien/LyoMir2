using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Performance.LoadTests.Gateway;

internal static class GatewayNetworkPressureCommand
{
    internal static async Task<int> RunAsync(string[] args)
    {
        if (!args.Contains("--gateway-network-pressure", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string outputPath = ReadOption(args, "--output")
            ?? Path.Combine(
                "Performance",
                "Results",
                "phase2-gateway-network-pressure-latest.json");
        GatewayNetworkPressureOptions defaults = GatewayNetworkPressureOptions.Default(outputPath);
        var options = defaults with
        {
            Connections = ReadPositiveInt(args, "--connections") ?? defaults.Connections,
            MessagesPerConnection = ReadPositiveInt(args, "--messages-per-connection")
                ?? defaults.MessagesPerConnection,
            PayloadBytes = ReadPositiveInt(args, "--payload-bytes") ?? defaults.PayloadBytes,
            Trials = ReadPositiveInt(args, "--trials") ?? defaults.Trials,
            Seed = ReadPositiveInt(args, "--seed") ?? defaults.Seed,
            TimeoutSeconds = ReadPositiveInt(args, "--timeout-seconds")
                ?? defaults.TimeoutSeconds
        };

        Validate(options);
        var runner = new GatewayNetworkPressureRunner();
        GatewayNetworkPressureReport report = await runner.RunAsync(options).ConfigureAwait(false);
        string fullOutputPath = Path.GetFullPath(options.OutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath) ?? Environment.CurrentDirectory);
        string json = JsonSerializer.Serialize(
            report,
            GatewayNetworkPressureReport.GatewayNetworkPressureJsonContext.Default
                .GatewayNetworkPressureReport);
        await File.WriteAllTextAsync(
            fullOutputPath,
            json + Environment.NewLine,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true)).ConfigureAwait(false);

        foreach (GatewayNetworkPressureScenarioResult scenario in report.Scenarios)
        {
            Console.WriteLine(
                $"gateway.pressure scenario={scenario.Id}, trial={scenario.Trial}, " +
                $"operations={scenario.Operations}, accepted={scenario.Accepted}, " +
                $"rejected={scenario.Rejected}, disconnected={scenario.Disconnected}, " +
                $"peakMessages={scenario.PeakQueueMessages}, peakBytes={scenario.PeakQueueBytes}, " +
                $"elapsedMs={scenario.DurationMilliseconds:F3}, passed={scenario.Passed}");
        }

        Console.WriteLine($"JSON: {fullOutputPath}");
        if (!report.Passed)
        {
            foreach (string failure in report.FailedChecks)
            {
                Console.Error.WriteLine($"FAIL: {failure}");
            }
        }

        return report.Passed ? 0 : 3;
    }

    private static void Validate(GatewayNetworkPressureOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.Connections, 2);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.Connections, 10_000);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.MessagesPerConnection, 1_024);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.PayloadBytes, 20);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.PayloadBytes, 65_536);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.Trials, 9);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.TimeoutSeconds, 600);
        long operations = checked((long)options.Connections * options.MessagesPerConnection);
        if (operations > 2_000_000)
        {
            throw new ArgumentOutOfRangeException(
                "--connections",
                "connections * messages-per-connection 不得超过 2,000,000。");
        }
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(
            args,
            item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int? ReadPositiveInt(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return null;
        }

        if (!int.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out int parsed)
            || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }

        return parsed;
    }
}
