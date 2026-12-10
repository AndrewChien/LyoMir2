using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Performance.LoadTests.Capacity;
using Performance.LoadTests.Robots;

namespace Performance.LoadTests.FinalAcceptance;

internal static class RobotLinearityGateCommand
{
    public static async Task<int> RunAsync(string[] args)
    {
        string? cpuWorkerCount = ReadOption(args, "--robot-linearity-cpu-worker");
        if (cpuWorkerCount is not null)
        {
            return await RunCpuWorkerAsync(args, cpuWorkerCount).ConfigureAwait(false);
        }

        if (!args.Contains("--robot-linearity-gate", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string outputPath = ReadOption(args, "--output")
            ?? Path.Combine("artifacts", "performance", "robot-linearity-gate.json");
        RobotLinearityOptions defaults = RobotLinearityOptions.Default(outputPath);
        var options = defaults with
        {
            DecisionsPerRobot = ReadPositiveInt(
                args,
                "--decisions-per-robot",
                defaults.DecisionsPerRobot),
            DecisionIntervalMilliseconds = ReadPositiveInt(
                args,
                "--decision-interval-ms",
                defaults.DecisionIntervalMilliseconds),
            ActionRatePerSecond = ReadPositiveInt(
                args,
                "--action-rate-per-second",
                defaults.ActionRatePerSecond),
            TimeoutSeconds = ReadPositiveInt(args, "--timeout-seconds", defaults.TimeoutSeconds)
        };

        var runner = new RobotLinearityGateRunner();
        RobotLinearityGateReport report = await runner.RunAsync(options).ConfigureAwait(false);
        WriteReport(outputPath, report);

        Console.WriteLine(
            $"Robot linearity gate: {(report.Passed ? "PASS" : "FAIL")}, " +
            $"cpuUnitGrowth={report.CpuMaximumPerDecisionGrowthRatio:F3}x, " +
            $"managedDeviation={report.ManagedMaximumRelativeDeviation:P2}, " +
            $"privateDeviation={report.PrivateMaximumRelativeDeviation:P2}, " +
            $"runtimeThreadSpread={report.RuntimeThreadDeltaSpread}");
        foreach (string failure in report.Failures)
        {
            Console.Error.WriteLine("  - " + failure);
        }

        Console.WriteLine("Result: " + Path.GetFullPath(outputPath));
        return report.Passed ? 0 : 4;
    }

    private static async Task<int> RunCpuWorkerAsync(string[] args, string countValue)
    {
        if (!int.TryParse(countValue, out int robotCount) || robotCount <= 0)
        {
            throw new ArgumentException("--robot-linearity-cpu-worker 必须是正整数。");
        }

        string outputPath = ReadOption(args, "--output")
            ?? throw new ArgumentException("CPU worker 缺少 --output。");
        int decisionsPerRobot = ReadPositiveInt(args, "--decisions-per-robot", 20);
        int decisionIntervalMilliseconds = ReadPositiveInt(args, "--decision-interval-ms", 50);
        int actionRatePerSecond = ReadPositiveInt(args, "--action-rate-per-second", 100_000);
        int timeoutSeconds = ReadPositiveInt(args, "--timeout-seconds", 180);
        var runner = new RobotStaircaseLoadRunner();
        RobotStaircaseReport staircase = await runner.RunAsync(
            new RobotStaircaseOptions(
                [robotCount],
                decisionsPerRobot,
                decisionIntervalMilliseconds,
                actionRatePerSecond,
                timeoutSeconds,
                OutputPath: string.Empty)).ConfigureAwait(false);
        var result = new RobotLinearityCpuWorkerResult(
            SchemaVersion: 1,
            staircase.Tiers.Single(),
            staircase.Passed);
        string fullPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
        await File.WriteAllTextAsync(
            fullPath,
            NormalizeJson(JsonSerializer.Serialize(
                result,
                RobotLinearityGateJsonContext.Default.RobotLinearityCpuWorkerResult)),
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false)).ConfigureAwait(false);
        return result.Passed ? 0 : 4;
    }

    private static void WriteReport(string outputPath, RobotLinearityGateReport report)
    {
        string fullPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath) ?? Environment.CurrentDirectory);
        File.WriteAllText(
            fullPath,
            NormalizeJson(JsonSerializer.Serialize(
                report,
                RobotLinearityGateJsonContext.Default.RobotLinearityGateReport)),
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static string NormalizeJson(string json) => json.Replace("\r\n", "\n", StringComparison.Ordinal) + "\n";

    private static int ReadPositiveInt(
        IReadOnlyList<string> args,
        string name,
        int defaultValue)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return defaultValue;
        }

