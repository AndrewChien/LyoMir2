using System.Runtime.CompilerServices;

namespace GameSvr.Simulation;

internal enum MapShardPartitionKind
{
    MapOrInstance = 0
}

internal enum RegionShardEvaluationStatus
{
    NotRequired = 0,
    AwaitingSustainedLoad = 1,
    CandidateBlockedByGhostBoundary = 2
}

[Flags]
internal enum RegionGhostDataRequirement
{
    None = 0,
    Transform = 1 << 0,
    MovementIntent = 1 << 1,
    CollisionOccupancy = 1 << 2,
    TargetGeneration = 1 << 3,
    VisibilityState = 1 << 4,
    SourceTick = 1 << 5,
    Sequence = 1 << 6
}

internal readonly record struct MapShardDescriptor(
    object Identity,
    string ShardId,
    string MapName,
    int ServerIndex,
    long InstanceId,
    MapShardPartitionKind PartitionKind);

internal readonly record struct MapShardLoadSample(int ActiveEntities, TimeSpan TickP99)
{
    public static MapShardLoadSample Empty => new(0, TimeSpan.Zero);
}

internal sealed record MapShardPartitionOptions(
    long RegionEvaluationMinimumCells,
    int RegionEvaluationMinimumEntities,
    TimeSpan RegionEvaluationMinimumTickP99,
    int RegionSize,
    int GhostMargin)
{
    public static MapShardPartitionOptions FromEnvironment()
    {
        return new MapShardPartitionOptions(
            ReadPositiveLong("LYOMIR2_REGION_SHARD_MIN_CELLS", 512L * 1024L),
            ReadPositiveInt("LYOMIR2_REGION_SHARD_MIN_ENTITIES", 10_000),
            TimeSpan.FromTicks(checked(
                ReadPositiveLong("LYOMIR2_REGION_SHARD_MIN_TICK_P99_US", 20_000)
                * (TimeSpan.TicksPerMillisecond / 1000))),
            ReadPositiveInt("LYOMIR2_REGION_SHARD_SIZE", 128),
            ReadPositiveInt("LYOMIR2_REGION_SHARD_GHOST_MARGIN", 16));
    }

    public void Validate()
    {
        if (RegionEvaluationMinimumCells <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RegionEvaluationMinimumCells));
        }
        if (RegionEvaluationMinimumEntities <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(RegionEvaluationMinimumEntities));
        }
        if (RegionEvaluationMinimumTickP99 <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(RegionEvaluationMinimumTickP99));
        }
        if (RegionSize is < 32 or > 512)
        {
            throw new ArgumentOutOfRangeException(nameof(RegionSize));
        }
        if (GhostMargin <= 0 || GhostMargin > RegionSize / 4)
        {
            throw new ArgumentOutOfRangeException(nameof(GhostMargin));
        }
    }

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value > 0
            ? value
            : fallback;
    }

    private static long ReadPositiveLong(string name, long fallback)
    {
        return long.TryParse(Environment.GetEnvironmentVariable(name), out long value) && value > 0
            ? value
            : fallback;
    }
}

internal readonly record struct MapShardPartitionPlan(
    MapShardDescriptor Descriptor,
    long CellCount,
    int RegionColumns,
    int RegionRows,
    int GhostMargin,
    RegionShardEvaluationStatus RegionStatus,
    RegionGhostDataRequirement GhostRequirements,
    string Reason)
{
    public bool RequiresRegionEvaluation => RegionStatus != RegionShardEvaluationStatus.NotRequired;

    public bool RegionCandidate => RegionStatus == RegionShardEvaluationStatus.CandidateBlockedByGhostBoundary;

    public bool RegionExecutionReady => false;
}

internal static class MapShardPartitionPolicy
{
    internal const RegionGhostDataRequirement RequiredGhostData =
        RegionGhostDataRequirement.Transform
        | RegionGhostDataRequirement.MovementIntent
        | RegionGhostDataRequirement.CollisionOccupancy
        | RegionGhostDataRequirement.TargetGeneration
        | RegionGhostDataRequirement.VisibilityState
        | RegionGhostDataRequirement.SourceTick
        | RegionGhostDataRequirement.Sequence;

    public static MapShardDescriptor Describe(Envirnoment map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.GetOrCreateMapShardDescriptor();
    }

    public static MapShardPartitionPlan Evaluate(
        Envirnoment map,
        MapShardLoadSample load,
        MapShardPartitionOptions options)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        if (load.ActiveEntities < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(load));
        }
        if (load.TickP99 < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(load));
        }

        MapShardDescriptor descriptor = Describe(map);
        int width = Math.Max(0, (int)map.wWidth);
        int height = Math.Max(0, (int)map.wHeight);
        long cellCount = (long)width * height;
        bool geometryCandidate = cellCount >= options.RegionEvaluationMinimumCells
            && width > options.RegionSize
            && height > options.RegionSize;
        if (!geometryCandidate)
        {
            return new MapShardPartitionPlan(
                descriptor,
                cellCount,
                1,
                1,
                options.GhostMargin,
                RegionShardEvaluationStatus.NotRequired,
                RegionGhostDataRequirement.None,
                "地图/实例分片已足够；几何规模未达到区域分片评估阈值。");
        }

        int columns = DivideRoundUp(width, options.RegionSize);
        int rows = DivideRoundUp(height, options.RegionSize);
        bool sustainedLoad = load.ActiveEntities >= options.RegionEvaluationMinimumEntities
            || load.TickP99 >= options.RegionEvaluationMinimumTickP99;
        RegionShardEvaluationStatus status = sustainedLoad
            ? RegionShardEvaluationStatus.CandidateBlockedByGhostBoundary
            : RegionShardEvaluationStatus.AwaitingSustainedLoad;
        string reason = sustainedLoad
            ? "超大地图达到负载阈值，但边界幽灵数据、generation、来源 Tick 和顺序号契约尚未实施，继续保持地图/实例单分片。"
            : "超大地图仅达到几何阈值，等待持续实体数或 Tick P99 证据后再进入区域分片候选。";
        return new MapShardPartitionPlan(
            descriptor,
            cellCount,
            columns,
            rows,
            options.GhostMargin,
            status,
            RequiredGhostData,
            reason);
    }

    internal static MapShardDescriptor CreateDescriptor(Envirnoment map)
    {
        string mapName = string.IsNullOrWhiteSpace(map.sMapName)
            ? $"map@{RuntimeHelpers.GetHashCode(map):X8}"
            : map.sMapName.Trim();
        string shardId = map.ShardInstanceId > 0
            ? $"instance:{map.nServerIndex}:{mapName}:{map.ShardInstanceId}"
            : $"map:{map.nServerIndex}:{mapName}";
        return new MapShardDescriptor(
            map,
            shardId,
            mapName,
            map.nServerIndex,
            map.ShardInstanceId,
            MapShardPartitionKind.MapOrInstance);
    }

    private static int DivideRoundUp(int value, int divisor)
    {
        return value <= 0 ? 1 : checked((value + divisor - 1) / divisor);
    }
}