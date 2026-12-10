using System.Globalization;
using AdminContracts;

namespace GameSvr;

internal sealed record GameAdminAlertOptions
{
    public TimeSpan PollingInterval { get; init; } = TimeSpan.FromSeconds(1);

    public TimeSpan GcPollingInterval { get; init; } = TimeSpan.FromMilliseconds(100);

    public double TickP99Milliseconds { get; init; } = 20;

    public double TickP999Milliseconds { get; init; } = 40;

    public int TickP99MinimumSamples { get; init; } = 100;

    public int TickP999MinimumSamples { get; init; } = 1000;

    public int SustainedBacklogDepth { get; init; } = 256;

    public TimeSpan SustainedBacklogDuration { get; init; } = TimeSpan.FromSeconds(15);

    public double GcLongPauseMilliseconds { get; init; } = 200;

    public double ShardQueueUtilizationPercent { get; init; } = 75;

    public double ShardP99Milliseconds { get; init; } = 20;

    public int ShardP99MinimumSamples { get; init; } = 100;

    public TimeSpan ShardOverloadDuration { get; init; } = TimeSpan.FromSeconds(10);

    public int DatabaseQueueDepth { get; init; } = 256;

    public TimeSpan DatabaseQueueDuration { get; init; } = TimeSpan.FromSeconds(10);

    public static GameAdminAlertOptions FromEnvironment()
    {
        return new GameAdminAlertOptions
        {
            PollingInterval = TimeSpan.FromMilliseconds(
                ReadPositiveInt("LYOMIR2_ALERT_POLL_INTERVAL_MS", 1000)),
            GcPollingInterval = TimeSpan.FromMilliseconds(
                ReadPositiveInt("LYOMIR2_ALERT_GC_POLL_INTERVAL_MS", 100)),
            TickP99Milliseconds = ReadPositiveDouble("LYOMIR2_ALERT_TICK_P99_MS", 20),
            TickP999Milliseconds = ReadPositiveDouble("LYOMIR2_ALERT_TICK_P999_MS", 40),
            TickP99MinimumSamples = ReadPositiveInt("LYOMIR2_ALERT_TICK_P99_MIN_SAMPLES", 100),
            TickP999MinimumSamples = ReadPositiveInt("LYOMIR2_ALERT_TICK_P999_MIN_SAMPLES", 1000),
            SustainedBacklogDepth = ReadPositiveInt("LYOMIR2_ALERT_BACKLOG_DEPTH", 256),
            SustainedBacklogDuration = TimeSpan.FromSeconds(
                ReadPositiveInt("LYOMIR2_ALERT_BACKLOG_SECONDS", 15)),
            GcLongPauseMilliseconds = ReadPositiveDouble("LYOMIR2_ALERT_GC_PAUSE_MS", 200),
            ShardQueueUtilizationPercent = Math.Min(
                100,
                ReadPositiveDouble("LYOMIR2_ALERT_SHARD_QUEUE_PERCENT", 75)),
            ShardP99Milliseconds = ReadPositiveDouble("LYOMIR2_ALERT_SHARD_P99_MS", 20),
            ShardP99MinimumSamples = ReadPositiveInt("LYOMIR2_ALERT_SHARD_P99_MIN_SAMPLES", 100),
            ShardOverloadDuration = TimeSpan.FromSeconds(
                ReadPositiveInt("LYOMIR2_ALERT_SHARD_SECONDS", 10)),
            DatabaseQueueDepth = ReadPositiveInt("LYOMIR2_ALERT_DB_QUEUE_DEPTH", 256),
            DatabaseQueueDuration = TimeSpan.FromSeconds(
                ReadPositiveInt("LYOMIR2_ALERT_DB_QUEUE_SECONDS", 10))
        };
    }

    private static int ReadPositiveInt(string name, int fallback)
    {
        return int.TryParse(Environment.GetEnvironmentVariable(name), out int value) && value > 0
            ? value
            : fallback;
    }

    private static double ReadPositiveDouble(string name, double fallback)
    {
        return double.TryParse(
                   Environment.GetEnvironmentVariable(name),
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   out double value)
               && double.IsFinite(value)
               && value > 0
            ? value
            : fallback;
    }
}

internal readonly record struct GameOperationalAlertInput(
    LatencyWindowSnapshot TickLatency,
    LatencyWindowSnapshot GcPauseLatency,
    GameServerAdminQueueMetricsDto Queues,
    GameServerAdminShardMetricsDto Shards,
    long NewShardFailures,
    long NewDatabaseFailures);

