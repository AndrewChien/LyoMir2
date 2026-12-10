using System.Text.Json;
using Performance.LoadTests.Capacity;
using Performance.LoadTests.Comparison;
using Performance.LoadTests.Concurrency;
using Performance.LoadTests.FinalAcceptance;
using Performance.LoadTests.Gateway;
using Performance.LoadTests.Protocol;
using Performance.LoadTests.Replay;
using Performance.LoadTests.Robots;
using Performance.LoadTests.Scenarios;
using Performance.LoadTests.Sharding;

namespace Performance.LoadTests;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        int robotLinearityGateResult = await RobotLinearityGateCommand.RunAsync(args).ConfigureAwait(false);
        if (robotLinearityGateResult >= 0)
        {
            return robotLinearityGateResult;
        }

        int gcSoakGateResult = GcSoakGateCommand.Run(args);
        if (gcSoakGateResult >= 0)
        {
            return gcSoakGateResult;
        }

        int finalPerformanceGateResult = FinalPerformanceGateCommand.Run(args);
        if (finalPerformanceGateResult >= 0)
        {
            return finalPerformanceGateResult;
        }

        int workStealingAuditResult = MapShardWorkStealingAuditCommand.Run(args);
        if (workStealingAuditResult >= 0)
        {
            return workStealingAuditResult;
        }

        int mapPartitionAuditResult = MapPartitionAuditCommand.Run(args);
        if (mapPartitionAuditResult >= 0)
        {
            return mapPartitionAuditResult;
        }

        int capacityMemoryWorkerResult = await CapacityMemoryWorkerCommand.RunAsync(args).ConfigureAwait(false);
        if (capacityMemoryWorkerResult >= 0)
        {
            return capacityMemoryWorkerResult;
        }

        int capacityModelResult = await CapacityModelCommand.RunAsync(args).ConfigureAwait(false);
        if (capacityModelResult >= 0)
        {
            return capacityModelResult;
        }

        int concurrencyGateResult = ConcurrencyGateCommand.Run(args);
        if (concurrencyGateResult >= 0)
        {
            return concurrencyGateResult;
        }

        int gatewayNetworkPressureResult = await GatewayNetworkPressureCommand
            .RunAsync(args)
            .ConfigureAwait(false);
        if (gatewayNetworkPressureResult >= 0)
        {
            return gatewayNetworkPressureResult;
        }

        int comparisonResult = PerformanceComparisonCommand.Run(args);
        if (comparisonResult >= 0)
        {
            return comparisonResult;
        }

        int replayResult = DeterministicReplayCommand.Run(args);
        if (replayResult >= 0)
        {
            return replayResult;
        }

        int protocolResult = await ProtocolCommand.RunAsync(args).ConfigureAwait(false);
        if (protocolResult >= 0)
        {
            return protocolResult;
        }
        int robotStaircaseResult = await RobotStaircaseCommand.RunAsync(args).ConfigureAwait(false);
        if (robotStaircaseResult >= 0)
        {
            return robotStaircaseResult;
        }

        IReadOnlyList<ILoadScenario> scenarios = ScenarioCatalog.All;
        if (args.Length == 0 || args.Contains("--help", StringComparer.OrdinalIgnoreCase))
        {
            PrintUsage(scenarios);
            return 0;
        }

        if (args.Contains("--list", StringComparer.OrdinalIgnoreCase))
        {
            foreach (ILoadScenario scenario in scenarios)
            {
                Console.WriteLine($"{scenario.Id}\t{scenario.Name}\tactors={scenario.DefaultActors}\tticks={scenario.DefaultTicks}");
            }

            return 0;
        }

        string scenarioId = ReadOption(args, "--scenario") ?? "all";
        int? actors = ReadIntOption(args, "--actors");
        int? ticks = ReadIntOption(args, "--ticks");
        int seed = ReadIntOption(args, "--seed") ?? 20260712;
        int profileRepeat = ReadIntOption(args, "--profile-repeat") ?? 1;
        IReadOnlyList<ILoadScenario> selected = scenarioId.Equals("all", StringComparison.OrdinalIgnoreCase)
            ? scenarios
            : scenarios.Where(x => x.Id.Equals(scenarioId, StringComparison.OrdinalIgnoreCase)).ToArray();

        if (selected.Count == 0)
        {
            Console.Error.WriteLine($"未知场景: {scenarioId}");
            return 2;
        }

        EnvironmentMetadata environment = EnvironmentMetadata.Capture();
        Console.WriteLine($"Environment: {environment.ToSummary()}");
        List<ScenarioResult> results = [];

        foreach (ILoadScenario scenario in selected)
        {
            ScenarioRunOptions options = new(
                actors ?? scenario.DefaultActors,
                ticks ?? scenario.DefaultTicks,
                seed);
            ScenarioResult result = scenario.Run(options);
            for (int iteration = 1; iteration < profileRepeat; iteration++)
            {
                result = scenario.Run(options);
            }
            results.Add(result);
            Console.WriteLine(
                $"{result.ScenarioId} {result.Name}: actors={result.Actors}, ticks={result.Ticks}, " +
                $"operations={result.Operations}, elapsedMs={result.Elapsed.TotalMilliseconds:F3}, " +
                $"stateHash={result.StateHash:X16}, tps={result.Metrics.TicksPerSecond:F1}, " +
                $"opsPerSec={result.Metrics.OperationsPerSecond:F1}, tickP99Ms={result.Metrics.TickP99Milliseconds:F3}, " +
                $"cpu={result.Metrics.CpuPercent:F1}%, allocated={result.Metrics.AllocatedBytes}, " +
                $"gen2={result.Metrics.Gen2Collections}, lockContentions={result.Metrics.LockContentions}, " +
                $"maxQueueDepth={result.Metrics.MaxQueueDepth}, dbP99Ms={result.Metrics.DatabaseLatencyP99Milliseconds:F3}");
        }

        string? outputPath = ReadOption(args, "--output");
        if (outputPath is not null)
        {
            string fullPath = Path.GetFullPath(outputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
            PerformanceRunReport report = PerformanceRunReport.Create(environment, results);
            File.WriteAllText(
                fullPath,
                JsonSerializer.Serialize(report, PerformanceRunReport.JsonContext.Default.PerformanceRunReport));
            Console.WriteLine($"Result: {fullPath}");
        }

        return 0;
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int? ReadIntOption(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return null;
        }

        if (!int.TryParse(value, out int parsed) || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }

        return parsed;
    }

    private static void PrintUsage(IReadOnlyList<ILoadScenario> scenarios)
    {
        Console.WriteLine("固定负载场景运行器");
        Console.WriteLine("  --robot-linearity-gate [--decisions-per-robot N] [--decision-interval-ms N] [--action-rate-per-second N] [--timeout-seconds N] [--output report.json]");
        Console.WriteLine("  --gc-soak-gate [--cycles N] [--output report.json]");
        Console.WriteLine("  --final-performance-gate [--samples N] [--repeats N] [--output report.json]");
        Console.WriteLine("  --map-shard-work-stealing-audit [--output report.json]");
        Console.WriteLine("  --map-partition-audit --map-dir path [--assumed-entities N] [--assumed-tick-p99-us N] [--region-min-cells N] [--region-min-entities N] [--region-min-tick-p99-us N] [--region-size N] [--ghost-margin N] [--output report.json]");
        Console.WriteLine("  --list");
        Console.WriteLine("  --compare-baseline --baseline master.json --current result.json");
        Console.WriteLine("  --protocol record --listen host:port --target host:port --output capture.lyoreplay");
        Console.WriteLine("  --protocol replay --target host:port --input capture.lyoreplay [--speed 1] [--validate-server]");
        Console.WriteLine("  --protocol self-test");
        Console.WriteLine("  --deterministic-replay <create|run|self-test> [--input file] [--output file] [--repeat N]");
        Console.WriteLine("  --scenario <S1|S2|S3|S4|all> [--actors N] [--ticks N] [--seed N] [--profile-repeat N] [--output result.json]");
        Console.WriteLine("  --robot-staircase [--robot-counts 1000,5000,10000] [--decisions-per-robot N] [--output report.json]");
        Console.WriteLine("  --capacity-model [--entity-counts 100000,200000,300000,400000] [--player-counts 10000,20000,30000,40000,50000] [--robot-counts 1000,5000,10000] [--memory-counts 256,1024,4096] [--output report.json]");
        Console.WriteLine("  --concurrency-gate [--workers N] [--contention-iterations N] [--pool-iterations N] [--executor-iterations N] [--trials N] [--timeout-seconds N] [--output report.json]");
        Console.WriteLine("  --gateway-network-pressure [--connections N] [--messages-per-connection N] [--payload-bytes N] [--trials N] [--seed N] [--timeout-seconds N] [--output report.json]");
        Console.WriteLine();
        foreach (ILoadScenario scenario in scenarios)
        {
            Console.WriteLine($"  {scenario.Id}: {scenario.Name}");
        }
    }
}
