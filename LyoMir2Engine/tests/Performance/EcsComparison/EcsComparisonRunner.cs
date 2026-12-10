using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Performance.EcsComparison;

public sealed class EcsComparisonRunner
{
    private const int Samples = 7;
    private const int WarmupInvocations = 32;
    private const double RepresentativeMaxElapsedRatio = 0.80d;
    private const double RepresentativeSampleMaxElapsedRatio = 0.85d;
    private const int RepresentativeRequiredWinningSamples = 5;
    private const double CachedQueryMaxElapsedRatio = 0.80d;
    private const double ParallelMaxElapsedRatio = 0.85d;
    private const double RetainedManagedBytesMaxRatio = 0.85d;
    private const string RepresentativeOperation = "真实串行阶段批次";
    private const string CachedQueryOperation = "缓存查询";
    private const string ParallelOperation = "受控并行更新";
    private readonly Func<IMonsterEcsCandidate>[] _factories;
    private readonly bool _includeParallel;

    public EcsComparisonRunner(string? candidateFilter = null, bool includeParallel = true)
    {
        Func<IMonsterEcsCandidate>[] allFactories =
#if LYOMIR2_RUNTIME_MODE_COMPARISON
        [
            static () => new LegacyMonsterObjectCandidate(),
            static () => new ChunkEcsCandidate()
        ];
#else
        [
            static () => new LegacyMonsterObjectCandidate(),
            static () => new ChunkEcsCandidate(),
            static () => new ArchEcsCandidate(),
            static () => new DefaultEcsCandidate()
        ];
#endif
        _includeParallel = includeParallel;
        _factories = string.IsNullOrWhiteSpace(candidateFilter)
            ? allFactories
            : allFactories.Where(factory =>
            {
                using IMonsterEcsCandidate candidate = factory();
                return candidateFilter.ToLowerInvariant() switch
                {
                    "legacy" or "object" => candidate is LegacyMonsterObjectCandidate,
                    "chunk" => candidate is ChunkEcsCandidate,
                    "arch" => candidate.Name == "Arch",
                    "default" or "defaultecs" => candidate.Name == "DefaultEcs",
                    _ => candidate.Name.Contains(candidateFilter, StringComparison.OrdinalIgnoreCase)
                };
            }).ToArray();
        if (_factories.Length == 0)
        {
            throw new ArgumentException($"未知 ECS 候选筛选器: {candidateFilter}", nameof(candidateFilter));
        }
    }

