using System.Diagnostics;
using AdminContracts;

namespace GameSvr;

public sealed class GameAdminMetricsService
{
    private readonly TimeProvider _timeProvider;
    private readonly GameAdminAlertOptions _alertOptions;
    private readonly GameOperationalAlertEvaluator _alertEvaluator;
    private readonly BoundedLatencySampleWindow _gcPauseLatency = new(512, TimeSpan.FromMinutes(5));
    private PreviousCapture _previous;
    private long _lastObservedGcIndex;
    private long _missedGcCollections;

    public GameAdminMetricsService()
        : this(GameAdminAlertOptions.FromEnvironment(), TimeProvider.System)
    {
    }

    internal GameAdminMetricsService(GameAdminAlertOptions alertOptions, TimeProvider timeProvider)
    {
        _alertOptions = alertOptions ?? throw new ArgumentNullException(nameof(alertOptions));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
        _alertEvaluator = new GameOperationalAlertEvaluator(_alertOptions, _timeProvider);
    }

    internal TimeSpan AlertPollingInterval => _alertOptions.PollingInterval;

    internal TimeSpan GcPollingInterval => _alertOptions.GcPollingInterval;

    internal void ObserveGcPauses()
    {
        RecordGcPauses(GC.GetGCMemoryInfo());
    }

