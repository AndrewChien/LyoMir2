using System.Buffers;
using System.Diagnostics;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Performance.EcsComparison;

public static class ChunkLayoutBenchmark
{
    private static readonly int[] Capacities = [64, 128, 256, 512, 1024];
    private const int Samples = 9;
    private const int SequentialIterations = 128;
    private const int RandomAccessCount = 500_000;
    private const int RebuildIterations = 32;

    public static ChunkLayoutReport Run(MonsterWorkload workload)
    {
        ArgumentNullException.ThrowIfNull(workload);
        int[] randomEntityIds = BuildRandomEntityIds(workload.Monsters.Count, RandomAccessCount);
        WarmRuntime(workload.Monsters, randomEntityIds);
        List<ChunkLayoutResult> results = [];
        foreach (int capacity in Capacities)
        {
            results.Add(Measure(workload.Monsters, randomEntityIds, capacity, pooled: false));
            results.Add(Measure(workload.Monsters, randomEntityIds, capacity, pooled: true));
        }

        ValidateChecksums(results);
        ChunkLayoutResult[] unpooled = results
            .Where(static result => !result.Pooled && !result.LargestArrayReachesLohThreshold)
            .ToArray();
        double bestHotPathScore = unpooled.Min(HotPathScore);
        int selectedCapacity = unpooled
            .Where(result => HotPathScore(result) <= bestHotPathScore * 1.10d)
            .Min(static result => result.Capacity);
        ChunkLayoutResult selectedUnpooled = unpooled.Single(result => result.Capacity == selectedCapacity);
        ChunkLayoutResult selectedPooled = results.Single(result => result.Capacity == selectedCapacity && result.Pooled);
        bool usePool = selectedPooled.RebuildAllocatedBytes <= selectedUnpooled.RebuildAllocatedBytes / 5 &&
            selectedPooled.SequentialAllocatedBytes == 0 && selectedPooled.RandomAccessAllocatedBytes == 0;
        return new ChunkLayoutReport(
            DateTimeOffset.UtcNow,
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
            workload.SourceSha256,
            workload.Monsters.Count,
            Samples,
            SequentialIterations,
            RandomAccessCount,
            RebuildIterations,
            64,
            85_000,
            selectedCapacity,
            usePool,
            "先在非池化同布局结果中取顺序遍历与随机访问耗时乘积最优值，并在 10% 容差内选择更小容量；池化仅在重建分配至少下降 80% 且稳态操作零分配时启用。",
            results);
    }

    public static void WriteReport(string path, ChunkLayoutReport report)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string json = JsonSerializer.Serialize(report, ChunkLayoutJsonContext.Default.ChunkLayoutReport);
        File.WriteAllText(path, json + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
    }

    private static double HotPathScore(ChunkLayoutResult result) =>
        result.SequentialNanosecondsPerEntity * result.RandomAccessNanosecondsPerOperation;