        if (!int.TryParse(value, out int parsed) || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }

        return parsed;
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

internal sealed class RobotLinearityGateRunner
{
    public async Task<RobotLinearityGateReport> RunAsync(
        RobotLinearityOptions options,
        CancellationToken cancellationToken = default)
    {
        Validate(options);
        DateTimeOffset startedAtUtc = DateTimeOffset.UtcNow;
        RobotLinearityPolicy policy = RobotLinearityPolicy.Default;
        RobotStaircaseTierResult[] staircaseTiers = await MeasureCpuAsync(
            options,
            cancellationToken).ConfigureAwait(false);
        RobotLinearityCpuTier[] cpuTiers = staircaseTiers
            .Select(CreateCpuTier)
            .ToArray();
        RobotLinearityMemoryTier[] memoryTiers = await MeasureMemoryAsync(
            options.RobotCounts,
            cancellationToken).ConfigureAwait(false);
        RobotLinearitySourceAudit sourceAudit = RobotLinearitySourceAuditor.Run();

        double cpuSlope = RobotLinearityMath.FitSlopeThroughOrigin(
            cpuTiers.Select(static tier => new RobotLinearityPoint(
                tier.ProcessedDecisions,
                tier.CpuMilliseconds)).ToArray());
        double cpuDeviation = RobotLinearityMath.MaximumRelativeDeviation(
            cpuTiers.Select(static tier => new RobotLinearityPoint(
                tier.ProcessedDecisions,
                tier.CpuMilliseconds)).ToArray(),
            cpuSlope);
        double cpuUnitGrowth = RobotLinearityMath.MaximumUnitCostGrowthRatio(
            cpuTiers.Select(static tier => new RobotLinearityPoint(
                tier.ProcessedDecisions,
                tier.CpuMilliseconds)).ToArray());
        double managedSlope = RobotLinearityMath.FitSlopeThroughOrigin(
            memoryTiers.Select(static tier => new RobotLinearityPoint(
                tier.RobotCount,
                tier.ManagedDeltaBytes)).ToArray());
        double managedDeviation = RobotLinearityMath.MaximumRelativeDeviation(
            memoryTiers.Select(static tier => new RobotLinearityPoint(
                tier.RobotCount,
                tier.ManagedDeltaBytes)).ToArray(),
            managedSlope);
        RobotLinearityAffineFit privateFit = RobotLinearityMath.FitAffine(
            memoryTiers.Select(static tier => new RobotLinearityPoint(
                tier.RobotCount,
                tier.PrivateDeltaBytes)).ToArray());
        double privateDeviation = RobotLinearityMath.MaximumRelativeDeviation(
            memoryTiers.Select(static tier => new RobotLinearityPoint(
                tier.RobotCount,
                tier.PrivateDeltaBytes)).ToArray(),
            privateFit);
        int[] runtimeThreadDeltas = cpuTiers.Select(static tier => tier.PeakThreadDelta).ToArray();
        int runtimeThreadDeltaSpread = runtimeThreadDeltas.Max() - runtimeThreadDeltas.Min();
        string[] failures = BuildFailures(
            policy,
            cpuTiers,
            memoryTiers,
            sourceAudit,
            cpuSlope,
            cpuDeviation,
            cpuUnitGrowth,
            managedSlope,
            managedDeviation,
            privateFit,
            privateDeviation,
            runtimeThreadDeltaSpread);

        return new RobotLinearityGateReport(
            SchemaVersion: 1,
            SourceRevision: ReadSourceRevision(),
            startedAtUtc,
            CompletedAtUtc: DateTimeOffset.UtcNow,
            EnvironmentMetadata.Capture(),
            options,
            policy,
            cpuTiers,
            memoryTiers,
            sourceAudit,
            cpuSlope,
            cpuDeviation,
            cpuUnitGrowth,
            managedSlope,
            managedDeviation,
            privateFit.Slope,
            privateFit.Intercept,
            privateDeviation,
            runtimeThreadDeltaSpread,
            failures.Length == 0,
            failures);
    }