    public EcsComparisonReport Run(MonsterWorkload workload)
    {
        int activeCount = workload.Monsters.Count(static seed => seed.Active);
        int parallelism = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));
        ScenarioConfiguration scenario = new(
            Samples,
            SequentialIterations: 32,
            RandomAccessCount: workload.RandomEntityIds.Length,
            StructuralEntityCount: workload.StructuralEntityIds.Length,
            StructuralIterations: 8,
            CachedQueryIterations: 128,
            ParallelIterations: 32,
            Parallelism: parallelism);

        Dictionary<string, string> validationHashes = ValidateCandidates(workload, scenario);
        string[] distinctHashes = validationHashes.Values.Distinct(StringComparer.Ordinal).ToArray();
        if (distinctHashes.Length != 1)
        {
            throw new InvalidOperationException("对象基线与 ECS 候选的最终状态哈希不一致。\n" +
                string.Join(Environment.NewLine, validationHashes.Select(static pair => $"{pair.Key}: {pair.Value}")));
        }

        string expectedHash = distinctHashes[0];

        ValidateParallelCandidates(workload, scenario);
        CandidateDefinition[] definitions = _factories.Select(factory =>
        {
            using IMonsterEcsCandidate metadata = factory();
            return new CandidateDefinition(
                factory,
                metadata.Name,
                metadata.Version,
                LicenseFor(metadata.Name),
                QualitativeFor(metadata.Name));
        }).ToArray();

        Dictionary<string, List<OperationResult>> operationsByCandidate = definitions.ToDictionary(
            static definition => definition.Name,
            static _ => new List<OperationResult>(),
            StringComparer.Ordinal);
        OperationDefinition[] operations =
        [
            new(RepresentativeOperation,
                activeCount * scenario.SequentialIterations + scenario.RandomAccessCount +
                scenario.StructuralEntityCount * scenario.StructuralIterations +
                activeCount * scenario.CachedQueryIterations,
                candidate => RunRepresentativeWorkload(candidate, workload, scenario)),
            new("顺序遍历更新", activeCount * scenario.SequentialIterations,
                candidate => candidate.SequentialUpdate(scenario.SequentialIterations)),
            new("随机实体访问", scenario.RandomAccessCount,
                candidate => candidate.RandomAccess(workload.RandomEntityIds)),
            new("结构变化", scenario.StructuralEntityCount * scenario.StructuralIterations,
                candidate => candidate.StructuralChange(workload.StructuralEntityIds, scenario.StructuralIterations)),
            new(CachedQueryOperation, activeCount * scenario.CachedQueryIterations,
                candidate => candidate.CachedQuery(scenario.CachedQueryIterations))
        ];
        foreach (OperationDefinition operation in operations)
        {
            AppendInterleavedMeasurements(definitions, workload.Monsters, operation, operationsByCandidate);
        }

        if (_includeParallel)
        {
            AppendInterleavedMeasurements(definitions, workload.Monsters,
                new OperationDefinition(ParallelOperation, activeCount * scenario.ParallelIterations,
                    candidate => candidate.ParallelUpdate(scenario.ParallelIterations, scenario.Parallelism)),
                operationsByCandidate);
        }

        List<CandidateResult> candidates = definitions.Select(definition => new CandidateResult(
            definition.Name,
            definition.Version,
            definition.License,
            MeasureRetainedBytes(definition.Factory, workload.Monsters),
            expectedHash,
            operationsByCandidate[definition.Name],
            definition.QualitativeNotes)).ToList();
        ValidateOperationChecksums(candidates);
        PhaseGateResult? phaseGate = EvaluatePhaseGate(candidates, expectedHash, _includeParallel);
        return new EcsComparisonReport(
            DateTimeOffset.Now,
            new EnvironmentInformation(
                RuntimeInformation.FrameworkDescription,
                RuntimeInformation.OSDescription,
                RuntimeInformation.ProcessArchitecture.ToString(),
                Environment.Version.ToString(),
                Environment.ProcessorCount,
                Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER") ?? "unknown",
                GCSettings.IsServerGC,
                RuntimeFeature.IsDynamicCodeSupported,
                RuntimeFeature.IsDynamicCodeCompiled,
                GCSettings.LatencyMode.ToString(),
                Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "default",
                Environment.GetEnvironmentVariable("DOTNET_TieredPGO") ?? "default",
                Environment.GetEnvironmentVariable("DOTNET_ReadyToRun") ?? "default"),
            new InputInformation(
                workload.SourcePath,
                workload.SourceSha256,
                "GBK/CP936（只读解析，源文件未改写）",
                workload.ParsedSpawnRows,
                workload.IgnoredRows,
                workload.Monsters.Count,
                activeCount,
                workload.Monsters.Select(static seed => seed.MapId).Distinct().Count()),
            new ComponentWidthInformation(
                Marshal.SizeOf<MonsterIdentity>(),
                Marshal.SizeOf<MonsterPosition>(),
                Marshal.SizeOf<MonsterVitals>(),
                Marshal.SizeOf<MonsterAiState>(),
                Marshal.SizeOf<MonsterIdentity>() + Marshal.SizeOf<MonsterPosition>() +
                Marshal.SizeOf<MonsterVitals>() + Marshal.SizeOf<MonsterAiState>()),
            scenario,
            WarmupInvocations,
            InterleavedCandidateOrder: true,
            candidates,
            phaseGate);
    }

    public static void WriteReport(string outputPath, EcsComparisonReport report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        JsonSerializerOptions options = new()
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        EcsComparisonJsonContext context = new(options);
        File.WriteAllText(outputPath, JsonSerializer.Serialize(report, context.EcsComparisonReport) + Environment.NewLine,
            new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private Dictionary<string, string> ValidateCandidates(MonsterWorkload workload, ScenarioConfiguration scenario)
    {
        Dictionary<string, string> hashes = new(StringComparer.Ordinal);
        foreach (Func<IMonsterEcsCandidate> factory in _factories)
        {
            using IMonsterEcsCandidate candidate = factory();
            candidate.Reset(workload.Monsters);
            _ = RunRepresentativeWorkload(candidate, workload, scenario);
            MonsterSnapshot[] snapshots = new MonsterSnapshot[workload.Monsters.Count];
            candidate.CopySnapshots(snapshots);
            hashes.Add(candidate.Name, ComputeSnapshotHash(snapshots));
        }

        return hashes;
    }

    private void ValidateParallelCandidates(MonsterWorkload workload, ScenarioConfiguration scenario)
    {
        if (!_includeParallel)
        {
            return;
        }

        Dictionary<string, string> hashes = new(StringComparer.Ordinal);
        foreach (Func<IMonsterEcsCandidate> factory in _factories)
        {
            using IMonsterEcsCandidate candidate = factory();
            candidate.Reset(workload.Monsters);
            _ = candidate.ParallelUpdate(scenario.ParallelIterations, scenario.Parallelism);
            MonsterSnapshot[] snapshots = new MonsterSnapshot[workload.Monsters.Count];
            candidate.CopySnapshots(snapshots);
            hashes.Add(candidate.Name, ComputeSnapshotHash(snapshots));
        }

        if (hashes.Values.Distinct(StringComparer.Ordinal).Count() != 1)
        {
            throw new InvalidOperationException("对象基线与 ECS 候选的并行最终状态哈希不一致。\n" +
                string.Join(Environment.NewLine, hashes.Select(static pair => $"{pair.Key}: {pair.Value}")));
        }
    }

    private static long RunRepresentativeWorkload(
        IMonsterEcsCandidate candidate,
        MonsterWorkload workload,
        ScenarioConfiguration scenario) =>
        candidate.SequentialUpdate(scenario.SequentialIterations) +
        candidate.RandomAccess(workload.RandomEntityIds) +
        candidate.StructuralChange(workload.StructuralEntityIds, scenario.StructuralIterations) +
        candidate.CachedQuery(scenario.CachedQueryIterations);

    private static void AppendInterleavedMeasurements(
        IReadOnlyList<CandidateDefinition> definitions,
        IReadOnlyList<MonsterSeed> seeds,
        OperationDefinition operation,
        IReadOnlyDictionary<string, List<OperationResult>> destination)
    {
        Dictionary<string, double[]> milliseconds = definitions.ToDictionary(
            static definition => definition.Name,
            static _ => new double[Samples],
            StringComparer.Ordinal);
        Dictionary<string, long[]> allocatedBytes = definitions.ToDictionary(
            static definition => definition.Name,
            static _ => new long[Samples],
            StringComparer.Ordinal);
        Dictionary<string, long> checksums = new(StringComparer.Ordinal);

        foreach (CandidateDefinition definition in definitions)
        {
            using IMonsterEcsCandidate candidate = definition.Factory();
            candidate.Reset(seeds);
            for (int invocation = 0; invocation < WarmupInvocations; invocation++)
            {
                _ = operation.Action(candidate);
            }
        }

        Thread.Sleep(10);
        for (int sample = 0; sample < Samples; sample++)
        {
            for (int order = 0; order < definitions.Count; order++)
            {
                CandidateDefinition definition = definitions[(sample + order) % definitions.Count];
                using IMonsterEcsCandidate candidate = definition.Factory();
                candidate.Reset(seeds);
                GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
                long beforeAllocated = GC.GetTotalAllocatedBytes(precise: true);
                Stopwatch stopwatch = Stopwatch.StartNew();
                long sampleChecksum = operation.Action(candidate);
                stopwatch.Stop();
                long afterAllocated = GC.GetTotalAllocatedBytes(precise: true);
                milliseconds[definition.Name][sample] = stopwatch.Elapsed.TotalMilliseconds;
                allocatedBytes[definition.Name][sample] = Math.Max(0, afterAllocated - beforeAllocated);
                if (!checksums.TryAdd(definition.Name, sampleChecksum) && checksums[definition.Name] != sampleChecksum)
                {
                    throw new InvalidOperationException(
                        $"{candidate.Name} 的 {operation.Name} 在样本间不确定。" );
                }
            }
        }

        foreach (CandidateDefinition definition in definitions)
        {
            double[] rawMilliseconds = milliseconds[definition.Name];
            long[] rawAllocatedBytes = allocatedBytes[definition.Name];
            double[] sortedMilliseconds = [.. rawMilliseconds];
            long[] sortedAllocatedBytes = [.. rawAllocatedBytes];
            Array.Sort(sortedMilliseconds);
            Array.Sort(sortedAllocatedBytes);
            double medianMilliseconds = sortedMilliseconds[Samples / 2];
            long medianAllocatedBytes = sortedAllocatedBytes[Samples / 2];
            double operationsPerSecond = operation.OperationsPerSample / (medianMilliseconds / 1_000d);
            destination[definition.Name].Add(new OperationResult(
                operation.Name,
                Samples,
                operation.OperationsPerSample,
                Math.Round(medianMilliseconds, 4),
                Math.Round(sortedMilliseconds[0], 4),
                Math.Round(sortedMilliseconds[^1], 4),
                Math.Round(operationsPerSecond, 2),
                medianAllocatedBytes,
                checksums[definition.Name],
                rawMilliseconds.Select(static value => Math.Round(value, 4)).ToArray()));
        }
    }

    private static long MeasureRetainedBytes(Func<IMonsterEcsCandidate> factory, IReadOnlyList<MonsterSeed> seeds)
    {
        GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
        long before = GC.GetTotalMemory(forceFullCollection: true);
        using IMonsterEcsCandidate candidate = factory();
        candidate.Reset(seeds);
        long after = GC.GetTotalMemory(forceFullCollection: true);
        GC.KeepAlive(candidate);
        return Math.Max(0, after - before);
    }

    private static string ComputeSnapshotHash(ReadOnlySpan<MonsterSnapshot> snapshots)
    {
        using MemoryStream stream = new(snapshots.Length * 96);
        using (BinaryWriter writer = new(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            foreach (ref readonly MonsterSnapshot snapshot in snapshots)
            {
                writer.Write(snapshot.EntityId);
                writer.Write(snapshot.Position.X);
                writer.Write(snapshot.Position.Y);
                writer.Write(snapshot.Position.SpawnX);
                writer.Write(snapshot.Position.SpawnY);
                writer.Write(snapshot.Vitals.Health);
                writer.Write(snapshot.Vitals.MaxHealth);
                writer.Write(snapshot.Vitals.Attack);
                writer.Write(snapshot.Vitals.Defense);
                writer.Write(snapshot.Vitals.MagicDefense);
                writer.Write(snapshot.Vitals.Accuracy);
                writer.Write(snapshot.Vitals.Agility);
                writer.Write(snapshot.Vitals.Level);
                writer.Write(snapshot.Ai.TargetEntityId);
                writer.Write(snapshot.Ai.NextThinkTick);
                writer.Write(snapshot.Ai.NextMoveTick);
                writer.Write(snapshot.Ai.NextAttackTick);
                writer.Write(snapshot.Ai.HomeRange);
                writer.Write(snapshot.Ai.Flags);
                writer.Write(snapshot.Ai.LastDamageTick);
                writer.Write(snapshot.Ai.RandomState);
                writer.Write(snapshot.Active);
            }
        }

        return Convert.ToHexString(SHA256.HashData(stream.GetBuffer().AsSpan(0, checked((int)stream.Length))));
    }
    private static void ValidateOperationChecksums(IReadOnlyList<CandidateResult> candidates)
    {
        foreach (IGrouping<string, OperationResult> operation in candidates
                     .SelectMany(static candidate => candidate.Operations)
                     .GroupBy(static result => result.Operation, StringComparer.Ordinal))
        {
            if (operation.Select(static result => result.Checksum).Distinct().Count() != 1)
            {
                throw new InvalidOperationException($"操作 {operation.Key} 的候选校验和不一致。" );
            }
        }
    }

    private static PhaseGateResult? EvaluatePhaseGate(
        IReadOnlyList<CandidateResult> candidates,
        string expectedHash,
        bool includeParallel)
    {
        CandidateResult? baseline = candidates.FirstOrDefault(
            static candidate => candidate.Name == "旧式可变对象基线");
        CandidateResult? chunk = candidates.FirstOrDefault(
            static candidate => candidate.Name == "自研最小 Archetype/Chunk");
        if (baseline is null || chunk is null)
        {
            return null;
        }

        OperationResult baselineRepresentative = Operation(baseline, RepresentativeOperation);
        OperationResult chunkRepresentative = Operation(chunk, RepresentativeOperation);
        OperationResult baselineQuery = Operation(baseline, CachedQueryOperation);
        OperationResult chunkQuery = Operation(chunk, CachedQueryOperation);
        OperationResult baselineStructural = Operation(baseline, "结构变化");
        OperationResult chunkStructural = Operation(chunk, "结构变化");
        OperationResult? baselineParallel = includeParallel ? Operation(baseline, ParallelOperation) : null;
        OperationResult? chunkParallel = includeParallel ? Operation(chunk, ParallelOperation) : null;

        double representativeRatio = Ratio(chunkRepresentative.MedianMilliseconds,
            baselineRepresentative.MedianMilliseconds);
        double queryRatio = Ratio(chunkQuery.MedianMilliseconds, baselineQuery.MedianMilliseconds);
        double parallelRatio = includeParallel
            ? Ratio(chunkParallel!.MedianMilliseconds, baselineParallel!.MedianMilliseconds)
            : 0;
        double retainedRatio = Ratio(chunk.RetainedManagedBytes, baseline.RetainedManagedBytes);
        int representativeWinningSamples = chunkRepresentative.SampleMilliseconds
            .Zip(baselineRepresentative.SampleMilliseconds,
                static (candidate, oldObject) => candidate <= oldObject * RepresentativeSampleMaxElapsedRatio)
            .Count(static won => won);

        List<string> failures = [];
        if (!string.Equals(baseline.ValidationStateSha256, expectedHash, StringComparison.Ordinal) ||
            !string.Equals(chunk.ValidationStateSha256, expectedHash, StringComparison.Ordinal))
        {
            failures.Add("对象基线与 Chunk 的代表性负载状态哈希不一致。");
        }
        if (representativeRatio > RepresentativeMaxElapsedRatio)
        {
            failures.Add($"代表性串行阶段批次耗时比 {representativeRatio:P2}，未达到至多 {RepresentativeMaxElapsedRatio:P0} 的门槛。");
        }
        if (representativeWinningSamples < RepresentativeRequiredWinningSamples)
        {
            failures.Add($"代表性串行阶段批次仅 {representativeWinningSamples}/{Samples} 个样本达到至多 {RepresentativeSampleMaxElapsedRatio:P0} 的耗时比。");
        }
        if (queryRatio > CachedQueryMaxElapsedRatio)
        {
            failures.Add($"缓存查询耗时比 {queryRatio:P2}，未达到至多 {CachedQueryMaxElapsedRatio:P0} 的门槛。");
        }
        if (includeParallel && parallelRatio > ParallelMaxElapsedRatio)
        {
            failures.Add($"受控并行耗时比 {parallelRatio:P2}，未达到至多 {ParallelMaxElapsedRatio:P0} 的门槛。");
        }
        if (retainedRatio > RetainedManagedBytesMaxRatio)
        {
            failures.Add($"驻留托管内存比 {retainedRatio:P2}，未达到至多 {RetainedManagedBytesMaxRatio:P0} 的门槛。");
        }
        if (chunkRepresentative.MedianAllocatedBytes > baselineRepresentative.MedianAllocatedBytes)
        {
            failures.Add("代表性串行阶段批次产生了高于对象基线的托管分配。");
        }
        if (chunkStructural.MedianAllocatedBytes > baselineStructural.MedianAllocatedBytes)
        {
            failures.Add("结构变化产生了高于对象基线的托管分配。");
        }

        return new PhaseGateResult(
            failures.Count == 0,
            baseline.Name,
            chunk.Name,
            expectedHash,
            Math.Round(representativeRatio, 4),
            RepresentativeMaxElapsedRatio,
            representativeWinningSamples,
            RepresentativeRequiredWinningSamples,
            Samples,
            RepresentativeSampleMaxElapsedRatio,
            Math.Round(queryRatio, 4),
            CachedQueryMaxElapsedRatio,
            includeParallel ? Math.Round(parallelRatio, 4) : null,
            includeParallel ? ParallelMaxElapsedRatio : null,
            Math.Round(retainedRatio, 4),
            RetainedManagedBytesMaxRatio,
            chunkRepresentative.MedianAllocatedBytes,
            chunkStructural.MedianAllocatedBytes,
            failures);
    }

    private static OperationResult Operation(CandidateResult candidate, string name) =>
        candidate.Operations.Single(operation => string.Equals(operation.Operation, name, StringComparison.Ordinal));

    private static double Ratio(double numerator, double denominator) => denominator == 0
        ? double.PositiveInfinity
        : numerator / denominator;

    private sealed record CandidateDefinition(
        Func<IMonsterEcsCandidate> Factory,
        string Name,
        string Version,
        string License,
        IReadOnlyList<string> QualitativeNotes);

    private sealed record OperationDefinition(
        string Name,
        int OperationsPerSample,
        Func<IMonsterEcsCandidate, long> Action);

    private static string LicenseFor(string candidate) => candidate switch
    {
        "旧式可变对象基线" => "项目内旧式对象模型基线",
        "Arch" => "Apache-2.0（Arch 2.1.0 NuGet 包内 Arch.nuspec）",
        "DefaultEcs" => "MIT-0（DefaultEcs 0.17.2 NuGet 包内 DefaultEcs.nuspec）",
        _ => "项目内自研代码"
    };

    private static IReadOnlyList<string> QualitativeFor(string candidate) => candidate switch
    {
        "旧式可变对象基线" =>
        [
            "每怪物一个可变引用对象，热字段与 ECS 候选完全相同；作为保守旧对象遍历基线。",
            "活跃/非活跃列表使用 swap-back，避免故意引入 O(n) 删除来夸大 ECS 优势。",
            "不等同于完整 TMonster 大对象，因此任何性能优势结论均按保守下界解释。"
        ],
        "Arch" =>
        [
            "纯 C#；net8.0 资产可用；包内文档声明支持 AOT。",
            "原生提供 Archetype/Chunk、查询缓存和并行查询；业务通过 IMonsterEcsCandidate 隔离。",
            "调试时需理解 Entity generation、Archetype 迁移与 World 生命周期。"
        ],
        "DefaultEcs" =>
        [
            "纯 C#；netstandard2.1 资产可用于当前 net8.0。",
            "EntitySet 是持续维护的缓存查询；本测试用固定分区 Parallel.For 比较并行访问。",
            "API 简洁，但组件订阅/EntitySet 生命周期和并发写约束需要额外规范。"
        ],
        _ =>
        [
            "无第三方许可和替换风险，数据布局与结构变更完全可控。",
            "PoC 只实现本场景需要的两 Archetype、512 实体 Chunk 和稳定位置表。",
            "维护成本最高；查询组合、generation、命令缓冲、调试工具和 AOT 覆盖均需自行建设。"
        ]
    };
}

public sealed record EcsComparisonReport(
    DateTimeOffset GeneratedAt,
    EnvironmentInformation Environment,
    InputInformation Input,
    ComponentWidthInformation ComponentWidths,
    ScenarioConfiguration Scenario,
    int WarmupInvocations,
    bool InterleavedCandidateOrder,
    IReadOnlyList<CandidateResult> Candidates,
    PhaseGateResult? PhaseGate);

public sealed record EnvironmentInformation(
    string Framework,
    string OperatingSystem,
    string Architecture,
    string RuntimeVersion,
    int LogicalProcessorCount,
    string Processor,
    bool ServerGc,
    bool DynamicCodeSupported,
    bool DynamicCodeCompiled,
    string GcLatencyMode,
    string TieredCompilation,
    string TieredPgo,
    string ReadyToRun);

public sealed record InputInformation(
    string SourcePath,
    string Sha256,
    string Encoding,
    int ParsedSpawnRows,
    int IgnoredRows,
    int MonsterCount,
    int ActiveMonsterCount,
    int DistinctMapCount);

public sealed record ComponentWidthInformation(
    int IdentityBytes,
    int PositionBytes,
    int VitalsBytes,
    int AiStateBytes,
    int TotalHotBytesPerMonster);

public sealed record ScenarioConfiguration(
    int Samples,
    int SequentialIterations,
    int RandomAccessCount,
    int StructuralEntityCount,
    int StructuralIterations,
    int CachedQueryIterations,
    int ParallelIterations,
    int Parallelism);

public sealed record CandidateResult(
    string Name,
    string Version,
    string License,
    long RetainedManagedBytes,
    string ValidationStateSha256,
    IReadOnlyList<OperationResult> Operations,
    IReadOnlyList<string> QualitativeNotes);

public sealed record OperationResult(
    string Operation,
    int Samples,
    int OperationsPerSample,
    double MedianMilliseconds,
    double MinimumMilliseconds,
    double MaximumMilliseconds,
    double OperationsPerSecond,
    long MedianAllocatedBytes,
    long Checksum,
    IReadOnlyList<double> SampleMilliseconds);

public sealed record PhaseGateResult(
    bool Passed,
    string Baseline,
    string Candidate,
    string StateSha256,
    double RepresentativeElapsedRatio,
    double RepresentativeMaxElapsedRatio,
    int RepresentativeWinningSamples,
    int RepresentativeRequiredWinningSamples,
    int TotalSamples,
    double RepresentativeSampleMaxElapsedRatio,
    double CachedQueryElapsedRatio,
    double CachedQueryMaxElapsedRatio,
    double? ParallelElapsedRatio,
    double? ParallelMaxElapsedRatio,
    double RetainedManagedBytesRatio,
    double RetainedManagedBytesMaxRatio,
    long RepresentativeMedianAllocatedBytes,
    long StructuralMedianAllocatedBytes,
    IReadOnlyList<string> Failures);
[JsonSerializable(typeof(EcsComparisonReport))]
internal sealed partial class EcsComparisonJsonContext : JsonSerializerContext;
