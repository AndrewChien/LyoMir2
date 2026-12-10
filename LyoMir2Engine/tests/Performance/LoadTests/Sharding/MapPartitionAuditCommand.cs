using System.Buffers.Binary;
using System.Text.Json;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.LoadTests.Sharding;

internal static class MapPartitionAuditCommand
{
    public static int Run(string[] args)
    {
        if (!args.Contains("--map-partition-audit", StringComparer.OrdinalIgnoreCase))
        {
            return -1;
        }

        string mapDirectory = ReadOption(args, "--map-dir")
            ?? throw new ArgumentException("--map-partition-audit 需要 --map-dir。", nameof(args));
        string output = ReadOption(args, "--output")
            ?? Path.Combine("Performance", "Results", "map-partition-audit.json");
        int assumedEntities = ReadNonNegativeInt(args, "--assumed-entities", 0);
        long assumedTickP99Microseconds = ReadNonNegativeLong(args, "--assumed-tick-p99-us", 0);
        var defaults = MapShardPartitionOptions.FromEnvironment();
        var options = new MapShardPartitionOptions(
            ReadPositiveLong(args, "--region-min-cells", defaults.RegionEvaluationMinimumCells),
            ReadPositiveInt(args, "--region-min-entities", defaults.RegionEvaluationMinimumEntities),
            TimeSpan.FromTicks(checked(
                ReadPositiveLong(
                    args,
                    "--region-min-tick-p99-us",
                    defaults.RegionEvaluationMinimumTickP99.Ticks / (TimeSpan.TicksPerMillisecond / 1000))
                * (TimeSpan.TicksPerMillisecond / 1000))),
            ReadPositiveInt(args, "--region-size", defaults.RegionSize),
            ReadPositiveInt(args, "--ghost-margin", defaults.GhostMargin));
        options.Validate();

        string fullMapDirectory = Path.GetFullPath(mapDirectory);
        if (!Directory.Exists(fullMapDirectory))
        {
            throw new DirectoryNotFoundException(fullMapDirectory);
        }

        var load = new MapShardLoadSample(
            assumedEntities,
            TimeSpan.FromTicks(checked(
                assumedTickP99Microseconds * (TimeSpan.TicksPerMillisecond / 1000))));
        var maps = new List<MapPartitionAuditMap>();
        int invalidFiles = 0;
        foreach (string file in Directory.EnumerateFiles(fullMapDirectory, "*.map", SearchOption.TopDirectoryOnly)
                     .OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            if (!TryReadDimensions(file, out short width, out short height))
            {
                invalidFiles++;
                continue;
            }

            var map = new Envirnoment
            {
                sMapName = Path.GetFileNameWithoutExtension(file),
                wWidth = width,
                wHeight = height
            };
            MapShardPartitionPlan plan = MapShardPartitionPolicy.Evaluate(map, load, options);
            maps.Add(new MapPartitionAuditMap(
                Path.GetFileName(file),
                width,
                height,
                plan.CellCount,
                plan.Descriptor.ShardId,
                plan.RegionStatus.ToString(),
                plan.RegionColumns,
                plan.RegionRows,
                plan.GhostMargin,
                plan.GhostRequirements.ToString(),
                plan.RegionExecutionReady,
                plan.Reason));
        }

        MapPartitionAuditMap[] ordered = maps
            .OrderByDescending(map => map.CellCount)
            .ThenBy(map => map.FileName, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var report = new MapPartitionAuditReport(
            DateTimeOffset.UtcNow,
            fullMapDirectory,
            ordered.Length,
            invalidFiles,
            ordered.Count(map => map.RegionStatus != RegionShardEvaluationStatus.NotRequired.ToString()),
            ordered.Count(map => map.RegionStatus == RegionShardEvaluationStatus.CandidateBlockedByGhostBoundary.ToString()),
            assumedEntities,
            assumedTickP99Microseconds,
            options.RegionEvaluationMinimumCells,
            options.RegionEvaluationMinimumEntities,
            (long)Math.Round(options.RegionEvaluationMinimumTickP99.TotalMilliseconds * 1000d),
            options.RegionSize,
            options.GhostMargin,
            ordered);

        string fullOutput = Path.GetFullPath(output);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutput)!);
        File.WriteAllText(
            fullOutput,
            JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine(
            $"Map partition audit: maps={report.MapCount}, invalid={report.InvalidFileCount}, " +
            $"geometryCandidates={report.GeometryCandidateCount}, regionCandidates={report.RegionCandidateCount}, " +
            $"output={fullOutput}");
        return 0;
    }

    private static bool TryReadDimensions(string file, out short width, out short height)
    {
        Span<byte> header = stackalloc byte[4];
        using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.Read);
        if (stream.Read(header) != header.Length)
        {
            width = 0;
            height = 0;
            return false;
        }

        width = BinaryPrimitives.ReadInt16LittleEndian(header);
        height = BinaryPrimitives.ReadInt16LittleEndian(header[2..]);
        return width > 0 && height > 0;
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

    private static int ReadPositiveInt(IReadOnlyList<string> args, string name, int fallback)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return fallback;
        }
        if (!int.TryParse(value, out int parsed) || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }
        return parsed;
    }

    private static long ReadPositiveLong(IReadOnlyList<string> args, string name, long fallback)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return fallback;
        }
        if (!long.TryParse(value, out long parsed) || parsed <= 0)
        {
            throw new ArgumentException($"{name} 必须是正整数。", name);
        }
        return parsed;
    }

    private static int ReadNonNegativeInt(IReadOnlyList<string> args, string name, int fallback)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return fallback;
        }
        if (!int.TryParse(value, out int parsed) || parsed < 0)
        {
            throw new ArgumentException($"{name} 必须是非负整数。", name);
        }
        return parsed;
    }

    private static long ReadNonNegativeLong(IReadOnlyList<string> args, string name, long fallback)
    {
        string? value = ReadOption(args, name);
        if (value is null)
        {
            return fallback;
        }
        if (!long.TryParse(value, out long parsed) || parsed < 0)
        {
            throw new ArgumentException($"{name} 必须是非负整数。", name);
        }
        return parsed;
    }
}

internal sealed record MapPartitionAuditMap(
    string FileName,
    int Width,
    int Height,
    long CellCount,
    string ShardId,
    string RegionStatus,
    int RegionColumns,
    int RegionRows,
    int GhostMargin,
    string GhostRequirements,
    bool RegionExecutionReady,
    string Reason);

internal sealed record MapPartitionAuditReport(
    DateTimeOffset GeneratedAtUtc,
    string MapDirectory,
    int MapCount,
    int InvalidFileCount,
    int GeometryCandidateCount,
    int RegionCandidateCount,
    int AssumedEntities,
    long AssumedTickP99Microseconds,
    long RegionEvaluationMinimumCells,
    int RegionEvaluationMinimumEntities,
    long RegionEvaluationMinimumTickP99Microseconds,
    int RegionSize,
    int GhostMargin,
    IReadOnlyList<MapPartitionAuditMap> Maps);