    private static RobotLinearityCpuTier CreateCpuTier(RobotStaircaseTierResult tier)
    {
        double cpuMilliseconds = tier.CpuPercent / 100d
            * tier.ElapsedMilliseconds
            * Environment.ProcessorCount;
        return new RobotLinearityCpuTier(
            tier.RobotCount,
            tier.TargetDecisions,
            tier.ProcessedDecisions,
            cpuMilliseconds,
            tier.CpuPercent,
            tier.ElapsedMilliseconds,
            tier.AllocatedBytes,
            tier.ThreadCountBefore,
            tier.PeakThreadCount,
            tier.ThreadCountAfter,
            Math.Max(0, tier.PeakThreadCount - tier.ThreadCountBefore),
            tier.SchedulerTimerCount,
            tier.QueueCapacity,
            tier.PeakQueueDepth,
            tier.FinalQueueDepth,
            tier.ActiveSessionsBeforeShutdown,
            tier.ActiveSessionsAfterShutdown,
            tier.Passed,
            tier.FailedChecks);
    }

    private static async Task<RobotStaircaseTierResult[]> MeasureCpuAsync(
        RobotLinearityOptions options,
        CancellationToken cancellationToken)
    {
        string tempRoot = Path.Combine(
            Path.GetTempPath(),
            "lyomir2-robot-linearity-cpu-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var tiers = new List<RobotStaircaseTierResult>(options.RobotCounts.Length);
        try
        {
            foreach (int robotCount in options.RobotCounts)
            {
                string outputPath = Path.Combine(tempRoot, $"robot-cpu-{robotCount}.json");
                RobotLinearityCpuWorkerResult result = await RunCpuWorkerProcessAsync(
                    robotCount,
                    options,
                    outputPath,
                    cancellationToken).ConfigureAwait(false);
                tiers.Add(result.Tier);
                Console.WriteLine(
                    $"robot-linearity.cpu robots={robotCount}, processed={result.Tier.ProcessedDecisions}, " +
                    $"elapsedMs={result.Tier.ElapsedMilliseconds:F1}, cpu={result.Tier.CpuPercent:F2}%, " +
                    $"threads={result.Tier.ThreadCountBefore}/{result.Tier.PeakThreadCount}/" +
                    $"{result.Tier.ThreadCountAfter}, passed={result.Passed}");
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }

        return tiers.ToArray();
    }

    private static async Task<RobotLinearityCpuWorkerResult> RunCpuWorkerProcessAsync(
        int robotCount,
        RobotLinearityOptions options,
        string outputPath,
        CancellationToken cancellationToken)
    {
        string assemblyPath = typeof(RobotLinearityGateRunner).Assembly.Location;
        string dotnetHost = Environment.GetEnvironmentVariable("DOTNET_HOST_PATH") ?? "dotnet";
        var startInfo = new ProcessStartInfo
        {
            FileName = dotnetHost,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        startInfo.ArgumentList.Add(assemblyPath);
        startInfo.ArgumentList.Add("--robot-linearity-cpu-worker");
        startInfo.ArgumentList.Add(robotCount.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--decisions-per-robot");
        startInfo.ArgumentList.Add(options.DecisionsPerRobot.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--decision-interval-ms");
        startInfo.ArgumentList.Add(options.DecisionIntervalMilliseconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--action-rate-per-second");
        startInfo.ArgumentList.Add(options.ActionRatePerSecond.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--timeout-seconds");
        startInfo.ArgumentList.Add(options.TimeoutSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        startInfo.ArgumentList.Add("--output");
        startInfo.ArgumentList.Add(outputPath);
        using var process = new Process { StartInfo = startInfo };
        if (!process.Start())
        {
            throw new InvalidOperationException("无法启动假人 CPU 隔离工作者。");
        }

        Task<string> stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        Task<string> stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(options.TimeoutSeconds + 30));
        try
        {
            await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
        }
        catch
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }

            throw;
        }

        string stdout = await stdoutTask.ConfigureAwait(false);
        string stderr = await stderrTask.ConfigureAwait(false);
        if (!File.Exists(outputPath))
        {
            throw new InvalidOperationException(
                $"CPU worker 未生成报告。exit={process.ExitCode}; stdout={stdout}; stderr={stderr}");
        }

        string json = await File.ReadAllTextAsync(outputPath, cancellationToken).ConfigureAwait(false);
        RobotLinearityCpuWorkerResult? result = JsonSerializer.Deserialize(
            json,
            RobotLinearityGateJsonContext.Default.RobotLinearityCpuWorkerResult);
        if (result is null)
        {
            throw new InvalidDataException("CPU worker 报告为空。");
        }
        if (process.ExitCode != 0 && result.Passed)
        {
            throw new InvalidOperationException(
                $"CPU worker 退出码为 {process.ExitCode}，但报告标记通过。stderr={stderr}");
        }

        return result;
    }

    private static async Task<RobotLinearityMemoryTier[]> MeasureMemoryAsync(
        IReadOnlyList<int> robotCounts,
        CancellationToken cancellationToken)
    {
        string tempRoot = Path.Combine(
            Path.GetTempPath(),
            "lyomir2-robot-linearity-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var tiers = new List<RobotLinearityMemoryTier>(robotCounts.Count);
        try
        {
            foreach (int robotCount in robotCounts)
            {
                string outputPath = Path.Combine(tempRoot, $"protocol-robot-{robotCount}.json");
                CapacityMemoryWorkerResult result = await CapacityModelRunner.RunMemoryWorkerAsync(
                    CapacityMemoryProfiles.ProtocolRobot,
                    robotCount,
                    outputPath,
                    cancellationToken).ConfigureAwait(false);
                var tier = new RobotLinearityMemoryTier(
                    robotCount,
                    result.ManagedBytesBefore,
                    result.ManagedBytesAfter,
                    Math.Max(0, result.ManagedBytesAfter - result.ManagedBytesBefore),
                    result.PrivateBytesBefore,
                    result.PrivateBytesAfter,
                    Math.Max(0, result.PrivateBytesAfter - result.PrivateBytesBefore),
                    result.ThreadCountBefore,
                    result.ThreadCountAfter,
                    result.ThreadCountAfter - result.ThreadCountBefore,
                    result.Passed,
                    result.Failure);
                tiers.Add(tier);
                Console.WriteLine(
                    $"robot-linearity.memory robots={robotCount}, " +
                    $"managedDelta={tier.ManagedDeltaBytes}, privateDelta={tier.PrivateDeltaBytes}, " +
                    $"threadDelta={tier.ThreadDelta}, passed={tier.WorkerPassed}");
            }
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, recursive: true);
            }
        }

        return tiers.ToArray();
    }

    private static string[] BuildFailures(
        RobotLinearityPolicy policy,
        IReadOnlyList<RobotLinearityCpuTier> cpuTiers,
        IReadOnlyList<RobotLinearityMemoryTier> memoryTiers,
        RobotLinearitySourceAudit sourceAudit,
        double cpuSlope,
        double cpuDeviation,
        double cpuUnitGrowth,
        double managedSlope,
        double managedDeviation,
        RobotLinearityAffineFit privateFit,
        double privateDeviation,
        int runtimeThreadDeltaSpread)
    {
        List<string> failures = [];
        if (cpuTiers.Any(static tier => !tier.StaircasePassed))
        {
            failures.Add("生产 RobotRuntime 阶梯宿主的队列、会话释放或目标决策门禁失败。");
        }

        foreach (RobotLinearityCpuTier tier in cpuTiers)
        {
            if (tier.CpuMilliseconds < policy.MinimumCpuSignalMilliseconds)
            {
                failures.Add(
                    $"{tier.RobotCount:N0} 假人 CPU 信号 {tier.CpuMilliseconds:F3}ms " +
                    $"低于 {policy.MinimumCpuSignalMilliseconds:F0}ms，样本无效。");
            }
            if (tier.SchedulerTimerCount != policy.ExpectedFleetTimerCount)
            {
                failures.Add($"{tier.RobotCount:N0} 假人档共享调度 Timer 数不等于 1。");
            }
            if (tier.PeakThreadDelta > policy.MaximumRuntimePeakThreadDelta)
            {
                failures.Add(
                    $"{tier.RobotCount:N0} 假人档峰值线程增加 {tier.PeakThreadDelta}，" +
                    $"超过 {policy.MaximumRuntimePeakThreadDelta}。");
            }
        }

        if (cpuSlope <= 0 || cpuUnitGrowth > policy.MaximumCpuPerDecisionGrowthRatio)
        {
            failures.Add(
                $"CPU 斜率 {cpuSlope:F6}ms/decision、对称拟合偏差 {cpuDeviation:P2}、" +
                $"相对 1,000 档的最大单位成本增长 {cpuUnitGrowth:F3}x，" +
                $"要求正斜率且单位成本不高于 {policy.MaximumCpuPerDecisionGrowthRatio:F2}x。");
        }
        if (runtimeThreadDeltaSpread > policy.MaximumRuntimeThreadDeltaSpread)
        {
            failures.Add(
                $"三档运行时线程增量 spread={runtimeThreadDeltaSpread}，" +
                $"超过 {policy.MaximumRuntimeThreadDeltaSpread}。");
        }

        foreach (RobotLinearityMemoryTier tier in memoryTiers)
        {
            if (!tier.WorkerPassed)
            {
                failures.Add($"{tier.RobotCount:N0} 假人隔离内存工作者失败：{tier.Failure}");
            }
            if (Math.Abs(tier.ThreadDelta) > policy.MaximumMemoryWorkerThreadDelta)
            {
                failures.Add(
                    $"{tier.RobotCount:N0} 假人隔离内存工作者线程增量为 {tier.ThreadDelta}，" +
                    $"绝对值超过 {policy.MaximumMemoryWorkerThreadDelta}。");
            }
        }

        if (managedSlope <= 0 || managedDeviation > policy.MaximumManagedRelativeDeviation)
        {
            failures.Add(
                $"保留托管内存斜率 {managedSlope:F3}B/session、最大偏差 {managedDeviation:P2}，" +
                $"要求正斜率且不高于 {policy.MaximumManagedRelativeDeviation:P0}。");
        }
        if (privateFit.Slope <= 0 || privateFit.Intercept < 0
            || privateDeviation > policy.MaximumPrivateRelativeDeviation)
        {
            failures.Add(
                $"私有内存仿射拟合截距 {privateFit.Intercept:F0}B、斜率 " +
                $"{privateFit.Slope:F3}B/session、最大偏差 {privateDeviation:P2}，" +
                $"要求非负截距、正斜率且偏差不高于 {policy.MaximumPrivateRelativeDeviation:P0}。");
        }
        if (!sourceAudit.Passed)
        {
            failures.AddRange(sourceAudit.Failures);
        }

        return failures.ToArray();
    }

    private static string ReadSourceRevision() =>
        typeof(RobotLinearityGateRunner).Assembly
            .GetCustomAttributes(typeof(AssemblyInformationalVersionAttribute), false)
            .OfType<AssemblyInformationalVersionAttribute>()
            .FirstOrDefault()?.InformationalVersion ?? "unknown";

    private static void Validate(RobotLinearityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        int[] requiredCounts = [1_000, 5_000, 10_000];
        if (!options.RobotCounts.SequenceEqual(requiredCounts))
        {
            throw new ArgumentException("正式假人线性门禁固定使用 1,000/5,000/10,000 三档。", nameof(options));
        }

        ArgumentOutOfRangeException.ThrowIfLessThan(options.DecisionsPerRobot, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.DecisionsPerRobot, 1_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.DecisionIntervalMilliseconds, 10);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.DecisionIntervalMilliseconds, 60_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.ActionRatePerSecond, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(options.ActionRatePerSecond, 100_000);
        ArgumentOutOfRangeException.ThrowIfLessThan(options.TimeoutSeconds, 1);
    }
}

internal static class RobotLinearityMath
{
    public static double FitSlopeThroughOrigin(IReadOnlyList<RobotLinearityPoint> points)
    {
        Validate(points);
        double numerator = 0;
        double denominator = 0;
        foreach (RobotLinearityPoint point in points)
        {
            numerator += point.X * point.Y;
            denominator += point.X * point.X;
        }

        return denominator <= 0 ? 0 : numerator / denominator;
    }

    public static RobotLinearityAffineFit FitAffine(IReadOnlyList<RobotLinearityPoint> points)
    {
        Validate(points);
        double meanX = points.Average(static point => point.X);
        double meanY = points.Average(static point => point.Y);
        double covariance = 0;
        double variance = 0;
        foreach (RobotLinearityPoint point in points)
        {
            double centeredX = point.X - meanX;
            covariance += centeredX * (point.Y - meanY);
            variance += centeredX * centeredX;
        }

        double slope = variance <= 0 ? 0 : covariance / variance;
        return new RobotLinearityAffineFit(meanY - slope * meanX, slope);
    }

    public static double MaximumRelativeDeviation(
        IReadOnlyList<RobotLinearityPoint> points,
        double slope)
    {
        Validate(points);
        if (!double.IsFinite(slope) || slope <= 0)
        {
            return double.PositiveInfinity;
        }

        double maximum = 0;
        foreach (RobotLinearityPoint point in points)
        {
            double expected = slope * point.X;
            maximum = Math.Max(maximum, Math.Abs(point.Y - expected) / expected);
        }

        return maximum;
    }

    public static double MaximumUnitCostGrowthRatio(IReadOnlyList<RobotLinearityPoint> points)
    {
        Validate(points);
        double baselineUnitCost = points[0].Y / points[0].X;
        if (baselineUnitCost <= 0)
        {
            return double.PositiveInfinity;
        }

        return points.Max(point => point.Y / point.X / baselineUnitCost);
    }

    public static double MaximumRelativeDeviation(
        IReadOnlyList<RobotLinearityPoint> points,
        RobotLinearityAffineFit fit)
    {
        Validate(points);
        if (!double.IsFinite(fit.Intercept) || fit.Intercept < 0
            || !double.IsFinite(fit.Slope) || fit.Slope <= 0)
        {
            return double.PositiveInfinity;
        }

        double maximum = 0;
        foreach (RobotLinearityPoint point in points)
        {
            double expected = fit.Intercept + fit.Slope * point.X;
            if (expected <= 0)
            {
                return double.PositiveInfinity;
            }

            maximum = Math.Max(maximum, Math.Abs(point.Y - expected) / expected);
        }

        return maximum;
    }

    private static void Validate(IReadOnlyList<RobotLinearityPoint> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count < 2 || points.Any(static point =>
                !double.IsFinite(point.X) || point.X <= 0 ||
                !double.IsFinite(point.Y) || point.Y < 0))
        {
            throw new ArgumentOutOfRangeException(nameof(points));
        }
    }
}

internal static partial class RobotLinearitySourceAuditor
{
    private static readonly string[] RuntimeRoots =
    [
        "src/GameSvr/RobotPlay",
        "Robot.Core",
        "src/RobotSvr/Host"
    ];

    [GeneratedRegex(@"new\s+(?:System\.Threading\.)?(?:Thread|Timer)\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex DedicatedThreadOrTimerRegex();

    [GeneratedRegex(@"new\s+(?:System\.Threading\.)?PeriodicTimer\s*\(", RegexOptions.CultureInvariant)]
    private static partial Regex PeriodicTimerRegex();

    [GeneratedRegex(@"\b(?:TMap|MapManager|TUserEngine|TPlayObject|RobotPlayObject)\b", RegexOptions.CultureInvariant)]
    private static partial Regex FullWorldTypeRegex();

    public static RobotLinearitySourceAudit Run()
    {
        string? repositoryRoot = FindRepositoryRoot(Environment.CurrentDirectory)
            ?? FindRepositoryRoot(AppContext.BaseDirectory);
        if (repositoryRoot is null)
        {
            return new RobotLinearitySourceAudit(
                RepositoryRoot: string.Empty,
                RuntimeSourceFileCount: 0,
                DedicatedThreadOrTimerCreationCount: 0,
                FleetSchedulerPeriodicTimerCount: 0,
                ProcessTelemetryPeriodicTimerCount: 0,
                UnexpectedPeriodicTimerFiles: [],
                FullWorldTypeReferenceCount: 0,
                UsesReadOnlyMemoryObservationContract: false,
                Passed: false,
                Failures: ["无法定位 Git 仓库根目录，未完成假人源码结构审计。"]);
        }

        string[] files = RuntimeRoots
            .Select(root => Path.Combine(repositoryRoot, root.Replace('/', Path.DirectorySeparatorChar)))
            .Where(Directory.Exists)
            .SelectMany(static root => Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
            .Where(static file => !IsGeneratedPath(file))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        int dedicatedCreations = 0;
        int fleetTimers = 0;
        int telemetryTimers = 0;
        int fullWorldReferences = 0;
        List<string> unexpectedTimerFiles = [];
        foreach (string file in files)
        {
            string source = File.ReadAllText(file);
            dedicatedCreations += DedicatedThreadOrTimerRegex().Matches(source).Count;
            int periodicTimers = PeriodicTimerRegex().Matches(source).Count;
            string relativePath = NormalizePath(Path.GetRelativePath(repositoryRoot, file));
            if (relativePath.Equals(
                    "src/RobotSvr/Host/ProtocolRobotFleetScheduler.cs",
                    StringComparison.OrdinalIgnoreCase))
            {
                fleetTimers += periodicTimers;
            }
            else if (relativePath.Equals(
                         "src/RobotSvr/Host/ProtocolRobotTelemetryPublisher.cs",
                         StringComparison.OrdinalIgnoreCase))
            {
                telemetryTimers += periodicTimers;
            }
            else if (periodicTimers > 0)
            {
                unexpectedTimerFiles.Add(relativePath);
            }

            if (relativePath.StartsWith("Robot.Core/", StringComparison.OrdinalIgnoreCase)
                || relativePath.StartsWith("src/RobotSvr/Host/", StringComparison.OrdinalIgnoreCase))
            {
                fullWorldReferences += FullWorldTypeRegex().Matches(source).Count;
            }
        }

        string observationPath = Path.Combine(repositoryRoot, "src", "Robot.Core", "RobotObservation.cs");
        bool readOnlyObservation = File.Exists(observationPath)
            && File.ReadAllText(observationPath).Contains(
                "ReadOnlyMemory<RobotVisibleActor> Actors",
                StringComparison.Ordinal)
            && File.ReadAllText(observationPath).Contains(
                "ReadOnlyMemory<RobotVisibleItem> Items",
                StringComparison.Ordinal);
        List<string> failures = [];
        if (dedicatedCreations != 0)
        {
            failures.Add($"假人运行时源码发现 {dedicatedCreations} 处专属 Thread/Timer 创建。");
        }
        if (fleetTimers != 1)
        {
            failures.Add($"Fleet 调度器 PeriodicTimer 创建数为 {fleetTimers}，要求恰好 1。 ");
        }
        if (telemetryTimers != 1)
        {
            failures.Add($"进程级遥测 PeriodicTimer 创建数为 {telemetryTimers}，要求恰好 1。 ");
        }
        if (unexpectedTimerFiles.Count != 0)
        {
            failures.Add("假人运行时出现未登记的 PeriodicTimer：" + string.Join(", ", unexpectedTimerFiles));
        }
        if (fullWorldReferences != 0)
        {
            failures.Add($"src/Robot.Core/RobotSvr 会话源码发现 {fullWorldReferences} 处权威世界类型引用。");
        }
        if (!readOnlyObservation)
        {
            failures.Add("RobotObservation 未保持 ReadOnlyMemory 局部观察契约。");
        }

        return new RobotLinearitySourceAudit(
            repositoryRoot,
            files.Length,
            dedicatedCreations,
            fleetTimers,
            telemetryTimers,
            unexpectedTimerFiles.ToArray(),
            fullWorldReferences,
            readOnlyObservation,
            failures.Count == 0,
            failures.ToArray());
    }

    private static string? FindRepositoryRoot(string startPath)
    {
        var current = new DirectoryInfo(Path.GetFullPath(startPath));
        while (current is not null)
        {
            if (Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return null;
    }

    private static bool IsGeneratedPath(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
        || path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);

    private static string NormalizePath(string path) => path.Replace('\\', '/');
}

internal sealed record RobotLinearityOptions(
    int[] RobotCounts,
    int DecisionsPerRobot,
    int DecisionIntervalMilliseconds,
    int ActionRatePerSecond,
    int TimeoutSeconds,
    string OutputPath)
{
    public static RobotLinearityOptions Default(string outputPath) => new(
        RobotCounts: [1_000, 5_000, 10_000],
        DecisionsPerRobot: 20,
        DecisionIntervalMilliseconds: 50,
        ActionRatePerSecond: 100_000,
        TimeoutSeconds: 180,
        outputPath);
}

internal sealed record RobotLinearityPolicy(
    double MinimumCpuSignalMilliseconds,
    double MaximumCpuPerDecisionGrowthRatio,
    double MaximumManagedRelativeDeviation,
    double MaximumPrivateRelativeDeviation,
    int ExpectedFleetTimerCount,
    int MaximumRuntimePeakThreadDelta,
    int MaximumRuntimeThreadDeltaSpread,
    int MaximumMemoryWorkerThreadDelta)
{
    public static RobotLinearityPolicy Default { get; } = new(
        MinimumCpuSignalMilliseconds: 30,
        MaximumCpuPerDecisionGrowthRatio: 1.35,
        MaximumManagedRelativeDeviation: 0.15,
        MaximumPrivateRelativeDeviation: 0.35,
        ExpectedFleetTimerCount: 1,
        MaximumRuntimePeakThreadDelta: 8,
        MaximumRuntimeThreadDeltaSpread: 4,
        MaximumMemoryWorkerThreadDelta: 2);
}

internal readonly record struct RobotLinearityPoint(double X, double Y);

internal readonly record struct RobotLinearityAffineFit(double Intercept, double Slope);

internal sealed record RobotLinearityCpuWorkerResult(
    int SchemaVersion,
    RobotStaircaseTierResult Tier,
    bool Passed);

internal sealed record RobotLinearityCpuTier(
    int RobotCount,
    long TargetDecisions,
    long ProcessedDecisions,
    double CpuMilliseconds,
    double CpuPercent,
    double ElapsedMilliseconds,
    long AllocatedBytes,
    int ThreadCountBefore,
    int PeakThreadCount,
    int ThreadCountAfter,
    int PeakThreadDelta,
    int SchedulerTimerCount,
    int QueueCapacity,
    int PeakQueueDepth,
    int FinalQueueDepth,
    int ActiveSessionsBeforeShutdown,
    int ActiveSessionsAfterShutdown,
    bool StaircasePassed,
    string[] StaircaseFailedChecks);

internal sealed record RobotLinearityMemoryTier(
    int RobotCount,
    long ManagedBytesBefore,
    long ManagedBytesAfter,
    long ManagedDeltaBytes,
    long PrivateBytesBefore,
    long PrivateBytesAfter,
    long PrivateDeltaBytes,
    int ThreadCountBefore,
    int ThreadCountAfter,
    int ThreadDelta,
    bool WorkerPassed,
    string? Failure);

internal sealed record RobotLinearitySourceAudit(
    string RepositoryRoot,
    int RuntimeSourceFileCount,
    int DedicatedThreadOrTimerCreationCount,
    int FleetSchedulerPeriodicTimerCount,
    int ProcessTelemetryPeriodicTimerCount,
    string[] UnexpectedPeriodicTimerFiles,
    int FullWorldTypeReferenceCount,
    bool UsesReadOnlyMemoryObservationContract,
    bool Passed,
    string[] Failures);

internal sealed record RobotLinearityGateReport(
    int SchemaVersion,
    string SourceRevision,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset CompletedAtUtc,
    EnvironmentMetadata Environment,
    RobotLinearityOptions Options,
    RobotLinearityPolicy Policy,
    IReadOnlyList<RobotLinearityCpuTier> CpuTiers,
    IReadOnlyList<RobotLinearityMemoryTier> MemoryTiers,
    RobotLinearitySourceAudit SourceAudit,
    double CpuMillisecondsPerDecisionSlope,
    double CpuMaximumRelativeDeviation,
    double CpuMaximumPerDecisionGrowthRatio,
    double ManagedBytesPerSessionSlope,
    double ManagedMaximumRelativeDeviation,
    double PrivateBytesPerSessionSlope,
    double PrivateFixedBytesIntercept,
    double PrivateMaximumRelativeDeviation,
    int RuntimeThreadDeltaSpread,
    bool Passed,
    string[] Failures);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(RobotLinearityGateReport))]
[JsonSerializable(typeof(RobotLinearityCpuWorkerResult))]
internal sealed partial class RobotLinearityGateJsonContext : JsonSerializerContext;
