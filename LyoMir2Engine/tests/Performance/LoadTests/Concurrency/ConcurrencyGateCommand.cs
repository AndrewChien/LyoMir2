using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Performance.LoadTests.Concurrency;

internal static class ConcurrencyGateCommand
{
    public static int Run(string[] args)
    {
        if (!args.Contains("--concurrency-gate", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string outputPath = ReadOption(args, "--output")
            ?? Path.Combine("Performance", "Results", "phase9-concurrency-gate-latest.json");
        ConcurrencyGateOptions defaults = ConcurrencyGateOptions.Default(outputPath);
        var options = defaults with
        {
            WorkerCount = ReadPositiveInt(args, "--workers") ?? defaults.WorkerCount,
            ContentionIterationsPerThread = ReadPositiveInt(args, "--contention-iterations")
                ?? defaults.ContentionIterationsPerThread,
            PoolIterationsPerThread = ReadPositiveInt(args, "--pool-iterations")
                ?? defaults.PoolIterationsPerThread,
            ExecutorIterationsPerThread = ReadPositiveInt(args, "--executor-iterations")
                ?? defaults.ExecutorIterationsPerThread,
            Trials = ReadPositiveInt(args, "--trials") ?? defaults.Trials,
            TimeoutSeconds = ReadPositiveInt(args, "--timeout-seconds") ?? defaults.TimeoutSeconds
        };

        Validate(options);
        var runner = new ConcurrencyGateRunner();
        ConcurrencyGateReport report = runner.Run(options);
        string fullOutputPath = Path.GetFullPath(options.OutputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath) ?? Environment.CurrentDirectory);
        string json = JsonSerializer.Serialize(
            report,
            ConcurrencyGateReport.ConcurrencyGateJsonContext.Default.ConcurrencyGateReport);
        File.WriteAllText(
            fullOutputPath,
            json + Environment.NewLine,
            new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

        Console.WriteLine(
            $"锁竞争中位数: legacy={report.LockContention.LegacyMedianContentions:F0}, " +
            $"current={report.LockContention.CurrentMedianContentions:F0}, " +
            $"reduction={report.LockContention.ContentionReductionPercent:F2}%");
        Console.WriteLine(
            $"稳定性: executor={report.SerialExecutor.Passed}, pools={report.ObjectPools.Passed}, " +
            $"pathWorker={report.PathWorker.Passed}, ownership={report.OwnershipBoundaries.Passed}, " +
            $"lockDiagnostics={report.LockDiagnostics.Passed}");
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

    private static void Validate(ConcurrencyGateOptions options)
    {
        if (options.WorkerCount < 2 || options.WorkerCount > 64)
        {
            throw new ArgumentOutOfRangeException("--workers", "workers 必须在 2..64 范围内。");
        }

        if (options.Trials > 9)
        {
            throw new ArgumentOutOfRangeException("--trials", "trials 必须在 1..9 范围内。");
        }

        if (options.TimeoutSeconds > 600)
        {
            throw new ArgumentOutOfRangeException("--timeout-seconds", "timeout-seconds 必须在 1..600 范围内。");
        }
    }

    private static string? ReadOption(string[] args, string name)
    {
        int index = Array.FindIndex(args, item => item.Equals(name, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }

    private static int? ReadPositiveInt(string[] args, string name)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return null;
        }

        if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int parsed) || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }

        return parsed;
    }
}
