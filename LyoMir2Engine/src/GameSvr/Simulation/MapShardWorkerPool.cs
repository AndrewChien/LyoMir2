using SystemModule;

namespace GameSvr.Simulation;

internal enum MapShardProductionMode : byte
{
    Disabled = 0,
    Authority = 1
}

internal static class MapShardProductionFeature
{
    public const string ModeEnvironmentVariable = "LYOMIR2_MAP_SHARD_MODE";

    public static MapShardProductionMode Mode => Parse(Environment.GetEnvironmentVariable(ModeEnvironmentVariable));

    internal static MapShardProductionMode Parse(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return MapShardProductionMode.Authority;
        }

        return value.Trim().ToUpperInvariant() switch
        {
            "AUTHORITY" => MapShardProductionMode.Authority,
            "1" => MapShardProductionMode.Authority,
            "TRUE" => MapShardProductionMode.Authority,
            "ON" => MapShardProductionMode.Authority,
            "DISABLED" => MapShardProductionMode.Disabled,
            "0" => MapShardProductionMode.Disabled,
            "FALSE" => MapShardProductionMode.Disabled,
            "OFF" => MapShardProductionMode.Disabled,
            _ => MapShardProductionMode.Authority
        };
    }
}

internal static class MapShardExecutionContext
{
    [ThreadStatic]
    private static Envirnoment _currentMap;

    public static Envirnoment CurrentMap => _currentMap;

    public static Scope Enter(Envirnoment map)
    {
        Envirnoment previous = _currentMap;
        _currentMap = map;
        return new Scope(previous);
    }

    internal readonly struct Scope : IDisposable
    {
        private readonly Envirnoment _previous;

        public Scope(Envirnoment previous)
        {
            _previous = previous;
        }

        public void Dispose()
        {
            _currentMap = _previous;
        }
    }
}

internal static class MapShardPocFeature
{
    public static bool IsEnabled => ReadBoolean("LYOMIR2_MAP_SHARD_POC", false);

    private static bool ReadBoolean(string name, bool fallback)
    {
        var value = Environment.GetEnvironmentVariable(name);
        if (string.IsNullOrWhiteSpace(value))
        {
            return fallback;
        }

        return value.Trim() switch
        {
            "1" => true,
            "true" => true,
            "on" => true,
            "0" => false,
            "false" => false,
            "off" => false,
            _ => fallback
        };
    }
}

internal sealed record MapShardWorkerPoolOptions(int WorkerCount, int QueueCapacity, TimeSpan TickTimeout)
{
    public static MapShardWorkerPoolOptions FromEnvironment()
    {
        var defaultWorkers = Math.Max(2, Math.Min(Environment.ProcessorCount, 8));
        return new MapShardWorkerPoolOptions(
            ReadPositiveInt("LYOMIR2_MAP_SHARD_WORKERS", defaultWorkers),
            ReadPositiveInt("LYOMIR2_MAP_SHARD_QUEUE_CAPACITY", 1024),
            TimeSpan.FromMilliseconds(ReadPositiveInt("LYOMIR2_MAP_SHARD_TICK_TIMEOUT_MS", 2000)));
    }

    public void Validate()
    {
        new MapShardWorkerPoolCoreOptions(WorkerCount, QueueCapacity, TickTimeout).Validate();
    }

    internal MapShardWorkerPoolCoreOptions ToCoreOptions() =>
        new(WorkerCount, QueueCapacity, TickTimeout);

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0
            ? value
            : fallback;
    }
}

internal readonly struct MapShardWorkItem : IMapShardCoreWorkItem
{
    public MapShardWorkItem(
        object shardIdentity,
        string shardId,
        Action<MapShardTickContext> execute)
    {
        ArgumentNullException.ThrowIfNull(shardIdentity);
        ArgumentNullException.ThrowIfNull(execute);

        string normalizedShardId = shardId ?? string.Empty;
        ShardIdentity = shardIdentity;
        ShardId = normalizedShardId;
        Execute = context => ExecuteWithHostContext(shardIdentity, normalizedShardId, execute, context);
    }

    public object ShardIdentity { get; }

    public string ShardId { get; }

    public Action<MapShardTickContext> Execute { get; }

    public static MapShardWorkItem ForMap(Envirnoment map, Action<Envirnoment> execute)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(execute);

        MapShardDescriptor descriptor = MapShardPartitionPolicy.Describe(map);
        return new MapShardWorkItem(descriptor.Identity, descriptor.ShardId, _ => execute(map));
    }

    private static void ExecuteWithHostContext(
        object shardIdentity,
        string shardId,
        Action<MapShardTickContext> execute,
        MapShardTickContext context)
    {
        using Envirnoment.MapShardWriteScope writeScope =
            shardIdentity is Envirnoment map
                ? map.EnterMapShardWrite(context)
                : default;
        Envirnoment executionMap = shardIdentity as Envirnoment;
        using MapShardExecutionContext.Scope executionScope =
            MapShardExecutionContext.Enter(executionMap);
        using (RandomStreamContext.Enter(shardId, RandomStreamSystem.World))
        {
            execute(context);
        }
    }
}

/// <summary>
/// GameSvr 宿主适配器：向独立分片调度核心注入地图写租约、随机流上下文和运行指标。
/// </summary>
internal sealed class MapShardWorkerPool : IDisposable
{
    private readonly MapShardWorkerPoolCore _core;

    public MapShardWorkerPool(MapShardWorkerPoolOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();
        _core = new MapShardWorkerPoolCore(options.ToCoreOptions(), GameServerMapShardWorkerPoolObserver.Instance);
    }

    public int WorkerCount => _core.WorkerCount;

    public int QueueCapacity => _core.QueueCapacity;

    public int LiveWorkerCount => _core.LiveWorkerCount;

    internal int QueueDepth => _core.QueueDepth;

    public int AssignedShardCount => _core.AssignedShardCount;

    public void ExecuteTick(long sourceTick, IReadOnlyList<MapShardWorkItem> workItems) =>
        _core.ExecuteTick(sourceTick, workItems);

    public void Dispose() => _core.Dispose();

    private sealed class GameServerMapShardWorkerPoolObserver : IMapShardWorkerPoolObserver
    {
        public static readonly GameServerMapShardWorkerPoolObserver Instance = new();

        private GameServerMapShardWorkerPoolObserver()
        {
        }

        public void WorkRejected(string shardId) => GameServerMetrics.MapShardWorkRejected(shardId);

        public void WorkQueued(int queueDepth) => GameServerMetrics.MapShardWorkQueued(queueDepth);

        public void TickTimedOut() => GameServerMetrics.MapShardTickTimedOut();

        public void TickCompleted(int workItemCount, TimeSpan duration) =>
            GameServerMetrics.RecordMapShardTick(workItemCount, duration);

        public void WorkerStopTimedOut(int workerIndex) =>
            GameServerMetrics.MapShardWorkerStopTimedOut(workerIndex);

        public void ShardAssigned(int workerIndex, string shardId) =>
            GameServerMetrics.MapShardAssigned(workerIndex, shardId);

        public void WorkerStarted(int workerIndex) => GameServerMetrics.MapShardWorkerStarted(workerIndex);

        public void QueueDepthChanged(int queueDepth) => GameServerMetrics.MapShardQueueDepthChanged(queueDepth);

        public void WorkCompleted(string shardId, int workerIndex, TimeSpan duration) =>
            GameServerMetrics.RecordMapShardWork(shardId, workerIndex, duration);

        public void WorkerStopped(int workerIndex) => GameServerMetrics.MapShardWorkerStopped(workerIndex);
    }
}