    public GameServerAdminMetricsSnapshotDto GetSnapshot()
    {
        long capturedTimestamp = _timeProvider.GetTimestamp();
        DateTimeOffset generatedAtUtc = _timeProvider.GetUtcNow();
        GameServerMetricsSnapshot metrics = GameServerMetrics.CaptureSnapshot();
        var shardTotals = metrics.Shards.ToDictionary(
            static item => item.ShardId,
            static item => item.WorkItems,
            StringComparer.Ordinal);
        var current = new PreviousCapture(capturedTimestamp, metrics.Counters, shardTotals);
        PreviousCapture previous = Interlocked.Exchange(ref _previous, current);
        double windowSeconds = previous == null
            ? Math.Max(0.001d, metrics.ElapsedSeconds)
            : Math.Max(
                0.001d,
                _timeProvider.GetElapsedTime(previous.CapturedTimestamp, capturedTimestamp).TotalSeconds);
        GameServerMetricCountersSnapshot before = previous?.Counters ?? default;
        var userEngine = M2Share.UserEngine;
        using Process process = Process.GetCurrentProcess();
        process.Refresh();
        GCMemoryInfo gc = GC.GetGCMemoryInfo();
        RecordGcPauses(gc);
        LatencyWindowSnapshot gcPauseLatency = _gcPauseLatency.Capture();
        GameServerAdminShardDetailMetricsDto[] shards = metrics.Shards
            .Select(item => new GameServerAdminShardDetailMetricsDto
            {
                ShardId = item.ShardId,
                WorkerIndex = item.WorkerIndex,
                WorkItemsTotal = item.WorkItems,
                WorkItemsPerSecond = Rate(
                    item.WorkItems,
                    previous != null && previous.ShardWorkItems.TryGetValue(item.ShardId, out long value) ? value : 0,
                    windowSeconds),
                LastWorkDurationMilliseconds = item.LastWorkDurationMilliseconds,
                MaximumWorkDurationMilliseconds = item.MaximumWorkDurationMilliseconds
            })
            .ToArray();

        var snapshot = new GameServerAdminMetricsSnapshotDto
        {
            GeneratedAtUtc = generatedAtUtc,
            WindowSeconds = windowSeconds,
            Service = new GameServerAdminServiceMetricsDto
            {
                ProcessId = Environment.ProcessId,
                UptimeSeconds = Math.Max(0, (generatedAtUtc.UtcDateTime - process.StartTime.ToUniversalTime()).TotalSeconds),
                TotalProcessorTimeSeconds = process.TotalProcessorTime.TotalSeconds,
                WorkingSetBytes = Math.Max(0, process.WorkingSet64),
                PrivateMemoryBytes = Math.Max(0, process.PrivateMemorySize64),
                ThreadCount = process.Threads.Count,
                LogicalProcessorCount = Environment.ProcessorCount
            },
            Throughput = new GameServerAdminThroughputMetricsDto
            {
                TicksPerSecond = Rate(metrics.Counters.Ticks, before.Ticks, windowSeconds),
                WorldInputsPerSecond = Rate(
                    metrics.Counters.WorldInputsEnqueued,
                    before.WorldInputsEnqueued,
                    windowSeconds),
                WorldOutputsPerSecond = Rate(
                    metrics.Counters.WorldOutputsEnqueued,
                    before.WorldOutputsEnqueued,
                    windowSeconds),
                NetworkMessagesReceivedPerSecond = Rate(
                    metrics.Counters.NetworkMessagesReceived,
                    before.NetworkMessagesReceived,
                    windowSeconds),
                NetworkMessagesSentPerSecond = Rate(
                    metrics.Counters.NetworkMessagesSent,
                    before.NetworkMessagesSent,
                    windowSeconds),
                NetworkBytesSentPerSecond = Rate(
                    metrics.Counters.NetworkBytesSent,
                    before.NetworkBytesSent,
                    windowSeconds),
                DatabaseSavesPerSecond = Rate(
                    metrics.Counters.DatabaseSaves,
                    before.DatabaseSaves,
                    windowSeconds),
                ShardWorkItemsPerSecond = Rate(
                    metrics.Counters.ShardWorkItemsCompleted,
                    before.ShardWorkItemsCompleted,
                    windowSeconds)
            },
            Tick = new GameServerAdminTickMetricsDto
            {
                Total = metrics.Counters.Ticks,
                LastDurationMilliseconds = metrics.LastTickDurationMilliseconds,
                MaximumDurationMilliseconds = metrics.MaximumTickDurationMilliseconds,
                CatchUpTotal = metrics.Counters.SchedulerCatchUpTicks,
                SkippedTotal = metrics.Counters.SchedulerSkippedTicks,
                Latency = ToDto(metrics.TickLatency)
            },
            Entities = new GameServerAdminEntityMetricsDto
            {
                OnlinePlayers = userEngine?.OnlinePlayObject ?? 0,
                TotalPlayers = userEngine?.PlayObjectCount ?? 0,
                AiPlayers = userEngine?.AIPlayObjectCount ?? 0,
                LoadedMaps = M2Share.MapManager?.Maps?.Count ?? 0,
                MonsterDefinitions = userEngine?.MonsterList?.Count ?? 0,
                ActiveMonsters = userEngine?.MonsterCount ?? 0,
                MonsterSpawns = userEngine?.m_MonGenList?.Count ?? 0,
                Merchants = userEngine?.m_MerchantList?.Count ?? 0,
                Npcs = userEngine?.QuestNPCList?.Count ?? 0,
                MagicEvents = userEngine?.m_MagicEventList?.Count ?? 0
            },
            Messages = new GameServerAdminMessageMetricsDto
            {
                WorldInputsEnqueuedTotal = metrics.Counters.WorldInputsEnqueued,
                WorldInputsRejectedTotal = metrics.Counters.WorldInputsRejected,
                WorldOutputsEnqueuedTotal = metrics.Counters.WorldOutputsEnqueued,
                WorldOutputsRejectedTotal = metrics.Counters.WorldOutputsRejected,
                NetworkMessagesEnqueuedTotal = metrics.Counters.NetworkMessagesEnqueued,
                NetworkMessagesReceivedTotal = metrics.Counters.NetworkMessagesReceived,
                NetworkMessagesSentTotal = metrics.Counters.NetworkMessagesSent,
                NetworkMessagesRejectedTotal = metrics.Counters.NetworkMessagesRejected,
                NetworkBytesSentTotal = metrics.Counters.NetworkBytesSent,
                NetworkBytesRejectedTotal = metrics.Counters.NetworkBytesRejected,
                LogMessagesDroppedTotal = metrics.Counters.LogMessagesDropped
            },
            Gc = new GameServerAdminGcMetricsDto
            {
                ManagedHeapBytes = Math.Max(0, GC.GetTotalMemory(false)),
                TotalCommittedBytes = Math.Max(0, gc.TotalCommittedBytes),
                FragmentedBytes = Math.Max(0, gc.FragmentedBytes),
                TotalAllocatedBytes = Math.Max(0, GC.GetTotalAllocatedBytes(false)),
                MemoryLoadBytes = Math.Max(0, gc.MemoryLoadBytes),
                Gen0Collections = GC.CollectionCount(0),
                Gen1Collections = GC.CollectionCount(1),
                Gen2Collections = GC.CollectionCount(2),
                PauseTimePercentage = Math.Max(0, gc.PauseTimePercentage),
                PinnedObjectCount = Math.Max(0, gc.PinnedObjectsCount),
                FinalizationPendingCount = Math.Max(0, gc.FinalizationPendingCount),
                LastObservedCollectionIndex = Math.Max(0, gc.Index),
                PauseObservationMissedCollections = Math.Max(0, Interlocked.Read(ref _missedGcCollections)),
                PauseLatency = ToDto(gcPauseLatency)
            },
            Queues = new GameServerAdminQueueMetricsDto
            {
                WorldInputDepth = metrics.WorldInputQueueDepth,
                WorldOutputDepth = metrics.WorldOutputQueueDepth,
                WorldOutputBytes = metrics.WorldOutputQueueBytes,
                NetworkSendDepth = metrics.NetworkSendQueueDepth,
                NetworkSendBytes = metrics.NetworkSendQueueBytes,
                NetworkReceiveDepth = metrics.NetworkReceiveQueueDepth,
                DatabaseSaveDepth = metrics.DatabaseSaveQueueDepth,
                LogDepth = metrics.LogQueueDepth,
                ShardWorkDepth = metrics.ShardQueueDepth
            },
            Database = new GameServerAdminDatabaseMetricsDto
            {
                Provider = string.IsNullOrWhiteSpace(M2Share.g_Config.sDBType) ? "Unknown" : M2Share.g_Config.sDBType,
                SavesTotal = metrics.Counters.DatabaseSaves,
                FailuresTotal = metrics.Counters.DatabaseSaveFailures,
                QueueDepth = metrics.DatabaseSaveQueueDepth,
                LastSaveDurationMilliseconds = metrics.LastDatabaseSaveDurationMilliseconds,
                MaximumSaveDurationMilliseconds = metrics.MaximumDatabaseSaveDurationMilliseconds,
                SaveLatency = ToDto(metrics.DatabaseSaveLatency)
            },
            Shards = new GameServerAdminShardMetricsDto
            {
                Enabled = userEngine?.MapShardMetricsEnabled ?? false,
                WorkerCount = userEngine?.MapShardWorkerCount ?? 0,
                AssignedShardCount = userEngine?.MapShardAssignedCount ?? 0,
                QueueCapacityPerWorker = userEngine?.MapShardQueueCapacityPerWorker ?? 0,
                QueueDepth = metrics.ShardQueueDepth,
                AssignmentsTotal = metrics.Counters.ShardAssignments,
                WorkItemsQueuedTotal = metrics.Counters.ShardWorkItemsQueued,
                WorkItemsCompletedTotal = metrics.Counters.ShardWorkItemsCompleted,
                WorkItemsRejectedTotal = metrics.Counters.ShardWorkItemsRejected,
                TickTimeoutsTotal = metrics.Counters.ShardTickTimeouts,
                WorkerStopTimeoutsTotal = metrics.Counters.ShardWorkerStopTimeouts,
                MetricRegistrationRejectedTotal = metrics.Counters.ShardMetricRegistrationRejected,
                LastTickDurationMilliseconds = metrics.LastShardTickDurationMilliseconds,
                MaximumTickDurationMilliseconds = metrics.MaximumShardTickDurationMilliseconds,
                TickLatency = ToDto(metrics.ShardTickLatency),
                Items = shards
            },
            Overload = M2Share.OverloadProtection.GetSnapshot()
        };

        long newShardFailures = previous == null
            ? 0
            : Delta(metrics.Counters.ShardWorkItemsRejected, before.ShardWorkItemsRejected)
              + Delta(metrics.Counters.ShardTickTimeouts, before.ShardTickTimeouts)
              + Delta(metrics.Counters.ShardWorkerStopTimeouts, before.ShardWorkerStopTimeouts);
        long newDatabaseFailures = previous == null
            ? 0
            : Delta(metrics.Counters.DatabaseSaveFailures, before.DatabaseSaveFailures);
        return snapshot with
        {
            Alerts = _alertEvaluator.Evaluate(new GameOperationalAlertInput(
                metrics.TickLatency,
                gcPauseLatency,
                snapshot.Queues,
                snapshot.Shards,
                newShardFailures,
                newDatabaseFailures))
        };
    }