internal sealed class GameOperationalAlertEvaluator
{
    private readonly GameAdminAlertOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly OperationalAlertTracker _tickP99 = new();
    private readonly OperationalAlertTracker _tickP999 = new();
    private readonly OperationalAlertTracker _sustainedBacklog = new();
    private readonly OperationalAlertTracker _gcLongPause = new();
    private readonly OperationalAlertTracker _shardOverload = new();
    private readonly OperationalAlertTracker _databaseQueue = new();
    private int _evaluationGate;

    public GameOperationalAlertEvaluator(GameAdminAlertOptions options, TimeProvider timeProvider)
    {
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public GameServerAdminAlertsDto Evaluate(GameOperationalAlertInput input)
    {
        var spinner = new SpinWait();
        while (Interlocked.CompareExchange(ref _evaluationGate, 1, 0) != 0)
        {
            spinner.SpinOnce();
        }

        try
        {
            return EvaluateCore(input);
        }
        finally
        {
            Volatile.Write(ref _evaluationGate, 0);
        }
    }

    private GameServerAdminAlertsDto EvaluateCore(GameOperationalAlertInput input)
    {
        GameServerAdminAlertDto[] items =
        {
            EvaluateTickP99(input.TickLatency),
            EvaluateTickP999(input.TickLatency),
            EvaluateSustainedBacklog(input.Queues),
            EvaluateGcLongPause(input.GcPauseLatency),
            EvaluateShardOverload(input.Shards, input.NewShardFailures),
            EvaluateDatabaseQueue(input.Queues.DatabaseSaveDepth, input.NewDatabaseFailures)
        };
        int activeCount = items.Count(static item => item.IsActive);
        int pendingCount = items.Count(static item => item.State == "Pending");
        bool hasCritical = items.Any(static item => item.IsActive && item.Severity == "Critical");
        return new GameServerAdminAlertsDto
        {
            Status = hasCritical ? "Critical" : activeCount > 0 ? "Warning" : pendingCount > 0 ? "Pending" : "Normal",
            ActiveCount = activeCount,
            PendingCount = pendingCount,
            Items = items
        };
    }

    private GameServerAdminAlertDto EvaluateTickP99(LatencyWindowSnapshot latency)
    {
        bool hasData = latency.SampleCount >= _options.TickP99MinimumSamples;
        return _tickP99.Evaluate(
            _timeProvider,
            new AlertRule("tick_latency_p99", "Tick P99 超预算", "Warning", TimeSpan.Zero),
            hasData,
            hasData && latency.P99Milliseconds > _options.TickP99Milliseconds,
            forceFiring: false,
            latency.P99Milliseconds,
            _options.TickP99Milliseconds,
            "ms",
            _options.TickP99MinimumSamples,
            latency.SampleCount,
            "world",
            hasData
                ? $"最近窗口 Tick P99 为 {latency.P99Milliseconds:F3}ms。"
                : $"Tick P99 样本不足：{latency.SampleCount}/{_options.TickP99MinimumSamples}。");
    }

    private GameServerAdminAlertDto EvaluateTickP999(LatencyWindowSnapshot latency)
    {
        bool hasData = latency.SampleCount >= _options.TickP999MinimumSamples;
        return _tickP999.Evaluate(
            _timeProvider,
            new AlertRule("tick_latency_p999", "Tick P99.9 超预算", "Critical", TimeSpan.Zero),
            hasData,
            hasData && latency.P999Milliseconds > _options.TickP999Milliseconds,
            forceFiring: false,
            latency.P999Milliseconds,
            _options.TickP999Milliseconds,
            "ms",
            _options.TickP999MinimumSamples,
            latency.SampleCount,
            "world",
            hasData
                ? $"最近窗口 Tick P99.9 为 {latency.P999Milliseconds:F3}ms。"
                : $"Tick P99.9 样本不足：{latency.SampleCount}/{_options.TickP999MinimumSamples}。");
    }

    private GameServerAdminAlertDto EvaluateSustainedBacklog(GameServerAdminQueueMetricsDto queues)
    {
        (string scope, int depth) = FindLargestNonPersistenceQueue(queues);
        return _sustainedBacklog.Evaluate(
            _timeProvider,
            new AlertRule(
                "sustained_queue_backlog",
                "关键队列持续积压",
                "Warning",
                _options.SustainedBacklogDuration),
            hasData: true,
            depth >= _options.SustainedBacklogDepth,
            forceFiring: false,
            depth,
            _options.SustainedBacklogDepth,
            "items",
            requiredSampleCount: 0,
            observedSampleCount: 0,
            scope,
            $"{scope} 当前深度为 {depth}。");
    }

    private GameServerAdminAlertDto EvaluateGcLongPause(LatencyWindowSnapshot latency)
    {
        bool hasData = latency.SampleCount > 0;
        return _gcLongPause.Evaluate(
            _timeProvider,
            new AlertRule("gc_long_pause", "GC 长暂停", "Critical", TimeSpan.Zero),
            hasData,
            hasData && latency.MaximumMilliseconds > _options.GcLongPauseMilliseconds,
            forceFiring: false,
            latency.MaximumMilliseconds,
            _options.GcLongPauseMilliseconds,
            "ms",
            requiredSampleCount: 1,
            latency.SampleCount,
            "process",
            hasData
                ? $"最近保留窗口最长 GC 暂停为 {latency.MaximumMilliseconds:F3}ms。"
                : "尚未观察到可用的 GC 暂停样本。");
    }

    private GameServerAdminAlertDto EvaluateShardOverload(
        GameServerAdminShardMetricsDto shards,
        long newFailures)
    {
        long totalCapacity = Math.Max(0L, (long)shards.WorkerCount * shards.QueueCapacityPerWorker);
        double utilization = totalCapacity > 0
            ? Math.Min(100d, shards.QueueDepth * 100d / totalCapacity)
            : 0;
        bool queueViolation = totalCapacity > 0
            && utilization >= _options.ShardQueueUtilizationPercent;
        bool latencyReady = shards.TickLatency.SampleCount >= _options.ShardP99MinimumSamples;
        bool latencyViolation = latencyReady
            && shards.TickLatency.P99Milliseconds > _options.ShardP99Milliseconds;
        bool forceFiring = newFailures > 0;
        bool useFailures = forceFiring;
        bool useQueue = !useFailures && queueViolation;
        double observed = useFailures
            ? newFailures
            : useQueue
                ? utilization
                : shards.TickLatency.P99Milliseconds;
        double threshold = useFailures
            ? 0
            : useQueue
                ? _options.ShardQueueUtilizationPercent
                : _options.ShardP99Milliseconds;
        string unit = useFailures ? "events" : useQueue ? "percent" : "ms";
        bool hasData = shards.Enabled && (forceFiring || totalCapacity > 0 || latencyReady);
        string message = forceFiring
            ? $"本采样窗口新增 {newFailures} 次分片拒绝或超时。"
            : queueViolation
                ? $"分片队列利用率为 {utilization:F2}%。"
                : $"分片 Tick P99 为 {shards.TickLatency.P99Milliseconds:F3}ms。";
        return _shardOverload.Evaluate(
            _timeProvider,
            new AlertRule("shard_overload", "分片过载", "Critical", _options.ShardOverloadDuration),
            hasData,
            forceFiring || queueViolation || latencyViolation,
            forceFiring,
            observed,
            threshold,
            unit,
            latencyViolation ? _options.ShardP99MinimumSamples : 0,
            shards.TickLatency.SampleCount,
            "shards",
            shards.Enabled ? message : "地图分片功能未启用。",
            shards.Enabled ? "InsufficientData" : "Disabled");
    }

    private GameServerAdminAlertDto EvaluateDatabaseQueue(int depth, long newFailures)
    {
        bool forceFiring = newFailures > 0;
        return _databaseQueue.Evaluate(
            _timeProvider,
            new AlertRule("database_queue", "数据库保存队列异常", "Critical", _options.DatabaseQueueDuration),
            hasData: true,
            forceFiring || depth >= _options.DatabaseQueueDepth,
            forceFiring,
            forceFiring ? newFailures : depth,
            forceFiring ? 0 : _options.DatabaseQueueDepth,
            forceFiring ? "events" : "items",
            requiredSampleCount: 0,
            observedSampleCount: 0,
            "database",
            forceFiring
                ? $"本采样窗口新增 {newFailures} 次数据库保存失败。"
                : $"数据库保存队列当前深度为 {depth}。");
    }

    private static (string Scope, int Depth) FindLargestNonPersistenceQueue(
        GameServerAdminQueueMetricsDto queues)
    {
        string scope = "world-input";
        int depth = queues.WorldInputDepth;
        Compare("world-output", queues.WorldOutputDepth, ref scope, ref depth);
        Compare("network-send", queues.NetworkSendDepth, ref scope, ref depth);
        Compare("network-receive", queues.NetworkReceiveDepth, ref scope, ref depth);
        Compare("log", queues.LogDepth, ref scope, ref depth);
        return (scope, Math.Max(0, depth));
    }

    private static void Compare(string candidateScope, int candidateDepth, ref string scope, ref int depth)
    {
        if (candidateDepth > depth)
        {
            scope = candidateScope;
            depth = candidateDepth;
        }
    }

    private readonly record struct AlertRule(
        string Id,
        string DisplayName,
        string Severity,
        TimeSpan RequiredDuration);

    private sealed class OperationalAlertTracker
    {
        private long _firstViolationTimestamp;
        private long _firstViolationUtcTicks;
        private long _activeSinceUtcTicks;
        private long _lastObservedUtcTicks;

        public GameServerAdminAlertDto Evaluate(
            TimeProvider timeProvider,
            AlertRule rule,
            bool hasData,
            bool violation,
            bool forceFiring,
            double observedValue,
            double threshold,
            string unit,
            int requiredSampleCount,
            int observedSampleCount,
            string scope,
            string message,
            string unavailableState = "InsufficientData")
        {
            DateTimeOffset nowUtc = timeProvider.GetUtcNow();
            long nowTimestamp = timeProvider.GetTimestamp();
            if (!hasData)
            {
                ResetCurrentViolation();
                return CreateDto(
                    rule,
                    unavailableState,
                    false,
                    observedValue,
                    threshold,
                    unit,
                    requiredSampleCount,
                    observedSampleCount,
                    scope,
                    message,
                    observedDurationSeconds: 0);
            }

            if (!violation)
            {
                ResetCurrentViolation();
                return CreateDto(
                    rule,
                    "Normal",
                    false,
                    observedValue,
                    threshold,
                    unit,
                    requiredSampleCount,
                    observedSampleCount,
                    scope,
                    message,
                    observedDurationSeconds: 0);
            }

            long nowUtcTicks = nowUtc.UtcDateTime.Ticks;
            long firstTimestamp = Volatile.Read(ref _firstViolationTimestamp);
            if (firstTimestamp == 0)
            {
                long candidateTimestamp = Math.Max(1, nowTimestamp);
                firstTimestamp = Interlocked.CompareExchange(
                    ref _firstViolationTimestamp,
                    candidateTimestamp,
                    0);
                if (firstTimestamp == 0)
                {
                    firstTimestamp = candidateTimestamp;
                    Interlocked.CompareExchange(ref _firstViolationUtcTicks, nowUtcTicks, 0);
                }
            }

            Interlocked.Exchange(ref _lastObservedUtcTicks, nowUtcTicks);
            double observedDurationSeconds = Math.Max(
                0,
                timeProvider.GetElapsedTime(firstTimestamp, nowTimestamp).TotalSeconds);
            bool isActive = forceFiring
                || rule.RequiredDuration <= TimeSpan.Zero
                || observedDurationSeconds >= rule.RequiredDuration.TotalSeconds;
            if (isActive)
            {
                long firstUtcTicks = Volatile.Read(ref _firstViolationUtcTicks);
                Interlocked.CompareExchange(
                    ref _activeSinceUtcTicks,
                    firstUtcTicks == 0 ? nowUtcTicks : firstUtcTicks,
                    0);
            }

            return CreateDto(
                rule,
                isActive ? "Firing" : "Pending",
                isActive,
                observedValue,
                threshold,
                unit,
                requiredSampleCount,
                observedSampleCount,
                scope,
                message,
                observedDurationSeconds);
        }

        private GameServerAdminAlertDto CreateDto(
            AlertRule rule,
            string state,
            bool isActive,
            double observedValue,
            double threshold,
            string unit,
            int requiredSampleCount,
            int observedSampleCount,
            string scope,
            string message,
            double observedDurationSeconds)
        {
            return new GameServerAdminAlertDto
            {
                Id = rule.Id,
                DisplayName = rule.DisplayName,
                Severity = rule.Severity,
                State = state,
                IsActive = isActive,
                Scope = scope,
                ObservedValue = observedValue,
                Threshold = threshold,
                Unit = unit,
                RequiredSampleCount = requiredSampleCount,
                ObservedSampleCount = observedSampleCount,
                RequiredDurationSeconds = Math.Max(0, rule.RequiredDuration.TotalSeconds),
                ObservedDurationSeconds = observedDurationSeconds,
                FirstObservedAtUtc = ToDateTimeOffset(Volatile.Read(ref _firstViolationUtcTicks)),
                ActiveSinceUtc = ToDateTimeOffset(Volatile.Read(ref _activeSinceUtcTicks)),
                LastObservedAtUtc = ToDateTimeOffset(Volatile.Read(ref _lastObservedUtcTicks)),
                Message = message
            };
        }

        private void ResetCurrentViolation()
        {
            Interlocked.Exchange(ref _firstViolationTimestamp, 0);
            Interlocked.Exchange(ref _firstViolationUtcTicks, 0);
            Interlocked.Exchange(ref _activeSinceUtcTicks, 0);
        }

        private static DateTimeOffset? ToDateTimeOffset(long utcTicks)
        {
            return utcTicks > 0 ? new DateTimeOffset(utcTicks, TimeSpan.Zero) : null;
        }
    }
}
