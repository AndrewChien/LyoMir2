using System.Text;
using System.Text.Json;
using AdminContracts;
using GameSvr;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GameServerMetricsExposureTests
{
    [Fact]
    public void ProductionSnapshotCoversRequiredCategoriesAndBoundsShardCardinality()
    {
        GameServerMetricsSnapshot before = GameServerMetrics.CaptureSnapshot();
        string shardId = before.Shards.Count == 0
            ? "metrics-validation-primary"
            : before.Shards[0].ShardId;
        try
        {
            using (GameServerMetrics.MeasureTick())
            {
                Thread.SpinWait(128);
            }
            GameServerMetrics.WorldInputEnqueued(3);
            GameServerMetrics.WorldInputRejected();
            GameServerMetrics.WorldOutputEnqueued(2, 512);
            GameServerMetrics.WorldOutputRejected(64);
            GameServerMetrics.NetworkMessageEnqueued();
            GameServerMetrics.NetworkMessageReceived(4);
            GameServerMetrics.NetworkMessageRejected(32);
            GameServerMetrics.NetworkBatchSent(2, 256);
            using (GameServerMetrics.MeasureDatabaseSave())
            {
                Thread.SpinWait(128);
            }
            GameServerMetrics.DatabaseSaveFailed();
            GameServerMetrics.DatabaseQueueDepthChanged(5);
            GameServerMetrics.MapShardAssigned(3, shardId);
            GameServerMetrics.MapShardWorkQueued(6);
            GameServerMetrics.RecordMapShardWork(shardId, 3, TimeSpan.FromMilliseconds(2));
            GameServerMetrics.RecordMapShardTick(1, TimeSpan.FromMilliseconds(3));

            GameServerMetricsSnapshot after = GameServerMetrics.CaptureSnapshot();
            Assert.True(after.Counters.Ticks >= before.Counters.Ticks + 1);
            Assert.True(after.Counters.WorldInputsEnqueued >= before.Counters.WorldInputsEnqueued + 1);
            Assert.True(after.Counters.WorldInputsRejected >= before.Counters.WorldInputsRejected + 1);
            Assert.True(after.Counters.WorldOutputsEnqueued >= before.Counters.WorldOutputsEnqueued + 1);
            Assert.True(after.Counters.WorldOutputsRejected >= before.Counters.WorldOutputsRejected + 1);
            Assert.True(after.Counters.NetworkMessagesEnqueued >= before.Counters.NetworkMessagesEnqueued + 1);
            Assert.True(after.Counters.NetworkMessagesReceived >= before.Counters.NetworkMessagesReceived + 1);
            Assert.True(after.Counters.NetworkMessagesSent >= before.Counters.NetworkMessagesSent + 2);
            Assert.True(after.Counters.NetworkMessagesRejected >= before.Counters.NetworkMessagesRejected + 1);
            Assert.True(after.Counters.NetworkBytesSent >= before.Counters.NetworkBytesSent + 256);
            Assert.True(after.Counters.NetworkBytesRejected >= before.Counters.NetworkBytesRejected + 32);
            Assert.True(after.Counters.DatabaseSaves >= before.Counters.DatabaseSaves + 1);
            Assert.True(after.Counters.DatabaseSaveFailures >= before.Counters.DatabaseSaveFailures + 1);
            Assert.True(after.Counters.ShardAssignments >= before.Counters.ShardAssignments + 1);
            Assert.True(after.Counters.ShardWorkItemsQueued >= before.Counters.ShardWorkItemsQueued + 1);
            Assert.True(after.Counters.ShardWorkItemsCompleted >= before.Counters.ShardWorkItemsCompleted + 1);
            Assert.True(after.LastTickDurationMilliseconds >= 0);
            Assert.True(after.MaximumTickDurationMilliseconds >= after.LastTickDurationMilliseconds);
            Assert.True(after.LastDatabaseSaveDurationMilliseconds >= 0);
            Assert.True(after.MaximumDatabaseSaveDurationMilliseconds >= after.LastDatabaseSaveDurationMilliseconds);
            Assert.Equal(3, after.WorldInputQueueDepth);
            Assert.Equal(2, after.WorldOutputQueueDepth);
            Assert.Equal(512, after.WorldOutputQueueBytes);
            Assert.Equal(4, after.NetworkReceiveQueueDepth);
            Assert.Equal(5, after.DatabaseSaveQueueDepth);
            Assert.Equal(6, after.ShardQueueDepth);
            GameServerShardMetricSnapshot shard = Assert.Single(after.Shards, item => item.ShardId == shardId);
            Assert.Equal(3, shard.WorkerIndex);
            Assert.True(shard.WorkItems >= 1);
            Assert.True(shard.LastWorkDurationMilliseconds >= 2);

            for (int index = 0; index < 300; index++)
            {
                GameServerMetrics.MapShardAssigned(index & 3, "metrics-capacity-" + index);
            }

            GameServerMetricsSnapshot bounded = GameServerMetrics.CaptureSnapshot();
            Assert.InRange(bounded.Shards.Count, 1, 256);
            Assert.True(
                bounded.Counters.ShardMetricRegistrationRejected
                > after.Counters.ShardMetricRegistrationRejected);
        }
        finally
        {
            GameServerMetrics.WorldInputDepthChanged(0);
            GameServerMetrics.WorldOutputDepthChanged(0, 0);
            GameServerMetrics.NetworkReceiveQueueDepthChanged(0);
            GameServerMetrics.DatabaseQueueDepthChanged(0);
            GameServerMetrics.MapShardQueueDepthChanged(0);
        }
    }

    [Fact]
    public void AdminSnapshotPublishesWindowRatesProcessGcQueuesDatabaseAndEntities()
    {
        var service = new GameAdminMetricsService();
        _ = service.GetSnapshot();
        using (GameServerMetrics.MeasureTick())
        {
            Thread.SpinWait(128);
        }
        GameServerMetrics.NetworkMessageReceived(0);
        GameServerMetrics.NetworkBatchSent(1, 64);
        using (GameServerMetrics.MeasureDatabaseSave())
        {
            Thread.SpinWait(128);
        }
        Thread.Sleep(10);

        GameServerAdminMetricsSnapshotDto snapshot = service.GetSnapshot();
        Assert.True(snapshot.WindowSeconds > 0);
        Assert.True(snapshot.Service.ProcessId > 0);
        Assert.True(snapshot.Service.ThreadCount > 0);
        Assert.True(snapshot.Service.LogicalProcessorCount > 0);
        Assert.True(snapshot.Throughput.TicksPerSecond > 0);
        Assert.True(snapshot.Throughput.NetworkMessagesReceivedPerSecond > 0);
        Assert.True(snapshot.Throughput.NetworkMessagesSentPerSecond > 0);
        Assert.True(snapshot.Throughput.NetworkBytesSentPerSecond > 0);
        Assert.True(snapshot.Throughput.DatabaseSavesPerSecond > 0);
        Assert.True(snapshot.Tick.Total > 0);
        Assert.True(snapshot.Messages.NetworkMessagesReceivedTotal > 0);
        Assert.True(snapshot.Messages.NetworkMessagesSentTotal > 0);
        Assert.True(snapshot.Gc.ManagedHeapBytes > 0);
        Assert.True(snapshot.Gc.TotalAllocatedBytes > 0);
        Assert.True(snapshot.Gc.Gen0Collections >= 0);
        Assert.True(snapshot.Database.SavesTotal > 0);
        Assert.NotNull(snapshot.Entities);
        Assert.NotNull(snapshot.Queues);
        Assert.NotNull(snapshot.Shards.Items);
        Assert.True(snapshot.Tick.Latency.SampleCapacity > 0);
        Assert.True(snapshot.Tick.Latency.SampleCount > 0);
        Assert.True(snapshot.Database.SaveLatency.SampleCapacity > 0);
        Assert.True(snapshot.Shards.TickLatency.SampleCapacity > 0);
        Assert.Equal(6, snapshot.Alerts.Items.Count);
        Assert.NotNull(snapshot.Overload);
        Assert.Equal(4, snapshot.Overload.Policy.Levels.Count);
        Assert.Equal("Normal", snapshot.Overload.Policy.Levels[0].State);
        Assert.Equal("ProtectiveLoginRejection", snapshot.Overload.Policy.Levels[3].State);

        string json = JsonSerializer.Serialize(snapshot, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.Contains("\"throughput\"", json, StringComparison.Ordinal);
        Assert.Contains("\"tick\"", json, StringComparison.Ordinal);
        Assert.Contains("\"entities\"", json, StringComparison.Ordinal);
        Assert.Contains("\"messages\"", json, StringComparison.Ordinal);
        Assert.Contains("\"gc\"", json, StringComparison.Ordinal);
        Assert.Contains("\"queues\"", json, StringComparison.Ordinal);
        Assert.Contains("\"database\"", json, StringComparison.Ordinal);
        Assert.Contains("\"shards\"", json, StringComparison.Ordinal);
        Assert.Contains("\"alerts\"", json, StringComparison.Ordinal);
        Assert.Contains("\"overload\"", json, StringComparison.Ordinal);
        Assert.Contains("\"p999Milliseconds\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void BoundedLatencyWindowCalculatesPercentilesAndExpiresOldSamples()
    {
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        var window = new BoundedLatencySampleWindow(8, TimeSpan.FromSeconds(10));
        for (int milliseconds = 1; milliseconds <= 10; milliseconds++)
        {
            window.RecordAt(milliseconds, now - 10 + milliseconds);
        }

        LatencyWindowSnapshot snapshot = window.CaptureAt(now);
        Assert.Equal(8, snapshot.SampleCapacity);
        Assert.Equal(8, snapshot.SampleCount);
        Assert.Equal(10, snapshot.TotalSamples);
        Assert.Equal(6, snapshot.P50Milliseconds);
        Assert.Equal(10, snapshot.P95Milliseconds);
        Assert.Equal(10, snapshot.P99Milliseconds);
        Assert.Equal(10, snapshot.P999Milliseconds);
        Assert.Equal(10, snapshot.MaximumMilliseconds);

        LatencyWindowSnapshot expired = window.CaptureAt(
            now + System.Diagnostics.Stopwatch.Frequency * 11L);
        Assert.Equal(0, expired.SampleCount);
        Assert.Equal(10, expired.TotalSamples);
    }

    [Fact]
    public void OperationalAlertsRequireSustainedViolationRecoverAndForceCriticalFailures()
    {
        var timeProvider = new ManualTimeProvider();
        var options = new GameAdminAlertOptions
        {
            TickP99Milliseconds = 20,
            TickP999Milliseconds = 40,
            TickP99MinimumSamples = 3,
            TickP999MinimumSamples = 3,
            SustainedBacklogDepth = 5,
            SustainedBacklogDuration = TimeSpan.FromSeconds(2),
            GcLongPauseMilliseconds = 100,
            ShardQueueUtilizationPercent = 50,
            ShardP99Milliseconds = 20,
            ShardP99MinimumSamples = 3,
            ShardOverloadDuration = TimeSpan.FromSeconds(2),
            DatabaseQueueDepth = 5,
            DatabaseQueueDuration = TimeSpan.FromSeconds(2)
        };
        var evaluator = new GameOperationalAlertEvaluator(options, timeProvider);
        LatencyWindowSnapshot overloadedLatency = new(
            60, 8, 3, 3, 10, 20, 25, 45, 150);
        var queues = new GameServerAdminQueueMetricsDto
        {
            WorldInputDepth = 6,
            DatabaseSaveDepth = 6
        };
        var shards = new GameServerAdminShardMetricsDto
        {
            Enabled = true,
            WorkerCount = 1,
            QueueCapacityPerWorker = 10,
            QueueDepth = 6,
            TickLatency = ToDto(overloadedLatency)
        };

        GameServerAdminAlertsDto first = evaluator.Evaluate(new GameOperationalAlertInput(
            overloadedLatency,
            overloadedLatency,
            queues,
            shards,
            0,
            0));
        Assert.Equal("Critical", first.Status);
        Assert.Equal("Firing", FindAlert(first, "tick_latency_p99").State);
        Assert.Equal("Firing", FindAlert(first, "tick_latency_p999").State);
        Assert.Equal("Firing", FindAlert(first, "gc_long_pause").State);
        Assert.Equal("Pending", FindAlert(first, "sustained_queue_backlog").State);
        Assert.Equal("Pending", FindAlert(first, "shard_overload").State);
        Assert.Equal("Pending", FindAlert(first, "database_queue").State);

        timeProvider.Advance(TimeSpan.FromSeconds(2));
        GameServerAdminAlertsDto sustained = evaluator.Evaluate(new GameOperationalAlertInput(
            overloadedLatency,
            overloadedLatency,
            queues,
            shards,
            0,
            0));
        Assert.True(FindAlert(sustained, "sustained_queue_backlog").IsActive);
        Assert.True(FindAlert(sustained, "shard_overload").IsActive);
        Assert.True(FindAlert(sustained, "database_queue").IsActive);

        LatencyWindowSnapshot normalLatency = new(60, 8, 3, 3, 5, 10, 15, 20, 20);
        var normalQueues = new GameServerAdminQueueMetricsDto();
        var normalShards = shards with
        {
            QueueDepth = 0,
            TickLatency = ToDto(normalLatency)
        };
        GameServerAdminAlertsDto recovered = evaluator.Evaluate(new GameOperationalAlertInput(
            normalLatency,
            normalLatency,
            normalQueues,
            normalShards,
            0,
            0));
        Assert.Equal(0, recovered.ActiveCount);
        Assert.All(recovered.Items, static alert => Assert.False(alert.IsActive));

        GameServerAdminAlertsDto forced = evaluator.Evaluate(new GameOperationalAlertInput(
            normalLatency,
            normalLatency,
            normalQueues,
            normalShards,
            1,
            2));
        Assert.True(FindAlert(forced, "shard_overload").IsActive);
        Assert.Equal("events", FindAlert(forced, "shard_overload").Unit);
        Assert.True(FindAlert(forced, "database_queue").IsActive);
        Assert.Equal(2, FindAlert(forced, "database_queue").ObservedValue);
    }

    [Fact]
    public void BoundedLatencyRecordingAllocatesZeroBytesAfterWarmupAndSurvivesConcurrency()
    {
        var window = new BoundedLatencySampleWindow(256, TimeSpan.FromMinutes(1));
        for (int index = 0; index < 2_048; index++)
        {
            window.Record(index & 63);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 100_000; index++)
        {
            window.Record(index & 63);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        Parallel.For(0, 8, worker =>
        {
            for (int index = 0; index < 10_000; index++)
            {
                window.Record(worker * 10 + index % 10);
            }
        });
        LatencyWindowSnapshot snapshot = window.Capture();
        Assert.InRange(snapshot.SampleCount, 1, snapshot.SampleCapacity);
        Assert.True(snapshot.TotalSamples >= 182_048);
        Assert.InRange(snapshot.P99Milliseconds, 0, 79);
    }

    [Fact]
    public void HotCounterAndDurationRecordingAllocatesZeroBytesAfterWarmup()
    {
        for (int index = 0; index < 2_048; index++)
        {
            using (GameServerMetrics.MeasureTick())
            {
            }
            GameServerMetrics.WorldInputEnqueued(0);
            GameServerMetrics.NetworkMessageReceived(0);
            GameServerMetrics.NetworkBatchSent(1, 64);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int index = 0; index < 100_000; index++)
        {
            using (GameServerMetrics.MeasureTick())
            {
            }
            GameServerMetrics.WorldInputEnqueued(0);
            GameServerMetrics.NetworkMessageReceived(0);
            GameServerMetrics.NetworkBatchSent(1, 64);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    [Fact]
    public void LocalAndAdminMetricsRoutesRemainAuthenticatedAndProxyTheStableContract()
    {
        string root = FindRepositoryRoot();
        string hostedService = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "GameAdminHostedService.cs"),
            Encoding.UTF8);
        string proxy = File.ReadAllText(
            Path.Combine(root, "src", "AdminWeb", "GameServerRuntimeProxyService.cs"),
            Encoding.UTF8);
        string adminProgram = File.ReadAllText(
            Path.Combine(root, "src", "AdminWeb", "Program.cs"),
            Encoding.UTF8);
        string gameProgram = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Program.cs"),
            Encoding.UTF8);

        Assert.Contains("app.Use(async (context, next)", hostedService, StringComparison.Ordinal);
        Assert.Contains("IsLoopback(context)", hostedService, StringComparison.Ordinal);
        Assert.Contains("IsAuthorized(context, adminToken)", hostedService, StringComparison.Ordinal);
        Assert.Contains("MapGet(\"/metrics/snapshot\"", hostedService, StringComparison.Ordinal);
        Assert.Contains("GetAsync<GameServerAdminMetricsSnapshotDto>(\"/metrics/snapshot\"", proxy, StringComparison.Ordinal);
        Assert.Contains("MapGet(\"/api/admin/observability/metrics\"", adminProgram, StringComparison.Ordinal);
        Assert.Contains("AddHostedService<GameAdminMetricsMonitorService>()", gameProgram, StringComparison.Ordinal);
        int routeIndex = adminProgram.IndexOf(
            "MapGet(\"/api/admin/observability/metrics\"",
            StringComparison.Ordinal);
        int authorizationIndex = adminProgram.IndexOf(
            ").RequireAuthorization(AdminPermissionNames.PageAccess);",
            routeIndex,
            StringComparison.Ordinal);
        Assert.True(routeIndex >= 0 && authorizationIndex > routeIndex);

        string boundedWindow = File.ReadAllText(
            Path.Combine(root, "src", "GameSvr", "Diagnostics", "BoundedLatencySampleWindow.cs"),
            Encoding.UTF8);
        Assert.Contains("SampleSlot[]", boundedWindow, StringComparison.Ordinal);
        Assert.Contains("ArrayPool<long>.Shared", boundedWindow, StringComparison.Ordinal);
        Assert.DoesNotContain("List<double>", boundedWindow, StringComparison.Ordinal);
        Assert.DoesNotContain("ConcurrentQueue", boundedWindow, StringComparison.Ordinal);
    }

    private static GameServerAdminAlertDto FindAlert(GameServerAdminAlertsDto alerts, string id) =>
        Assert.Single(alerts.Items, alert => alert.Id == id);

    private static GameServerAdminLatencyWindowDto ToDto(LatencyWindowSnapshot snapshot) => new()
    {
        RetentionSeconds = snapshot.RetentionSeconds,
        SampleCapacity = snapshot.SampleCapacity,
        SampleCount = snapshot.SampleCount,
        TotalSamples = snapshot.TotalSamples,
        P50Milliseconds = snapshot.P50Milliseconds,
        P95Milliseconds = snapshot.P95Milliseconds,
        P99Milliseconds = snapshot.P99Milliseconds,
        P999Milliseconds = snapshot.P999Milliseconds,
        MaximumMilliseconds = snapshot.MaximumMilliseconds
    };

    private static string FindRepositoryRoot()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("未找到 LyoMir2.sln。");
    }

    private sealed class ManualTimeProvider : TimeProvider
    {
        private DateTimeOffset _utcNow = new(2026, 7, 14, 0, 0, 0, TimeSpan.Zero);
        private long _timestamp = 1;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public override long GetTimestamp() => _timestamp;

        public void Advance(TimeSpan duration)
        {
            _utcNow += duration;
            _timestamp += duration.Ticks;
        }
    }
}
