using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class M3MapShardPocAcceptanceTests : IDisposable
{
    private readonly Dictionary<string, string?> _environment = new(StringComparer.Ordinal);

    [Fact]
    public void FeatureFlagDefaultsOffAndSupportsExplicitRollbackValues()
    {
        SetEnvironment("LYOMIR2_MAP_SHARD_POC", null);
        Assert.False(MapShardPocFeature.IsEnabled);

        SetEnvironment("LYOMIR2_MAP_SHARD_POC", "true");
        Assert.True(MapShardPocFeature.IsEnabled);
        SetEnvironment("LYOMIR2_MAP_SHARD_POC", "off");
        Assert.False(MapShardPocFeature.IsEnabled);
        SetEnvironment("LYOMIR2_MAP_SHARD_POC", "invalid");
        Assert.False(MapShardPocFeature.IsEnabled);
    }

    [Fact]
    public void WorkerCountQueueCapacityAndTimeoutAreBoundedAndConfigurable()
    {
        SetEnvironment("LYOMIR2_MAP_SHARD_WORKERS", null);
        SetEnvironment("LYOMIR2_MAP_SHARD_QUEUE_CAPACITY", null);
        SetEnvironment("LYOMIR2_MAP_SHARD_TICK_TIMEOUT_MS", null);
        MapShardWorkerPoolOptions defaults = MapShardWorkerPoolOptions.FromEnvironment();
        Assert.InRange(defaults.WorkerCount, 2, 8);
        Assert.Equal(1_024, defaults.QueueCapacity);
        Assert.Equal(TimeSpan.FromSeconds(2), defaults.TickTimeout);

        SetEnvironment("LYOMIR2_MAP_SHARD_WORKERS", "3");
        SetEnvironment("LYOMIR2_MAP_SHARD_QUEUE_CAPACITY", "17");
        SetEnvironment("LYOMIR2_MAP_SHARD_TICK_TIMEOUT_MS", "250");
        MapShardWorkerPoolOptions configured = MapShardWorkerPoolOptions.FromEnvironment();
        Assert.Equal(3, configured.WorkerCount);
        Assert.Equal(17, configured.QueueCapacity);
        Assert.Equal(TimeSpan.FromMilliseconds(250), configured.TickTimeout);
        configured.Validate();

        Assert.Throws<ArgumentOutOfRangeException>(() => new MapShardWorkerPoolOptions(0, 1, TimeSpan.FromSeconds(1)).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new MapShardWorkerPoolOptions(1, 0, TimeSpan.FromSeconds(1)).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(() => new MapShardWorkerPoolOptions(1, 1, TimeSpan.Zero).Validate());
    }

    [Fact]
    public void ProductionWiringUsesRealDoorMapsBoundedWorkersAndTickJoin()
    {
        string engine = Read("src", "GameSvr", "UsrSystem", "UsrEngn.cs");
        string pool = Read("src", "GameSvr.Simulation", "MapShardWorkerPoolCore.cs");
        string host = Read("src", "GameSvr", "Simulation", "MapShardWorkerPool.cs");
        string metrics = Read("src", "GameSvr", "Diagnostics", "GameServerMetrics.cs");

        Assert.Contains("M2Share.MapManager.GetDoorMapList()", engine, StringComparison.Ordinal);
        Assert.Contains("(!_mapShardProductionEnabled && !_mapShardPocEnabled) || doorMaps.Count < 2", engine, StringComparison.Ordinal);
        Assert.Contains("MapShardWorkItem.ForMap(doorMaps[i], ProcessMapDoorsForMap)", engine, StringComparison.Ordinal);
        Assert.Contains("_mapShardWorkerPool.ExecuteTick", engine, StringComparison.Ordinal);

        Assert.Contains("Channel.CreateBounded<QueuedWork>", pool, StringComparison.Ordinal);
        Assert.Contains("SingleReader = true", pool, StringComparison.Ordinal);
        Assert.Contains("ValidateDistinctShards", pool, StringComparison.Ordinal);
        Assert.Contains("batch.Wait(_options.TickTimeout)", pool, StringComparison.Ordinal);
        Assert.Contains("new MapShardWorkerPoolCore", host, StringComparison.Ordinal);
        Assert.Contains("GameServerMapShardWorkerPoolObserver", host, StringComparison.Ordinal);
        Assert.Contains("MapShardWorkRejected", metrics, StringComparison.Ordinal);
        Assert.Contains("RecordMapShardTick", metrics, StringComparison.Ordinal);
        Assert.Contains("MapShardTickTimedOut", metrics, StringComparison.Ordinal);
    }

    [Fact]
    public void PocAcceptanceTracksCrossMapProductionMigrationWithoutClaimingFullWorld()
    {
        string shardAdr = Read("docs", "Architecture", "ADR", "ADR-0005-map-shard-parallel-poc.md");
        string transferAdr = Read("docs", "Architecture", "ADR", "ADR-0006-cross-map-transfer-transaction.md");
        string marketAdr = Read("docs", "Architecture", "ADR", "ADR-0155-phase3-market-durable-exactly-once.md");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("只迁移天然按地图隔离的地图门维护阶段", shardAdr, StringComparison.Ordinal);
        Assert.Contains("不表示玩家、怪物、NPC、脚本或完整旧世界已经迁入分片", shardAdr, StringComparison.Ordinal);
        Assert.Contains("已由 `ADR-0120-phase3-production-cross-map-transaction.md` 完成", transferAdr, StringComparison.Ordinal);
        Assert.Contains("- [x] 将 Tick 拆成输入、移动、AI、战斗", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 每阶段设置预算与指标", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 跨图采用“冻结 → 导出 → 目标导入 → 路由切换 → 源销毁”事务流程", todo, StringComparison.Ordinal);
        Assert.Contains("- [x] 行会、沙巴克、市场、排行榜等全局状态", todo, StringComparison.Ordinal);
        Assert.Contains("CriticalTransaction", marketAdr, StringComparison.Ordinal);
        Assert.Contains("Prepared WAL", marketAdr, StringComparison.Ordinal);
        Assert.Contains("外部脚本参与者", marketAdr, StringComparison.Ordinal);
    }

    public void Dispose()
    {
        foreach ((string name, string? value) in _environment)
        {
            Environment.SetEnvironmentVariable(name, value);
        }
    }

    private void SetEnvironment(string name, string? value)
    {
        if (!_environment.ContainsKey(name))
        {
            _environment[name] = Environment.GetEnvironmentVariable(name);
        }
        Environment.SetEnvironmentVariable(name, value);
    }

    private static string Read(params string[] segments) => File.ReadAllText(RepositoryPath(segments));

    private static string RepositoryPath(params string[] segments) =>
        Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray());

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }
        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
