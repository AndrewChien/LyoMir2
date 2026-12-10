using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using GameSvr.Simulation;

namespace Performance.SpatialIndexComparison;

internal static class Program
{
    private const int CellSize = 8;
    private const int QueryRadius = 12;
    private const int QueryIterations = 20_000;
    private const int MoveIterations = 20_000;
    private const int Samples = 7;

    private static int Main(string[] args)
    {
        try
        {
            string root = FindRepositoryRoot();
            string input = Path.GetFullPath(GetOption(args, "--input") ?? Path.Combine(root, "src", "GameSvr", "DataAssets", "Envir", "MonGen.txt"));
            string output = Path.GetFullPath(GetOption(args, "--output") ?? Path.Combine(root, "tests", "Performance", "Baselines", "spatial-index-20260712.json"));
            Workload workload = Load(input);
            var factories = new (string Name, Func<ISpatialCandidate> Create)[]
            {
                ("uniform-grid-intrusive", () => new UniformGridCandidate(workload.Entities.Count, CellSize)),
                ("chunked-bitmap", () => new ChunkedBitmapCandidate(workload.Entities.Count, CellSize)),
                ("sparse-hash-set", () => new SparseHashSetCandidate(workload.Entities.Count, CellSize))
            };

            List<CandidateReport> candidates = new(factories.Length);
            QueryDigest? expected = null;
            foreach ((string name, Func<ISpatialCandidate> create) in factories)
            {
                CandidateReport report = MeasureCandidate(name, create, workload);
                expected ??= report.Validation;
                if (report.Validation != expected.Value)
                {
                    throw new InvalidOperationException($"{name} 查询结果与首个候选不一致: {report.Validation} != {expected.Value}");
                }

                candidates.Add(report);
                Console.WriteLine($"{name,-24} build={report.Build.MedianMilliseconds,8:N3}ms query={report.Query.MedianMilliseconds,8:N3}ms move={report.Move.MedianMilliseconds,8:N3}ms alloc(query)={report.Query.MedianAllocatedBytes:N0} retained={report.RetainedManagedBytes:N0}");
            }

            var result = new ComparisonReport(
                DateTimeOffset.UtcNow,
                Environment.MachineName,
                Environment.Version.ToString(),
                System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                input,
                workload.SourceSha256,
                workload.Entities.Count,
                workload.MapCount,
                CellSize,
                QueryRadius,
                QueryIterations,
                MoveIterations,
                candidates);
            Directory.CreateDirectory(Path.GetDirectoryName(output)!);
            File.WriteAllText(output, JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            Console.WriteLine($"结果已写入: {output}");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static CandidateReport MeasureCandidate(string name, Func<ISpatialCandidate> create, Workload workload)
    {
        Measurement build = Measure(() =>
        {
            using ISpatialCandidate candidate = create();
            Populate(candidate, workload.Entities);
            return candidate.Count;
        });
        long retainedManagedBytes = MeasureRetainedBytes(create, workload.Entities);

        QueryDigest validation;
        Measurement query;
        using (ISpatialCandidate candidate = create())
        {
            Populate(candidate, workload.Entities);
            validation = RunQueries(candidate, workload, QueryIterations);
            query = Measure(() => RunQueries(candidate, workload, QueryIterations).Count);
        }

        Measurement move;
        using (ISpatialCandidate candidate = create())
        {
            Populate(candidate, workload.Entities);
            move = Measure(() => RunMoves(candidate, workload, MoveIterations));
        }

        return new CandidateReport(name, build, query, move, retainedManagedBytes, validation);
    }

    private static long MeasureRetainedBytes(Func<ISpatialCandidate> create, IReadOnlyList<Seed> entities)
    {
        using (ISpatialCandidate warmup = create()) Populate(warmup, entities);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        long before = GC.GetTotalMemory(true);
        using ISpatialCandidate candidate = create();
        Populate(candidate, entities);
        long after = GC.GetTotalMemory(true);
        GC.KeepAlive(candidate);
        return Math.Max(0, after - before);
    }

    private static Measurement Measure(Func<long> action)
    {
        action();
        var elapsed = new double[Samples];
        var allocated = new long[Samples];
        long checksum = 0;
        for (int sample = 0; sample < Samples; sample++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            checksum ^= action();
            elapsed[sample] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocated[sample] = GC.GetAllocatedBytesForCurrentThread() - before;
        }

        Array.Sort(elapsed);
        Array.Sort(allocated);
        GC.KeepAlive(checksum);
        return new Measurement(elapsed[Samples / 2], allocated[Samples / 2]);
    }

    private static void Populate(ISpatialCandidate candidate, IReadOnlyList<Seed> entities)
    {
        for (int i = 0; i < entities.Count; i++)
        {
            candidate.Add(entities[i]);
        }
    }

    private static QueryDigest RunQueries(ISpatialCandidate candidate, Workload workload, int iterations)
    {
        long count = 0;
        ulong hash = 0;
        IReadOnlyList<Seed> entities = workload.Entities;
        for (int i = 0; i < iterations; i++)
        {
            Seed center = entities[workload.QueryIds[i % workload.QueryIds.Length]];
            QueryDigest digest = candidate.Query(center.MapId, center.X, center.Y, QueryRadius);
            count += digest.Count;
            hash ^= RotateLeft(digest.Hash, i & 63);
        }

        return new QueryDigest(count, hash);
    }

    private static long RunMoves(ISpatialCandidate candidate, Workload workload, int iterations)
    {
        long checksum = 0;
        IReadOnlyList<Seed> entities = workload.Entities;
        for (int i = 0; i < iterations; i++)
        {
            int id = workload.MoveIds[i % workload.MoveIds.Length];
            Seed seed = entities[id];
            int phase = (i / workload.MoveIds.Length) & 1;
            int x = seed.X + phase;
            int y = seed.Y - phase;
            candidate.Move(id, seed.MapId, x, y);
            checksum += x * 31L + y;
        }

        return checksum;
    }

    private static Workload Load(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string text = Encoding.GetEncoding(936, EncoderFallback.ExceptionFallback, DecoderFallback.ExceptionFallback).GetString(bytes);
        var mapIds = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        List<Seed> entities = new(32_768);
        foreach (string raw in text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string line = raw.Trim();
            if (line.Length == 0 || line[0] == ';') continue;
            string[] fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (fields.Length < 7 || !int.TryParse(fields[1], out int x) || !int.TryParse(fields[2], out int y) || !int.TryParse(fields[4], out int range) || !int.TryParse(fields[5], out int count)) continue;
            if (!mapIds.TryGetValue(fields[0], out int mapId)) mapIds.Add(fields[0], mapId = mapIds.Count + 1);
            for (int sequence = 0; sequence < Math.Max(0, count); sequence++)
            {
                int id = entities.Count;
                entities.Add(new Seed(id, mapId, x + Offset(id, range, 0), y + Offset(id, range, 1)));
            }
        }

        if (entities.Count == 0) throw new InvalidDataException("MonGen.txt 未解析到实体。");
        int[] queryIds = CreateIds(65_536, entities.Count, 0x20260712u);
        int[] moveIds = CreateIds(Math.Max(1, entities.Count / 10), entities.Count, 0x51A71A1u);
        return new Workload(entities, queryIds, moveIds, mapIds.Count, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    private static int[] CreateIds(int count, int maximum, uint state)
    {
        int[] ids = new int[count];
        for (int i = 0; i < ids.Length; i++)
        {
            state = unchecked(state * 1_664_525u + 1_013_904_223u);
            ids[i] = (int)(state % (uint)maximum);
        }
        return ids;
    }

    private static int Offset(int id, int range, int axis)
    {
        if (range <= 0) return 0;
        uint mixed = unchecked((uint)(id * 1_103_515_245 + axis * 12_345));
        return (int)(mixed % (uint)(range * 2 + 1)) - range;
    }

    private static ulong Mix(int id)
    {
        ulong value = unchecked((uint)id) + 0x9E3779B97F4A7C15UL;
        value = (value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL;
        value = (value ^ (value >> 27)) * 0x94D049BB133111EBUL;
        return value ^ (value >> 31);
    }

    private static ulong RotateLeft(ulong value, int offset) => BitOperations.RotateLeft(value, offset);

    private static int FloorDivide(int value, int divisor)
    {
        int quotient = value / divisor;
        if (value % divisor < 0) quotient--;
        return quotient;
    }

    private static string? GetOption(IReadOnlyList<string> args, string name)
    {
        for (int i = 0; i < args.Count - 1; i++) if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return null;
    }

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(Environment.CurrentDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln"))) return directory.FullName;
            directory = directory.Parent;
        }
        throw new DirectoryNotFoundException("无法定位 LyoMir2.sln。");
    }

    private interface ISpatialCandidate : IDisposable
    {
        int Count { get; }
        void Add(Seed seed);
        void Move(int id, int mapId, int x, int y);
        QueryDigest Query(int mapId, int x, int y, int radius);
    }

    private sealed class UniformGridCandidate : ISpatialCandidate
    {
        private readonly UniformGridSpatialIndex _index;
        private readonly SpatialEntry[] _buffer;
        public UniformGridCandidate(int capacity, int cellSize) { _index = new(capacity, cellSize); _buffer = new SpatialEntry[capacity]; }
        public int Count => _index.Count;
        public void Add(Seed seed) => _index.TryAdd(new SpatialEntry(new EntityId(seed.Id, 1), seed.Id, seed.MapId, seed.X, seed.Y, SpatialLayer.Monster));
        public void Move(int id, int mapId, int x, int y) => _index.TryUpdate(new EntityId(id, 1), mapId, x, y, SpatialLayer.Monster);
        public QueryDigest Query(int mapId, int x, int y, int radius)
        {
            SpatialQueryResult result = _index.Query(new SpatialQuery(mapId, x, y, radius, SpatialLayer.Monster), _buffer);
            ulong hash = 0;
            for (int i = 0; i < result.WrittenCount; i++) hash ^= Mix(_buffer[i].ExternalObjectId);
            return new QueryDigest(result.MatchedCount, hash);
        }
        public void Dispose() { }
    }

    private abstract class BucketCandidate : ISpatialCandidate
    {
        protected readonly int CellSize;
        protected readonly Seed[] Entries;
        protected readonly bool[] Present;
        private readonly int[] _queryBuffer;
        protected BucketCandidate(int capacity, int cellSize) { CellSize = cellSize; Entries = new Seed[capacity]; Present = new bool[capacity]; _queryBuffer = new int[capacity]; }
        public int Count { get; protected set; }
        public void Add(Seed seed) { Entries[seed.Id] = seed; Present[seed.Id] = true; AddToCell(seed.Id, Cell(seed.MapId, seed.X, seed.Y)); Count++; }
        public void Move(int id, int mapId, int x, int y)
        {
            Seed old = Entries[id]; CellKey oldCell = Cell(old.MapId, old.X, old.Y); CellKey newCell = Cell(mapId, x, y);
            if (oldCell != newCell) { RemoveFromCell(id, oldCell); AddToCell(id, newCell); }
            Entries[id] = old with { MapId = mapId, X = x, Y = y };
        }
        public QueryDigest Query(int mapId, int x, int y, int radius)
        {
            int minX = FloorDivide(x - radius, CellSize), maxX = FloorDivide(x + radius, CellSize);
            int minY = FloorDivide(y - radius, CellSize), maxY = FloorDivide(y + radius, CellSize);
            long radiusSquared = (long)radius * radius;
            int count = 0;
            for (int cy = minY; cy <= maxY; cy++) for (int cx = minX; cx <= maxX; cx++) VisitCell(new CellKey(mapId, cx, cy), x, y, radiusSquared, ref count);
            ulong hash = 0;
            for (int i = 0; i < count; i++) hash ^= Mix(_queryBuffer[i]);
            return new QueryDigest(count, hash);
        }
        protected CellKey Cell(int mapId, int x, int y) => new(mapId, FloorDivide(x, CellSize), FloorDivide(y, CellSize));
        protected void Accumulate(int id, int x, int y, long radiusSquared, ref int count)
        {
            Seed entry = Entries[id]; long dx = (long)entry.X - x, dy = (long)entry.Y - y;
            if (dx * dx + dy * dy <= radiusSquared) _queryBuffer[count++] = id;
        }
        protected abstract void AddToCell(int id, CellKey cell);
        protected abstract void RemoveFromCell(int id, CellKey cell);
        protected abstract void VisitCell(CellKey cell, int x, int y, long radiusSquared, ref int count);
        public virtual void Dispose() { }
    }

    private sealed class SparseHashSetCandidate : BucketCandidate
    {
        private readonly Dictionary<CellKey, HashSet<int>> _cells;
        public SparseHashSetCandidate(int capacity, int cellSize) : base(capacity, cellSize) => _cells = new(capacity / 4);
        protected override void AddToCell(int id, CellKey cell) { if (!_cells.TryGetValue(cell, out HashSet<int>? ids)) _cells.Add(cell, ids = new()); ids.Add(id); }
        protected override void RemoveFromCell(int id, CellKey cell) { HashSet<int> ids = _cells[cell]; ids.Remove(id); if (ids.Count == 0) _cells.Remove(cell); }
        protected override void VisitCell(CellKey cell, int x, int y, long radiusSquared, ref int count)
        { if (_cells.TryGetValue(cell, out HashSet<int>? ids)) foreach (int id in ids) Accumulate(id, x, y, radiusSquared, ref count); }
    }

    private sealed class ChunkedBitmapCandidate : BucketCandidate
    {
        private readonly Dictionary<CellKey, Dictionary<int, ulong>> _cells;
        public ChunkedBitmapCandidate(int capacity, int cellSize) : base(capacity, cellSize) => _cells = new(capacity / 4);
        protected override void AddToCell(int id, CellKey cell)
        {
            if (!_cells.TryGetValue(cell, out Dictionary<int, ulong>? blocks)) _cells.Add(cell, blocks = new());
            int block = id >> 6; blocks[block] = blocks.GetValueOrDefault(block) | (1UL << (id & 63));
        }
        protected override void RemoveFromCell(int id, CellKey cell)
        {
            Dictionary<int, ulong> blocks = _cells[cell]; int block = id >> 6; ulong bits = blocks[block] & ~(1UL << (id & 63));
            if (bits == 0) blocks.Remove(block); else blocks[block] = bits;
            if (blocks.Count == 0) _cells.Remove(cell);
        }
        protected override void VisitCell(CellKey cell, int x, int y, long radiusSquared, ref int count)
        {
            if (!_cells.TryGetValue(cell, out Dictionary<int, ulong>? blocks)) return;
            foreach ((int block, ulong storedBits) in blocks)
            {
                ulong bits = storedBits;
                while (bits != 0)
                {
                    int bit = BitOperations.TrailingZeroCount(bits); int id = (block << 6) + bit;
                    Accumulate(id, x, y, radiusSquared, ref count); bits &= bits - 1;
                }
            }
        }
    }

    private readonly record struct Seed(int Id, int MapId, int X, int Y);
    private readonly record struct CellKey(int MapId, int X, int Y);
    private readonly record struct Workload(IReadOnlyList<Seed> Entities, int[] QueryIds, int[] MoveIds, int MapCount, string SourceSha256);
    private readonly record struct QueryDigest(long Count, ulong Hash);
    private sealed record Measurement(double MedianMilliseconds, long MedianAllocatedBytes);
    private sealed record CandidateReport(string Name, Measurement Build, Measurement Query, Measurement Move, long RetainedManagedBytes, QueryDigest Validation);
    private sealed record ComparisonReport(DateTimeOffset CapturedAtUtc, string MachineName, string RuntimeVersion, string Framework, string OperatingSystem, string InputPath, string InputSha256, int EntityCount, int MapCount, int CellSize, int QueryRadius, int QueryIterations, int MoveIterations, IReadOnlyList<CandidateReport> Candidates);
}
