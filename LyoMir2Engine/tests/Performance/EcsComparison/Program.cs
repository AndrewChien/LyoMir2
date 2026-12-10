namespace Performance.EcsComparison;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            if (HasFlag(args, "--startup-probe"))
            {
                Console.WriteLine("RUNTIME_MODE_STARTUP_READY");
                return 0;
            }

            string root = FindRepositoryRoot();
            string input = Path.GetFullPath(GetOption(args, "--input") ??
                Path.Combine(root, "src", "GameSvr", "DataAssets", "Envir", "MonGen.txt"));
            bool chunkLayout = HasFlag(args, "--chunk-layout");
            string output = Path.GetFullPath(GetOption(args, "--output") ??
                Path.Combine(root, "tests", "Performance", "Baselines",
                    chunkLayout ? "ecs-chunk-layout-20260712.json" : "ecs-candidates-20260712.json"));

            Console.WriteLine($"读取真实怪物数据: {input}");
            MonsterWorkload workload = MonsterWorkloadLoader.Load(input);
            Console.WriteLine($"生成行={workload.ParsedSpawnRows}, 忽略行={workload.IgnoredRows}, 怪物={workload.Monsters.Count}");
            if (chunkLayout)
            {
                ChunkLayoutReport layoutReport = ChunkLayoutBenchmark.Run(workload);
                ChunkLayoutBenchmark.WriteReport(output, layoutReport);
                foreach (ChunkLayoutResult result in layoutReport.Results)
                {
                    Console.WriteLine($"capacity={result.Capacity,4} pooled={result.Pooled,-5} " +
                        $"seq={result.SequentialNanosecondsPerEntity,8:N2} ns/entity " +
                        $"random={result.RandomAccessNanosecondsPerOperation,8:N2} ns/op " +
                        $"rebuild-alloc={result.RebuildAllocatedBytes,12:N0}");
                }
                Console.WriteLine($"选择 capacity={layoutReport.SelectedCapacity}, pooled={layoutReport.SelectedPooled}");
                Console.WriteLine($"结果已写入: {output}");
                return 0;
            }

            string? candidateFilter = GetOption(args, "--candidate");
            EcsComparisonReport report = new EcsComparisonRunner(candidateFilter, includeParallel: !HasFlag(args, "--skip-parallel")).Run(workload);
            EcsComparisonRunner.WriteReport(output, report);

            foreach (CandidateResult candidate in report.Candidates)
            {
                Console.WriteLine($"\n[{candidate.Name}] retained={candidate.RetainedManagedBytes:N0} bytes, hash={candidate.ValidationStateSha256}");
                foreach (OperationResult operation in candidate.Operations)
                {
                    Console.WriteLine($"  {operation.Operation,-10} {operation.MedianMilliseconds,10:N4} ms  {operation.OperationsPerSecond,14:N0} ops/s  alloc={operation.MedianAllocatedBytes:N0}");
                }
            }

            if (report.PhaseGate is { } phaseGate)
            {
                Console.WriteLine($"\nPhase 4 门禁: {(phaseGate.Passed ? "通过" : "失败")}" +
                    $"，代表性批次比={phaseGate.RepresentativeElapsedRatio:P2}" +
                    $"，胜出样本={phaseGate.RepresentativeWinningSamples}/{phaseGate.TotalSamples}" +
                    $"，查询比={phaseGate.CachedQueryElapsedRatio:P2}" +
                    $"，并行比={(phaseGate.ParallelElapsedRatio is double ratio ? ratio.ToString("P2") : "未执行")}" +
                    $"，内存比={phaseGate.RetainedManagedBytesRatio:P2}");
                foreach (string failure in phaseGate.Failures)
                {
                    Console.WriteLine($"  门禁失败: {failure}");
                }
            }

            Console.WriteLine($"\n结果已写入: {Path.GetFullPath(output)}");
            if (HasFlag(args, "--assert-phase-gate") && report.PhaseGate?.Passed != true)
            {
                return 2;
            }

            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static bool HasFlag(IReadOnlyList<string> args, string name) =>
        args.Any(argument => string.Equals(argument, name, StringComparison.OrdinalIgnoreCase));
    private static string? GetOption(IReadOnlyList<string> args, string name)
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

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        directory = new DirectoryInfo(Environment.CurrentDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("无法定位包含 LyoMir2.sln 的仓库根目录。");
    }
}