    private static double Rate(long current, long previous, double windowSeconds) =>
        Math.Max(0, current - previous) / Math.Max(0.001d, windowSeconds);

    private void RecordGcPauses(GCMemoryInfo gc)
    {
        long collectionIndex = gc.Index;
        if (collectionIndex <= 0)
        {
            return;
        }

        long observed = Interlocked.Read(ref _lastObservedGcIndex);
        while (collectionIndex > observed)
        {
            long exchanged = Interlocked.CompareExchange(
                ref _lastObservedGcIndex,
                collectionIndex,
                observed);
            if (exchanged == observed)
            {
                if (observed > 0 && collectionIndex > observed + 1)
                {
                    Interlocked.Add(ref _missedGcCollections, collectionIndex - observed - 1);
                }

                foreach (TimeSpan pause in gc.PauseDurations)
                {
                    if (pause > TimeSpan.Zero)
                    {
                        _gcPauseLatency.Record(pause.TotalMilliseconds);
                    }
                }

                return;
            }

            observed = exchanged;
        }
    }

    private static GameServerAdminLatencyWindowDto ToDto(LatencyWindowSnapshot snapshot)
    {
        return new GameServerAdminLatencyWindowDto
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
    }

    private static long Delta(long current, long previous) => Math.Max(0, current - previous);

    private sealed record PreviousCapture(
        long CapturedTimestamp,
        GameServerMetricCountersSnapshot Counters,
        IReadOnlyDictionary<string, long> ShardWorkItems);
}
