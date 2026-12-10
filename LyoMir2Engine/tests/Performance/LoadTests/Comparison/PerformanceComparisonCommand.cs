using System.Text.Json;
using Performance.LoadTests.Scenarios;

namespace Performance.LoadTests.Comparison;

internal static class PerformanceComparisonCommand
{
    public static int Run(string[] args)
    {
        if (!args.Contains("--compare-baseline", StringComparer.OrdinalIgnoreCase)) return -1;
        string baselinePath = RequireOption(args, "--baseline");
        string currentPath = RequireOption(args, "--current");
        double cpuLimit = ReadPercent(args, "--max-cpu-regression", 10);
        double allocationLimit = ReadPercent(args, "--max-allocation-regression", 10);
        double p99Limit = ReadPercent(args, "--max-p99-regression", 15);
        double throughputLimit = ReadPercent(args, "--max-throughput-regression", 10);

        PerformanceRunReport baseline = ReadReport(baselinePath);
        PerformanceRunReport current = ReadReport(currentPath);
        ValidateEnvironment(baseline.Environment, current.Environment);
        List<string> regressions = [];
        foreach (ScenarioResult baselineResult in baseline.Results)
        {
            ScenarioResult? currentResult = current.Results
                .Where(x => x.ScenarioId.Equals(baselineResult.ScenarioId, StringComparison.OrdinalIgnoreCase))
                .Select(x => (ScenarioResult?)x)
                .FirstOrDefault();
            if (currentResult is null) throw new InvalidDataException($"当前结果缺少场景 {baselineResult.ScenarioId}。");
            if (currentResult.Value.Actors != baselineResult.Actors || currentResult.Value.Ticks != baselineResult.Ticks)
                throw new InvalidDataException($"场景 {baselineResult.ScenarioId} 的 actors/ticks 与基线不一致。");
            if (currentResult.Value.StateHash != baselineResult.StateHash)
                regressions.Add($"{baselineResult.ScenarioId} 状态哈希变化: {baselineResult.StateHash:X16} -> {currentResult.Value.StateHash:X16}");

            CheckHigher(regressions, baselineResult.ScenarioId, "CPU", baselineResult.Metrics.CpuPercent,
                currentResult.Value.Metrics.CpuPercent, cpuLimit, "%");
            CheckHigher(regressions, baselineResult.ScenarioId, "分配", baselineResult.Metrics.AllocatedBytes,
                currentResult.Value.Metrics.AllocatedBytes, allocationLimit, " bytes");
            CheckHigher(regressions, baselineResult.ScenarioId, "Tick P99", baselineResult.Metrics.TickP99Milliseconds,
                currentResult.Value.Metrics.TickP99Milliseconds, p99Limit, " ms");
            CheckLower(regressions, baselineResult.ScenarioId, "吞吐", baselineResult.Metrics.OperationsPerSecond,
                currentResult.Value.Metrics.OperationsPerSecond, throughputLimit, " ops/s");
        }

        if (regressions.Count > 0)
        {
            Console.Error.WriteLine("性能回归门禁失败：");
            foreach (string regression in regressions) Console.Error.WriteLine($"  - {regression}");
            return 3;
        }

        Console.WriteLine($"性能回归门禁通过：CPU≤+{cpuLimit:F1}%，分配≤+{allocationLimit:F1}%，" +
                          $"P99≤+{p99Limit:F1}%，吞吐≥-{throughputLimit:F1}%。");
        return 0;
    }

    private static void ValidateEnvironment(EnvironmentMetadata baseline, EnvironmentMetadata current)
    {
        List<string> mismatches = [];
        if (!baseline.MachineName.Equals(current.MachineName, StringComparison.OrdinalIgnoreCase)) mismatches.Add("machineName");
        if (!baseline.ProcessorName.Equals(current.ProcessorName, StringComparison.Ordinal)) mismatches.Add("processorName");
        if (baseline.LogicalProcessorCount != current.LogicalProcessorCount) mismatches.Add("logicalProcessorCount");
        if (baseline.NumaNodeCount != current.NumaNodeCount) mismatches.Add("numaNodeCount");
        if (!baseline.OperatingSystem.Equals(current.OperatingSystem, StringComparison.Ordinal)) mismatches.Add("operatingSystem");
        if (!baseline.Framework.Equals(current.Framework, StringComparison.Ordinal)) mismatches.Add("framework");
        if (baseline.ServerGc != current.ServerGc) mismatches.Add("serverGc");
        if (!baseline.BuildConfiguration.Equals(current.BuildConfiguration, StringComparison.Ordinal)) mismatches.Add("buildConfiguration");
        if (mismatches.Count > 0)
            throw new InvalidDataException($"当前结果与基线环境不一致: {string.Join(", ", mismatches)}。必须在同机器、同配置比较。");
    }

    private static void CheckHigher(List<string> failures, string scenario, string metric, double baseline, double current, double limit, string unit)
    {
        if (baseline <= 0) return;
        double change = (current / baseline - 1) * 100;
        Console.WriteLine($"{scenario} {metric}: {baseline:F3}{unit} -> {current:F3}{unit} ({change:+0.0;-0.0;0.0}%)");
        if (change > limit) failures.Add($"{scenario} {metric} 回退 {change:F1}%，上限 {limit:F1}%");
    }

    private static void CheckLower(List<string> failures, string scenario, string metric, double baseline, double current, double limit, string unit)
    {
        if (baseline <= 0) return;
        double change = (current / baseline - 1) * 100;
        Console.WriteLine($"{scenario} {metric}: {baseline:F3}{unit} -> {current:F3}{unit} ({change:+0.0;-0.0;0.0}%)");
        if (change < -limit) failures.Add($"{scenario} {metric} 回退 {-change:F1}%，上限 {limit:F1}%");
    }

    private static PerformanceRunReport ReadReport(string path) =>
        JsonSerializer.Deserialize(File.ReadAllText(path), PerformanceRunReport.JsonContext.Default.PerformanceRunReport)
        ?? throw new InvalidDataException($"性能结果为空: {path}");

    private static string RequireOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : throw new ArgumentException($"缺少参数 {name}。");
    }

    private static double ReadPercent(string[] args, string name, double defaultValue)
    {
        int index = Array.FindIndex(args, x => x.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return defaultValue;
        if (index + 1 >= args.Length || !double.TryParse(args[index + 1], System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out double value) || value < 0)
            throw new ArgumentException($"{name} 必须为非负百分比。");
        return value;
    }
}
