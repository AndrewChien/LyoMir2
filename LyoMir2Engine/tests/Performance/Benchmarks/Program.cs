using BenchmarkDotNet.Running;

namespace Performance.Benchmarks;

internal static class Program
{
    private static void Main(string[] args)
    {
        if (args.Contains("--source-generator-evaluation", StringComparer.OrdinalIgnoreCase))
        {
            string output = ReadOption(args, "--output") ??
                Path.Combine("Performance", "Results", "source-generator-evaluation-20260714.json");
            SourceGeneratorEvaluationReport report = SourceGeneratorEvaluation.Run();
            SourceGeneratorEvaluation.WriteReport(output, report);
            Console.WriteLine($"Source Generator evaluation: {Path.GetFullPath(output)}");
            foreach (SourceGeneratorBenchmarkResult benchmark in report.Benchmarks)
            {
                string methods = string.Join(", ", benchmark.Methods.Select(method =>
                    $"{method.Method}={method.SpeedupVsBaseline:F2}x/{method.AllocatedBytesPerOperation:F2}B"));
                Console.WriteLine($"{benchmark.Id}: {methods}");
            }
            return;
        }

        if (args.Contains("--vector-evaluation", StringComparer.OrdinalIgnoreCase))
        {
            string output = ReadOption(args, "--output") ??
                Path.Combine("Performance", "Results", "vectorization-evaluation-20260714.json");
            VectorizationEvaluationReport report = VectorizationEvaluation.Run();
            VectorizationEvaluation.WriteReport(output, report);
            Console.WriteLine($"Vectorization evaluation: {Path.GetFullPath(output)}");
            foreach (VectorizationScenarioResult scenario in report.Scenarios)
            {
                VectorizationSizeResult productionSize = scenario.Sizes.Single(size => size.Count == 512);
                string speedups = string.Join(", ", productionSize.Methods
                    .Where(method => method.Supported)
                    .Select(method => $"{method.Method}={method.SpeedupVsScalar:F2}x"));
                Console.WriteLine($"{scenario.Id} count=512: {speedups}");
            }
            return;
        }

        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }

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
}