    private static void WarmRuntime(IReadOnlyList<MonsterSeed> seeds, int[] randomEntityIds)
    {
        for (var iteration = 0; iteration < 40; iteration++)
        {
            using LayoutStore store = new(seeds, 256, pooled: true);
            _ = store.SequentialUpdate(8);
            _ = store.RandomAccess(randomEntityIds.AsSpan(0, Math.Min(32_768, randomEntityIds.Length)));
        }
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static ChunkLayoutResult Measure(
        IReadOnlyList<MonsterSeed> seeds,
        int[] randomEntityIds,
        int capacity,
        bool pooled)
    {
        using (LayoutStore warmup = new(seeds, capacity, pooled))
        {
            _ = warmup.SequentialUpdate(2);
            _ = warmup.RandomAccess(randomEntityIds.AsSpan(0, Math.Min(4096, randomEntityIds.Length)));
        }

        Sample build = Median(Samples, () =>
        {
            using LayoutStore store = new(seeds, capacity, pooled);
            return store.InitializationChecksum;
        });

        Sample sequential = MedianStore(
            Samples, seeds, capacity, pooled,
            store => store.SequentialUpdate(SequentialIterations));

        Sample random = MedianStore(
            Samples, seeds, capacity, pooled,
            store => store.RandomAccess(randomEntityIds));

        Sample rebuild = Median(Samples, () =>
        {
            long checksum = 0;
            for (var iteration = 0; iteration < RebuildIterations; iteration++)
            {
                using LayoutStore store = new(seeds, capacity, pooled);
                checksum += store.InitializationChecksum;
            }
            return checksum;
        });

        int identityBytes = Unsafe.SizeOf<MonsterIdentity>() * capacity;
        int positionBytes = Unsafe.SizeOf<MonsterPosition>() * capacity;
        int vitalsBytes = Unsafe.SizeOf<MonsterVitals>() * capacity;
        int aiBytes = Unsafe.SizeOf<MonsterAiState>() * capacity;
        int largest = Math.Max(Math.Max(identityBytes, positionBytes), Math.Max(vitalsBytes, aiBytes));
        int chunkPayload = checked(identityBytes + positionBytes + vitalsBytes + aiBytes);
        return new ChunkLayoutResult(
            capacity,
            pooled,
            (seeds.Count + capacity - 1) / capacity,
            chunkPayload,
            largest,
            identityBytes % 64 == 0 && positionBytes % 64 == 0 && vitalsBytes % 64 == 0 && aiBytes % 64 == 0,
            largest >= 85_000,
            build.Milliseconds,
            build.AllocatedBytes,
            sequential.Milliseconds,
            sequential.Milliseconds * 1_000_000d / (seeds.Count * SequentialIterations),
            sequential.AllocatedBytes,
            random.Milliseconds,
            random.Milliseconds * 1_000_000d / randomEntityIds.Length,
            random.AllocatedBytes,
            rebuild.Milliseconds,
            rebuild.AllocatedBytes,
            build.Checksum,
            sequential.Checksum,
            random.Checksum,
            rebuild.Checksum);
    }

    private static Sample MedianStore(
        int count,
        IReadOnlyList<MonsterSeed> seeds,
        int capacity,
        bool pooled,
        Func<LayoutStore, long> action)
    {
        Sample[] samples = new Sample[count];
        for (var index = 0; index < count; index++)
        {
            using LayoutStore store = new(seeds, capacity, pooled);
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            long checksum = action(store);
            long elapsed = Stopwatch.GetTimestamp() - started;
            samples[index] = new Sample(
                elapsed * 1000d / Stopwatch.Frequency,
                GC.GetAllocatedBytesForCurrentThread() - before,
                checksum);
        }

        Array.Sort(samples, static (left, right) => left.Milliseconds.CompareTo(right.Milliseconds));
        return samples[count / 2];
    }

    private static Sample Median(int count, Func<long> action)
    {
        Sample[] samples = new Sample[count];
        for (var index = 0; index < count; index++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long started = Stopwatch.GetTimestamp();
            long checksum = action();
            long elapsed = Stopwatch.GetTimestamp() - started;
            samples[index] = new Sample(
                elapsed * 1000d / Stopwatch.Frequency,
                GC.GetAllocatedBytesForCurrentThread() - before,
                checksum);
        }

        Array.Sort(samples, static (left, right) => left.Milliseconds.CompareTo(right.Milliseconds));
        return samples[count / 2];
    }

    private static int[] BuildRandomEntityIds(int entityCount, int count)
    {
        int[] ids = new int[count];
        ulong state = 0x9E3779B97F4A7C15UL;
        for (var index = 0; index < ids.Length; index++)
        {
            state ^= state << 7;
            state ^= state >> 9;
            state ^= state << 8;
            ids[index] = (int)(state % (uint)entityCount);
        }
        return ids;
    }

    private static void ValidateChecksums(IReadOnlyList<ChunkLayoutResult> results)
    {
        if (results.Select(static result => result.BuildChecksum).Distinct().Count() != 1 ||
            results.Select(static result => result.SequentialChecksum).Distinct().Count() != 1 ||
            results.Select(static result => result.RandomAccessChecksum).Distinct().Count() != 1 ||
            results.Select(static result => result.RebuildChecksum).Distinct().Count() != 1)
        {
            throw new InvalidOperationException("Chunk 容量或池化方案产生了不一致的状态校验和。");
        }
    }

    private readonly record struct Sample(double Milliseconds, long AllocatedBytes, long Checksum);

    private sealed class LayoutStore : IDisposable
    {
        private readonly Chunk[] _chunks;
        private readonly int _capacity;
        private readonly bool _pooled;
        private readonly int _count;

        public LayoutStore(IReadOnlyList<MonsterSeed> seeds, int capacity, bool pooled)
        {
            _capacity = capacity;
            _pooled = pooled;
            _count = seeds.Count;
            _chunks = new Chunk[(seeds.Count + capacity - 1) / capacity];
            for (var index = 0; index < _chunks.Length; index++) _chunks[index] = new Chunk(capacity, pooled);

            long checksum = 0;
            foreach (MonsterSeed seed in seeds)
            {
                int chunkIndex = seed.EntityId / capacity;
                int offset = seed.EntityId % capacity;
                Chunk chunk = _chunks[chunkIndex];
                chunk.Identities[offset] = MonsterStateFactory.Identity(seed);
                chunk.Positions[offset] = MonsterStateFactory.Position(seed);
                chunk.Vitals[offset] = MonsterStateFactory.Vitals(seed);
                chunk.Ai[offset] = MonsterStateFactory.Ai(seed);
                checksum += seed.EntityId + seed.MapId + seed.TemplateId;
            }
            InitializationChecksum = checksum;
        }

        public long InitializationChecksum { get; }

        public long SequentialUpdate(int iterations)
        {
            long checksum = 0;
            for (var iteration = 0; iteration < iterations; iteration++)
            {
                for (var slot = 0; slot < _count; slot++)
                {
                    Chunk chunk = _chunks[slot / _capacity];
                    int offset = slot % _capacity;
                    checksum += MonsterStateFactory.Update(
                        ref chunk.Positions[offset], ref chunk.Vitals[offset], ref chunk.Ai[offset]);
                }
            }
            return checksum;
        }

        public long RandomAccess(ReadOnlySpan<int> entityIds)
        {
            long checksum = 0;
            foreach (int entityId in entityIds)
            {
                Chunk chunk = _chunks[entityId / _capacity];
                int offset = entityId % _capacity;
                checksum += MonsterStateFactory.RandomUpdate(
                    ref chunk.Positions[offset], ref chunk.Ai[offset], entityId);
            }
            return checksum;
        }

        public void Dispose()
        {
            if (!_pooled) return;
            foreach (Chunk chunk in _chunks) chunk.Return();
        }
    }

    private sealed class Chunk
    {
        private readonly bool _pooled;

        public Chunk(int capacity, bool pooled)
        {
            _pooled = pooled;
            Identities = pooled ? ArrayPool<MonsterIdentity>.Shared.Rent(capacity) : new MonsterIdentity[capacity];
            Positions = pooled ? ArrayPool<MonsterPosition>.Shared.Rent(capacity) : new MonsterPosition[capacity];
            Vitals = pooled ? ArrayPool<MonsterVitals>.Shared.Rent(capacity) : new MonsterVitals[capacity];
            Ai = pooled ? ArrayPool<MonsterAiState>.Shared.Rent(capacity) : new MonsterAiState[capacity];
        }

        public MonsterIdentity[] Identities { get; }
        public MonsterPosition[] Positions { get; }
        public MonsterVitals[] Vitals { get; }
        public MonsterAiState[] Ai { get; }

        public void Return()
        {
            if (!_pooled) return;
            ArrayPool<MonsterIdentity>.Shared.Return(Identities, clearArray: false);
            ArrayPool<MonsterPosition>.Shared.Return(Positions, clearArray: false);
            ArrayPool<MonsterVitals>.Shared.Return(Vitals, clearArray: false);
            ArrayPool<MonsterAiState>.Shared.Return(Ai, clearArray: false);
        }
    }
}

public sealed record ChunkLayoutReport(
    DateTimeOffset GeneratedAt,
    EnvironmentInformation Environment,
    string InputSha256,
    int MonsterCount,
    int Samples,
    int SequentialIterations,
    int RandomAccessCount,
    int RebuildIterations,
    int CacheLineBytes,
    int LohThresholdBytes,
    int SelectedCapacity,
    bool SelectedPooled,
    string SelectionRule,
    IReadOnlyList<ChunkLayoutResult> Results);

public sealed record ChunkLayoutResult(
    int Capacity,
    bool Pooled,
    int ChunkCount,
    int ChunkPayloadBytes,
    int LargestArrayPayloadBytes,
    bool ComponentPayloadsAreCacheLineMultiples,
    bool LargestArrayReachesLohThreshold,
    double BuildMedianMilliseconds,
    long BuildAllocatedBytes,
    double SequentialMedianMilliseconds,
    double SequentialNanosecondsPerEntity,
    long SequentialAllocatedBytes,
    double RandomAccessMedianMilliseconds,
    double RandomAccessNanosecondsPerOperation,
    long RandomAccessAllocatedBytes,
    double RebuildMedianMilliseconds,
    long RebuildAllocatedBytes,
    long BuildChecksum,
    long SequentialChecksum,
    long RandomAccessChecksum,
    long RebuildChecksum);

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(ChunkLayoutReport))]
internal sealed partial class ChunkLayoutJsonContext : JsonSerializerContext;
