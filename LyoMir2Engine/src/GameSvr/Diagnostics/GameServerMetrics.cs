using System.Diagnostics;
using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using GameSvr.Runtime;
using GameSvr.Simulation;
using SystemModule;

namespace GameSvr;

internal enum WorldStage
{
    Inputs,
    Humans,
    Monsters,
    Merchants,
    Npcs,
    Missions,
    Events,
    MapDoors,
    Outputs
}

internal enum WorldTickStage
{
    Inputs,
    Movement,
    Ai,
    Combat,
    Buff,
    Scripts,
    StructuralChanges,
    InterestManagement,
    Outputs,
    Snapshots
}

internal static class GameServerMetrics
{
    private const int SnapshotTicks = 0;
    private const int SnapshotWorldInputsEnqueued = 1;
    private const int SnapshotWorldInputsRejected = 2;
    private const int SnapshotWorldOutputsEnqueued = 3;
    private const int SnapshotWorldOutputsRejected = 4;
    private const int SnapshotNetworkMessagesEnqueued = 5;
    private const int SnapshotNetworkMessagesSent = 6;
    private const int SnapshotNetworkMessagesRejected = 7;
    private const int SnapshotNetworkMessagesReceived = 8;
    private const int SnapshotNetworkBytesSent = 9;
    private const int SnapshotNetworkBytesRejected = 10;
    private const int SnapshotDatabaseSaves = 11;
    private const int SnapshotDatabaseSaveFailures = 12;
    private const int SnapshotSchedulerCatchUpTicks = 13;
    private const int SnapshotSchedulerSkippedTicks = 14;
    private const int SnapshotShardAssignments = 15;
    private const int SnapshotShardWorkItemsQueued = 16;
    private const int SnapshotShardWorkItemsCompleted = 17;
    private const int SnapshotShardWorkItemsRejected = 18;
    private const int SnapshotShardTickTimeouts = 19;
    private const int SnapshotShardWorkerStopTimeouts = 20;
    private const int SnapshotShardMetricRegistrationRejected = 21;
    private const int SnapshotLogMessagesDropped = 22;
    internal const int SnapshotCounterCount = 23;
    private const int MaximumShardMetricCount = 256;

    internal const string MeterName = "LyoMir2.GameSvr";
    private static readonly Meter Meter = new(MeterName, "1.0.0");
    private static readonly DateTimeOffset MetricsStartedAtUtc = DateTimeOffset.UtcNow;
    private static readonly long MetricsStartedTimestamp = Stopwatch.GetTimestamp();
    private static readonly BoundedLatencySampleWindow TickLatencyWindow = new(4096, TimeSpan.FromMinutes(1));
    private static readonly BoundedLatencySampleWindow DatabaseSaveLatencyWindow = new(4096, TimeSpan.FromMinutes(1));
    private static readonly BoundedLatencySampleWindow ShardTickLatencyWindow = new(8192, TimeSpan.FromMinutes(1));
    private static readonly ConcurrentDictionary<string, ShardMetricState> ShardMetrics =
        new(StringComparer.Ordinal);
    private static readonly Counter<long> TickCounter = Meter.CreateCounter<long>("lyomir2.world.ticks");
    private static readonly Histogram<double> TickDuration = Meter.CreateHistogram<double>("lyomir2.world.tick.duration", "ms");
    private static readonly Histogram<double> InputsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.inputs.duration", "ms");
    private static readonly Histogram<double> HumansDuration = Meter.CreateHistogram<double>("lyomir2.world.system.humans.duration", "ms");
    private static readonly Histogram<double> MonstersDuration = Meter.CreateHistogram<double>("lyomir2.world.system.monsters.duration", "ms");
    private static readonly Histogram<double> MerchantsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.merchants.duration", "ms");
    private static readonly Histogram<double> NpcsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.npcs.duration", "ms");
    private static readonly Histogram<double> MissionsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.missions.duration", "ms");
    private static readonly Histogram<double> EventsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.events.duration", "ms");
    private static readonly Histogram<double> MapDoorsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.map_doors.duration", "ms");
    private static readonly Histogram<double> OutputsDuration = Meter.CreateHistogram<double>("lyomir2.world.system.outputs.duration", "ms");
    private static readonly Histogram<double> TickStageInputsDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.inputs.duration", "ms");
    private static readonly Histogram<double> TickStageMovementDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.movement.duration", "ms");
    private static readonly Histogram<double> TickStageAiDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.ai.duration", "ms");
    private static readonly Histogram<double> TickStageCombatDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.combat.duration", "ms");
    private static readonly Histogram<double> TickStageBuffDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.buff.duration", "ms");
    private static readonly Histogram<double> TickStageScriptsDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.scripts.duration", "ms");
    private static readonly Histogram<double> TickStageStructuralChangesDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.structural_changes.duration", "ms");
    private static readonly Histogram<double> TickStageInterestManagementDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.interest_management.duration", "ms");
    private static readonly Histogram<double> TickStageOutputsDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.outputs.duration", "ms");
    private static readonly Histogram<double> TickStageSnapshotsDuration = Meter.CreateHistogram<double>("lyomir2.world.stage.snapshots.duration", "ms");
    private static readonly Histogram<double> TickStageBudgetUtilization = Meter.CreateHistogram<double>("lyomir2.world.stage.budget.utilization", "%");
    private static readonly Counter<long> TickStageBudgetOverruns = Meter.CreateCounter<long>("lyomir2.world.stage.budget.overruns");
    private static readonly Counter<long> TickStageBudgetSustainedViolations = Meter.CreateCounter<long>("lyomir2.world.stage.budget.sustained_violations");
    private static readonly Counter<long> WorldInputsEnqueued = Meter.CreateCounter<long>("lyomir2.world.inputs.enqueued");
    private static readonly Counter<long> WorldInputsRejected = Meter.CreateCounter<long>("lyomir2.world.inputs.rejected");
    private static readonly Counter<long> WorldOutputsEnqueued = Meter.CreateCounter<long>("lyomir2.world.outputs.enqueued");
    private static readonly Counter<long> WorldOutputsRejected = Meter.CreateCounter<long>("lyomir2.world.outputs.rejected");
    private static readonly Counter<long> WorldOutputBytesRejected = Meter.CreateCounter<long>("lyomir2.world.outputs.bytes.rejected", "By");
    private static readonly Counter<long> WorldOutputFallbacks = Meter.CreateCounter<long>("lyomir2.world.outputs.fallbacks");
    private static readonly Counter<long> WorldOutputsCoalesced = Meter.CreateCounter<long>("lyomir2.world.outputs.coalesced");
    private static readonly Counter<long> WorldOutputsSuperseded = Meter.CreateCounter<long>("lyomir2.world.outputs.superseded");
    private static readonly Counter<long> WorldOutputBytesCoalesced = Meter.CreateCounter<long>("lyomir2.world.outputs.coalesced.bytes", "By");
    private static readonly Counter<long> BroadcastPayloadsSerialized = Meter.CreateCounter<long>("lyomir2.broadcast.payloads.serialized");
    private static readonly Counter<long> BroadcastPayloadsReused = Meter.CreateCounter<long>("lyomir2.broadcast.payloads.reused");
    private static readonly Counter<long> BroadcastPayloadBytesSerialized = Meter.CreateCounter<long>("lyomir2.broadcast.payload.bytes.serialized", "By");
    private static readonly Counter<long> BroadcastPayloadBytesReused = Meter.CreateCounter<long>("lyomir2.broadcast.payload.bytes.reused", "By");
    private static readonly Counter<long> BroadcastPayloadCacheRejections = Meter.CreateCounter<long>("lyomir2.broadcast.payload.cache.rejected");
    private static readonly Counter<long> BroadcastBatches = Meter.CreateCounter<long>("lyomir2.broadcast.batches");
    private static readonly Histogram<long> BroadcastBatchMessageCount = Meter.CreateHistogram<long>("lyomir2.broadcast.batch.messages");
    private static readonly Histogram<long> BroadcastBatchBytes = Meter.CreateHistogram<long>("lyomir2.broadcast.batch.bytes", "By");
    private static readonly Counter<long> NetworkMessagesEnqueued = Meter.CreateCounter<long>("lyomir2.network.messages.enqueued");
    private static readonly Counter<long> NetworkMessagesSent = Meter.CreateCounter<long>("lyomir2.network.messages.sent");
    private static readonly Counter<long> NetworkMessagesRejected = Meter.CreateCounter<long>("lyomir2.network.messages.rejected");
    private static readonly Counter<long> NetworkMessagesReceived = Meter.CreateCounter<long>("lyomir2.network.messages.received");
    private static readonly Counter<long> NetworkBytesSent = Meter.CreateCounter<long>("lyomir2.network.bytes.sent", "By");
    private static readonly Counter<long> NetworkBytesRejected = Meter.CreateCounter<long>("lyomir2.network.bytes.rejected", "By");
    private static readonly Counter<long> NetworkReceiveLeasesRented = Meter.CreateCounter<long>("lyomir2.network.receive.leases.rented");
    private static readonly Counter<long> NetworkReceiveLeasesReturned = Meter.CreateCounter<long>("lyomir2.network.receive.leases.returned");
    private static readonly Counter<long> NetworkReceiveDispatchFailures = Meter.CreateCounter<long>("lyomir2.network.receive.dispatch.failures");
    private static readonly Counter<long> NetworkReceiveDisconnectFailures = Meter.CreateCounter<long>("lyomir2.network.receive.disconnect.failures");
    private static readonly Counter<long> NetworkBatchesSent = Meter.CreateCounter<long>("lyomir2.network.send.batches");
    private static readonly Histogram<long> NetworkBatchMessageCount = Meter.CreateHistogram<long>("lyomir2.network.send.batch.messages");
    private static readonly Histogram<long> NetworkBatchBytes = Meter.CreateHistogram<long>("lyomir2.network.send.batch.bytes", "By");
    private static readonly Histogram<double> NetworkSendDuration = Meter.CreateHistogram<double>("lyomir2.network.send.duration", "ms");
    private static readonly Counter<long> DatabaseSaveFailures = Meter.CreateCounter<long>("lyomir2.database.save.failures");
    private static readonly Histogram<double> SchedulerLag = Meter.CreateHistogram<double>("lyomir2.world.scheduler.lag", "ms");
    private static readonly Histogram<double> SchedulerExecutionDuration = Meter.CreateHistogram<double>("lyomir2.world.scheduler.execution.duration", "ms");
    private static readonly Counter<long> SchedulerCatchUpTicks = Meter.CreateCounter<long>("lyomir2.world.scheduler.catch_up.ticks");
    private static readonly Counter<long> SchedulerSkippedTicks = Meter.CreateCounter<long>("lyomir2.world.scheduler.skipped.ticks");
    private static readonly Counter<long> MapShardAssignments = Meter.CreateCounter<long>("lyomir2.world.shards.assigned");
    private static readonly Counter<long> MapShardWorkItemsQueued = Meter.CreateCounter<long>("lyomir2.world.shards.work.queued");
    private static readonly Counter<long> MapShardWorkItemsCompleted = Meter.CreateCounter<long>("lyomir2.world.shards.work.completed");
    private static readonly Counter<long> MapShardWorkItemsRejected = Meter.CreateCounter<long>("lyomir2.world.shards.work.rejected");
    private static readonly Counter<long> MapShardTickTimeouts = Meter.CreateCounter<long>("lyomir2.world.shards.tick.timeouts");
    private static readonly Counter<long> MapShardWorkerStopTimeouts = Meter.CreateCounter<long>("lyomir2.world.shards.worker.stop_timeouts");
    private static readonly UpDownCounter<long> MapShardWorkersActive = Meter.CreateUpDownCounter<long>("lyomir2.world.shards.workers.active");
    private static readonly Counter<long> MapShardWriteLeases = Meter.CreateCounter<long>("lyomir2.world.shards.write_leases");
    private static readonly Counter<long> MapShardWriteOwnershipViolations = Meter.CreateCounter<long>("lyomir2.world.shards.write_ownership.violations");
    private static readonly Histogram<double> MapShardTickDuration = Meter.CreateHistogram<double>("lyomir2.world.shards.tick.duration", "ms");
    private static readonly Histogram<double> MapShardWorkDuration = Meter.CreateHistogram<double>("lyomir2.world.shards.work.duration", "ms");
    private static readonly Histogram<long> MapShardWorkItemsPerTick = Meter.CreateHistogram<long>("lyomir2.world.shards.work_per_tick");
    private static readonly Counter<long> MapSimulationThrottleDeferrals = Meter.CreateCounter<long>("lyomir2.world.maps.throttle.deferrals");
    private static readonly Counter<long> MapSimulationThrottleRuns = Meter.CreateCounter<long>("lyomir2.world.maps.throttle.runs");
    private static readonly Counter<long> MapSimulationCriticalBypasses = Meter.CreateCounter<long>("lyomir2.world.maps.throttle.critical_bypasses");
    private static readonly Counter<long> CrossMapTransfersCompleted = Meter.CreateCounter<long>("lyomir2.world.cross_map.completed");
    private static readonly Counter<long> CrossMapTransfersFailed = Meter.CreateCounter<long>("lyomir2.world.cross_map.failed");
    private static readonly Counter<long> CrossMapTransfersRolledBack = Meter.CreateCounter<long>("lyomir2.world.cross_map.rolled_back");
    private static readonly Counter<long> MonsterEcsShadowTicks = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.ticks");
    private static readonly Counter<long> MonsterEcsShadowDivergences = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.divergences");
    private static readonly Counter<long> MonsterEcsShadowSpawned = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.spawned");
    private static readonly Counter<long> MonsterEcsShadowDestroyed = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.destroyed");
    private static readonly Counter<long> MonsterEcsShadowSynchronized = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.synchronized");
    private static readonly Counter<long> MonsterEcsShadowRejected = Meter.CreateCounter<long>("lyomir2.world.monsters.ecs_shadow.rejected");
    private static readonly Histogram<long> MonsterEcsShadowObserved = Meter.CreateHistogram<long>("lyomir2.world.monsters.ecs_shadow.observed");
    private static readonly Counter<long> ScriptEcsCommandsSubmitted = Meter.CreateCounter<long>("lyomir2.script.ecs_commands.submitted");
    private static readonly Counter<long> ScriptEcsCommandsRejected = Meter.CreateCounter<long>("lyomir2.script.ecs_commands.rejected");
    private static readonly Counter<long> ScriptEcsCommandsApplied = Meter.CreateCounter<long>("lyomir2.script.ecs_commands.applied");
    private static readonly Counter<long> ScriptEcsCommandsInvalid = Meter.CreateCounter<long>("lyomir2.script.ecs_commands.invalid");
    private static readonly Counter<long> ScriptEcsCommandsStale = Meter.CreateCounter<long>("lyomir2.script.ecs_commands.stale");
    private static readonly Histogram<long> ScriptEcsCommandsRemaining = Meter.CreateHistogram<long>("lyomir2.script.ecs_commands.remaining");
    private static readonly Counter<long> WorldObjectEcsShadowTicks = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_shadow.ticks");
    private static readonly Counter<long> WorldObjectEcsShadowDivergences = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_shadow.divergences");
    private static readonly Counter<long> WorldObjectEcsShadowUpserted = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_shadow.upserted");
    private static readonly Counter<long> WorldObjectEcsShadowDestroyed = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_shadow.destroyed");
    private static readonly Counter<long> WorldObjectEcsShadowRejected = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_shadow.rejected");
    private static readonly Histogram<long> WorldObjectEcsShadowAlive = Meter.CreateHistogram<long>("lyomir2.world.objects.ecs_shadow.alive");
    private static readonly Counter<long> WorldObjectEcsAuthorityHydrated = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_authority.hydrated");
    private static readonly Counter<long> WorldObjectEcsAuthorityFallbacks = Meter.CreateCounter<long>("lyomir2.world.objects.ecs_authority.fallbacks");
    private static readonly Counter<long> ProjectileSubmitted = Meter.CreateCounter<long>("lyomir2.world.projectiles.submitted");
    private static readonly Counter<long> ProjectileSubmissionFallbacks = Meter.CreateCounter<long>("lyomir2.world.projectiles.submission_fallbacks");
    private static readonly Counter<long> ProjectileAuthorityApplied = Meter.CreateCounter<long>("lyomir2.world.projectiles.authority_applied");
    private static readonly Counter<long> ProjectileShadowProjected = Meter.CreateCounter<long>("lyomir2.world.projectiles.shadow_projected");
    private static readonly Counter<long> ProjectileOutputTruncations = Meter.CreateCounter<long>("lyomir2.world.projectiles.output_truncations");
    private static readonly Histogram<long> ProjectileMoved = Meter.CreateHistogram<long>("lyomir2.world.projectiles.moved");
    private static readonly Histogram<long> ProjectileExpired = Meter.CreateHistogram<long>("lyomir2.world.projectiles.expired");
    private static readonly Histogram<long> ProjectileAlive = Meter.CreateHistogram<long>("lyomir2.world.projectiles.alive");
    private static readonly Histogram<long> ProjectilePending = Meter.CreateHistogram<long>("lyomir2.world.projectiles.pending");
    private static readonly Counter<long> PlayerEcsProjectionTicks = Meter.CreateCounter<long>("lyomir2.world.players.ecs_projection.ticks");
    private static readonly Counter<long> PlayerEcsProjectionUpserted = Meter.CreateCounter<long>("lyomir2.world.players.ecs_projection.upserted");
    private static readonly Counter<long> PlayerEcsProjectionRemoved = Meter.CreateCounter<long>("lyomir2.world.players.ecs_projection.removed");
    private static readonly Counter<long> PlayerEcsProjectionRejected = Meter.CreateCounter<long>("lyomir2.world.players.ecs_projection.rejected");
    private static readonly Counter<long> PlayerEcsProjectionMismatches = Meter.CreateCounter<long>("lyomir2.world.players.ecs_projection.mismatches");
    private static readonly Histogram<long> PlayerEcsProjectionObserved = Meter.CreateHistogram<long>("lyomir2.world.players.ecs_projection.observed");
    private static readonly Histogram<long> PlayerEcsProjectionAlive = Meter.CreateHistogram<long>("lyomir2.world.players.ecs_projection.alive");
    private static long _visibilityObserverSyncs;
    private static long _visibilityEntered;
    private static long _visibilityLeft;
    private static long _visibilityChanged;
    private static long _visibilityResyncs;
    private static long _visibilityActorMismatches;
    private static long _visibilityItemMismatches;
    private static long _visibilityEventMismatches;
    private static long _visibilityRejections;
    private static long _visibilityAuthorityApplies;
    private static long _visibilityAuthorityFallbacks;
    private static long _visibilityAuthorityResyncs;
    private static long _unifiedActorSpatialQueries;
    private static long _unifiedActorSpatialCandidates;
    private static long _unifiedActorSpatialResults;
    private static long _unifiedActorSpatialAuthorityApplies;
    private static long _unifiedActorSpatialAuthorityFallbacks;
    private static long _unifiedActorSpatialShadowChecks;
    private static long _unifiedActorSpatialShadowMismatches;
    private static int _sellOffMarketWriterEnabled;
    private static int _sellOffMarketWriterCapacity;
    private static int _sellOffMarketWriterPending;
    private static long _sellOffMarketWriterEnqueued;
    private static long _sellOffMarketWriterRejected;
    private static long _sellOffMarketWriterDrained;
    private static long _sellOffMarketWriterFailed;
    private static long _sellOffMarketWriterStopTimeouts;
    private static int _sellOffMarketWriterRunning;
    private static int _sellOffMarketWriterThreadId;
    private static int _globalDomainStateWriterEnabled;
    private static int _globalDomainStateWriterCapacity;
    private static int _globalDomainStateWriterPending;
    private static long _globalDomainStateWriterEnqueued;
    private static long _globalDomainStateWriterRejected;
    private static long _globalDomainStateWriterDrained;
    private static long _globalDomainStateWriterFailed;
    private static int _globalDomainStateWriterRunning;
    private static int _globalDomainStateWriterThreadId;
    private static int _globalPostCommitCapacity;
    private static int _globalPostCommitPending;
    private static long _globalPostCommitEnqueued;
    private static long _globalPostCommitBackpressureWaits;
    private static long _globalPostCommitRejected;
    private static long _globalPostCommitDrained;
    private static long _globalPostCommitFailed;
    private static long _globalPostCommitStopTimeouts;
    private static int _globalPostCommitRunning;
    private static int _globalPostCommitThreadId;
    private static long _monsterTargetQueries;
    private static long _monsterTargetSpatialCandidates;
    private static long _monsterTargetStaticCandidates;
    private static long _monsterTargetProperChecks;
    private static long _monsterTargetFactionFilteredQueries;
    private static long _monsterTargetAuthoritySelections;
    private static long _monsterTargetAuthorityNoTargets;
    private static long _monsterTargetAuthorityFallbacks;
    private static long _monsterTargetTruncations;
    private static long _monsterTargetShadowChecks;
    private static long _monsterTargetShadowMismatches;
    private static long _monsterPathRequestsAccepted;
    private static long _monsterPathRequestsRejected;
    private static long _monsterPathBatchesProcessed;
    private static long _monsterPathSearches;
    private static long _monsterPathCacheHits;
    private static long _monsterPathPathsFound;
    private static long _monsterPathPathsNotFound;
    private static long _monsterPathResultsDropped;
    private static long _monsterPathNodesExpanded;
    private static long _monsterPathAuthorityApplied;
    private static long _monsterPathAuthorityWaits;
    private static long _monsterPathLegacyFallbacks;
    private static long _monsterPathGenerationRejects;
    private static long _monsterPathMapVersionRejects;
    private static long _monsterPathPositionRejects;
    private static long _monsterPathTimeouts;
    private static long _monsterPathSnapshotRebuilds;
    private static long _monsterPathSnapshotRejections;
    private static long _combatHitsSubmitted;
    private static long _combatDamagesSubmitted;
    private static long _combatDeathsSubmitted;
    private static long _combatHitsProcessed;
    private static long _combatDamagesProcessed;
    private static long _combatDeathsProcessed;
    private static long _combatCapacityRejections;
    private static long _combatGenerationRejections;
    private static long _combatAuthorityApplied;
    private static long _combatLegacyFallbacks;
    private static long _combatShadowChecks;
    private static long _combatShadowMismatches;
    private static long _combatBudgetExhaustions;
    private static long _combatDomainEventsSubmitted;
    private static long _combatDomainEventsProcessed;
    private static long _combatDomainEventStagesProcessed;
    private static long _combatDomainEventCapacityRejections;
    private static long _combatDomainEventGenerationRejections;
    private static long _combatDomainEventStageAborts;
    private static long _combatDomainEventAuthorityApplied;
    private static long _combatDomainEventLegacyFallbacks;
    private static long _combatDomainEventShadowChecks;
    private static long _combatDomainEventShadowMismatches;
    private static long _combatDomainEventBudgetExhaustions;
    private static long _aoeQueries;
    private static long _aoeSpatialCandidates;
    private static long _aoeTargetsWritten;
    private static long _aoeComponentBatches;
    private static long _aoeAuthorityApplies;
    private static long _aoeLegacyFallbacks;
    private static long _aoeCapacityRejections;
    private static long _aoeGenerationRejections;
    private static long _aoeShadowChecks;
    private static long _aoeShadowMismatches;
    private static long _buffAdvances;
    private static long _buffBucketsVisited;
    private static long _buffEntriesInspected;
    private static long _buffExpired;
    private static long _buffScheduled;
    private static long _buffCancelled;
    private static long _buffActorsHydrated;
    private static long _buffAuthorityActors;
    private static long _buffLegacyActors;
    private static long _buffShadowDue;
    private static long _buffShadowDivergences;
    private static long _buffFallbacks;
    private static long _buffActiveEntries;
    private static long _buffTrackedActors;
    private static readonly Counter<long> CrossMapTransferDuplicates = Meter.CreateCounter<long>("lyomir2.world.cross_map.duplicates");
    private static readonly Counter<long> CrossMapTransferSteps = Meter.CreateCounter<long>("lyomir2.world.cross_map.steps");
    private static readonly Histogram<double> DatabaseSaveDuration = Meter.CreateHistogram<double>("lyomir2.database.save.duration", "ms");
    private static readonly Counter<long> LogMessagesDropped = Meter.CreateCounter<long>("lyomir2.log.messages.dropped");
    private static readonly Counter<long> LogMessagesSampled = Meter.CreateCounter<long>("lyomir2.log.messages.sampled");
    private static readonly Counter<long> LogCriticalFallbacks = Meter.CreateCounter<long>("lyomir2.log.critical.fallbacks");
    private static readonly Counter<long> LogBatchesWritten = Meter.CreateCounter<long>("lyomir2.log.batches.written");
    private static readonly Histogram<long> LogBatchMessageCount = Meter.CreateHistogram<long>("lyomir2.log.batch.messages");
    private static readonly Counter<long> LogWriteFailures = Meter.CreateCounter<long>("lyomir2.log.write.failures");
    private static int _worldInputQueueDepth;
    private static int _worldOutputQueueDepth;
    private static long _worldOutputQueueBytes;
    private static int _networkSendQueueDepth;
    private static long _networkSendQueueBytes;
    private static int _networkReceiveQueueDepth;
    private static long _networkReceiveQueueBytes;
    private static int _databaseSaveQueueDepth;
    private static int _logQueueDepth;
    private static int _mapShardQueueDepth;
    private static int _registeredShardMetricCount;
    private static long _lastTickDurationMicroseconds;
    private static long _maximumTickDurationMicroseconds;
    private static long _lastDatabaseSaveDurationMicroseconds;
    private static long _maximumDatabaseSaveDurationMicroseconds;
    private static long _lastShardTickDurationMicroseconds;
    private static long _maximumShardTickDurationMicroseconds;
    private static Measurement<double>[] _tickStageBudgetLimits = Array.Empty<Measurement<double>>();

    static GameServerMetrics()
    {
        Meter.CreateObservableGauge("lyomir2.world.stage.budget.limit", () => Volatile.Read(ref _tickStageBudgetLimits), "ms");
        Meter.CreateObservableGauge("lyomir2.world.input.queue.depth", () => Volatile.Read(ref _worldInputQueueDepth));
        Meter.CreateObservableGauge("lyomir2.world.output.queue.depth", () => Volatile.Read(ref _worldOutputQueueDepth));
        Meter.CreateObservableGauge("lyomir2.world.output.queue.bytes", () => Interlocked.Read(ref _worldOutputQueueBytes), "By");
        Meter.CreateObservableGauge("lyomir2.network.send.queue.depth", () => Volatile.Read(ref _networkSendQueueDepth));
        Meter.CreateObservableGauge("lyomir2.network.send.queue.bytes", () => Interlocked.Read(ref _networkSendQueueBytes), "By");
        Meter.CreateObservableGauge("lyomir2.network.receive.queue.depth", () => Volatile.Read(ref _networkReceiveQueueDepth));
        Meter.CreateObservableGauge("lyomir2.network.receive.queue.bytes", () => Interlocked.Read(ref _networkReceiveQueueBytes), "By");
        Meter.CreateObservableGauge("lyomir2.database.save.queue.depth", () => Volatile.Read(ref _databaseSaveQueueDepth));
        Meter.CreateObservableGauge("lyomir2.log.queue.depth", () => Volatile.Read(ref _logQueueDepth));
        Meter.CreateObservableGauge("lyomir2.world.shards.queue.depth", () => Volatile.Read(ref _mapShardQueueDepth));
        Meter.CreateObservableGauge("lyomir2.visibility.observer.syncs", () => Interlocked.Read(ref _visibilityObserverSyncs));
        Meter.CreateObservableGauge("lyomir2.visibility.delta.entered", () => Interlocked.Read(ref _visibilityEntered));
        Meter.CreateObservableGauge("lyomir2.visibility.delta.left", () => Interlocked.Read(ref _visibilityLeft));
        Meter.CreateObservableGauge("lyomir2.visibility.delta.changed", () => Interlocked.Read(ref _visibilityChanged));
        Meter.CreateObservableGauge("lyomir2.visibility.resyncs", () => Interlocked.Read(ref _visibilityResyncs));
        Meter.CreateObservableGauge("lyomir2.visibility.mismatch.actors", () => Interlocked.Read(ref _visibilityActorMismatches));
        Meter.CreateObservableGauge("lyomir2.visibility.mismatch.items", () => Interlocked.Read(ref _visibilityItemMismatches));
        Meter.CreateObservableGauge("lyomir2.visibility.mismatch.events", () => Interlocked.Read(ref _visibilityEventMismatches));
        Meter.CreateObservableGauge("lyomir2.visibility.rejections", () => Interlocked.Read(ref _visibilityRejections));
        Meter.CreateObservableGauge("lyomir2.visibility.authority.applies", () => Interlocked.Read(ref _visibilityAuthorityApplies));
        Meter.CreateObservableGauge("lyomir2.visibility.authority.fallbacks", () => Interlocked.Read(ref _visibilityAuthorityFallbacks));
        Meter.CreateObservableGauge("lyomir2.visibility.authority.resyncs", () => Interlocked.Read(ref _visibilityAuthorityResyncs));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.queries", () => Interlocked.Read(ref _unifiedActorSpatialQueries));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.candidates", () => Interlocked.Read(ref _unifiedActorSpatialCandidates));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.results", () => Interlocked.Read(ref _unifiedActorSpatialResults));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.authority_applies", () => Interlocked.Read(ref _unifiedActorSpatialAuthorityApplies));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.authority_fallbacks", () => Interlocked.Read(ref _unifiedActorSpatialAuthorityFallbacks));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.shadow_checks", () => Interlocked.Read(ref _unifiedActorSpatialShadowChecks));
        Meter.CreateObservableGauge("lyomir2.world.spatial.actor.shadow_mismatches", () => Interlocked.Read(ref _unifiedActorSpatialShadowMismatches));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.enabled", () => Volatile.Read(ref _sellOffMarketWriterEnabled));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.capacity", () => Volatile.Read(ref _sellOffMarketWriterCapacity));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.pending", () => Volatile.Read(ref _sellOffMarketWriterPending));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.enqueued", () => Interlocked.Read(ref _sellOffMarketWriterEnqueued));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.rejected", () => Interlocked.Read(ref _sellOffMarketWriterRejected));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.drained", () => Interlocked.Read(ref _sellOffMarketWriterDrained));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.failed", () => Interlocked.Read(ref _sellOffMarketWriterFailed));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.stop_timeouts", () => Interlocked.Read(ref _sellOffMarketWriterStopTimeouts));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.running", () => Volatile.Read(ref _sellOffMarketWriterRunning));
        Meter.CreateObservableGauge("lyomir2.global.market.writer.thread_id", () => Volatile.Read(ref _sellOffMarketWriterThreadId));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.enabled", () => Volatile.Read(ref _globalDomainStateWriterEnabled));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.capacity", () => Volatile.Read(ref _globalDomainStateWriterCapacity));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.pending", () => Volatile.Read(ref _globalDomainStateWriterPending));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.enqueued", () => Interlocked.Read(ref _globalDomainStateWriterEnqueued));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.rejected", () => Interlocked.Read(ref _globalDomainStateWriterRejected));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.drained", () => Interlocked.Read(ref _globalDomainStateWriterDrained));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.failed", () => Interlocked.Read(ref _globalDomainStateWriterFailed));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.running", () => Volatile.Read(ref _globalDomainStateWriterRunning));
        Meter.CreateObservableGauge("lyomir2.global.domain.state_writer.thread_id", () => Volatile.Read(ref _globalDomainStateWriterThreadId));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.capacity", () => Volatile.Read(ref _globalPostCommitCapacity));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.pending", () => Volatile.Read(ref _globalPostCommitPending));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.enqueued", () => Interlocked.Read(ref _globalPostCommitEnqueued));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.backpressure_waits", () => Interlocked.Read(ref _globalPostCommitBackpressureWaits));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.rejected", () => Interlocked.Read(ref _globalPostCommitRejected));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.drained", () => Interlocked.Read(ref _globalPostCommitDrained));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.failed", () => Interlocked.Read(ref _globalPostCommitFailed));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.stop_timeouts", () => Interlocked.Read(ref _globalPostCommitStopTimeouts));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.running", () => Volatile.Read(ref _globalPostCommitRunning));
        Meter.CreateObservableGauge("lyomir2.global.post_commit.thread_id", () => Volatile.Read(ref _globalPostCommitThreadId));
        Meter.CreateObservableGauge("lyomir2.monster.target.queries", () => Interlocked.Read(ref _monsterTargetQueries));
        Meter.CreateObservableGauge("lyomir2.monster.target.spatial_candidates", () => Interlocked.Read(ref _monsterTargetSpatialCandidates));
        Meter.CreateObservableGauge("lyomir2.monster.target.static_candidates", () => Interlocked.Read(ref _monsterTargetStaticCandidates));
        Meter.CreateObservableGauge("lyomir2.monster.target.proper_checks", () => Interlocked.Read(ref _monsterTargetProperChecks));
        Meter.CreateObservableGauge("lyomir2.monster.target.faction_filtered_queries", () => Interlocked.Read(ref _monsterTargetFactionFilteredQueries));
        Meter.CreateObservableGauge("lyomir2.monster.target.authority.selections", () => Interlocked.Read(ref _monsterTargetAuthoritySelections));
        Meter.CreateObservableGauge("lyomir2.monster.target.authority.no_targets", () => Interlocked.Read(ref _monsterTargetAuthorityNoTargets));
        Meter.CreateObservableGauge("lyomir2.monster.target.authority.fallbacks", () => Interlocked.Read(ref _monsterTargetAuthorityFallbacks));
        Meter.CreateObservableGauge("lyomir2.monster.target.truncations", () => Interlocked.Read(ref _monsterTargetTruncations));
        Meter.CreateObservableGauge("lyomir2.monster.target.shadow.checks", () => Interlocked.Read(ref _monsterTargetShadowChecks));
        Meter.CreateObservableGauge("lyomir2.monster.target.shadow.mismatches", () => Interlocked.Read(ref _monsterTargetShadowMismatches));
        Meter.CreateObservableGauge("lyomir2.monster.path.requests.accepted", () => Interlocked.Read(ref _monsterPathRequestsAccepted));
        Meter.CreateObservableGauge("lyomir2.monster.path.requests.rejected", () => Interlocked.Read(ref _monsterPathRequestsRejected));
        Meter.CreateObservableGauge("lyomir2.monster.path.batches", () => Interlocked.Read(ref _monsterPathBatchesProcessed));
        Meter.CreateObservableGauge("lyomir2.monster.path.searches", () => Interlocked.Read(ref _monsterPathSearches));
        Meter.CreateObservableGauge("lyomir2.monster.path.cache_hits", () => Interlocked.Read(ref _monsterPathCacheHits));
        Meter.CreateObservableGauge("lyomir2.monster.path.found", () => Interlocked.Read(ref _monsterPathPathsFound));
        Meter.CreateObservableGauge("lyomir2.monster.path.not_found", () => Interlocked.Read(ref _monsterPathPathsNotFound));
        Meter.CreateObservableGauge("lyomir2.monster.path.results_dropped", () => Interlocked.Read(ref _monsterPathResultsDropped));
        Meter.CreateObservableGauge("lyomir2.monster.path.nodes_expanded", () => Interlocked.Read(ref _monsterPathNodesExpanded));
        Meter.CreateObservableGauge("lyomir2.monster.path.authority.applied", () => Interlocked.Read(ref _monsterPathAuthorityApplied));
        Meter.CreateObservableGauge("lyomir2.monster.path.authority.waits", () => Interlocked.Read(ref _monsterPathAuthorityWaits));
        Meter.CreateObservableGauge("lyomir2.monster.path.legacy_fallbacks", () => Interlocked.Read(ref _monsterPathLegacyFallbacks));
        Meter.CreateObservableGauge("lyomir2.monster.path.rejects.generation", () => Interlocked.Read(ref _monsterPathGenerationRejects));
        Meter.CreateObservableGauge("lyomir2.monster.path.rejects.map_version", () => Interlocked.Read(ref _monsterPathMapVersionRejects));
        Meter.CreateObservableGauge("lyomir2.monster.path.rejects.position", () => Interlocked.Read(ref _monsterPathPositionRejects));
        Meter.CreateObservableGauge("lyomir2.monster.path.timeouts", () => Interlocked.Read(ref _monsterPathTimeouts));
        Meter.CreateObservableGauge("lyomir2.monster.path.snapshots.rebuilt", () => Interlocked.Read(ref _monsterPathSnapshotRebuilds));
        Meter.CreateObservableGauge("lyomir2.monster.path.snapshots.rejected", () => Interlocked.Read(ref _monsterPathSnapshotRejections));
        Meter.CreateObservableGauge("lyomir2.combat.hit.submitted", () => Interlocked.Read(ref _combatHitsSubmitted));
        Meter.CreateObservableGauge("lyomir2.combat.damage.submitted", () => Interlocked.Read(ref _combatDamagesSubmitted));
        Meter.CreateObservableGauge("lyomir2.combat.death.submitted", () => Interlocked.Read(ref _combatDeathsSubmitted));
        Meter.CreateObservableGauge("lyomir2.combat.hit.processed", () => Interlocked.Read(ref _combatHitsProcessed));
        Meter.CreateObservableGauge("lyomir2.combat.damage.processed", () => Interlocked.Read(ref _combatDamagesProcessed));
        Meter.CreateObservableGauge("lyomir2.combat.death.processed", () => Interlocked.Read(ref _combatDeathsProcessed));
        Meter.CreateObservableGauge("lyomir2.combat.rejected.capacity", () => Interlocked.Read(ref _combatCapacityRejections));
        Meter.CreateObservableGauge("lyomir2.combat.rejected.generation", () => Interlocked.Read(ref _combatGenerationRejections));
        Meter.CreateObservableGauge("lyomir2.combat.authority.applied", () => Interlocked.Read(ref _combatAuthorityApplied));
        Meter.CreateObservableGauge("lyomir2.combat.legacy_fallbacks", () => Interlocked.Read(ref _combatLegacyFallbacks));
        Meter.CreateObservableGauge("lyomir2.combat.shadow.checks", () => Interlocked.Read(ref _combatShadowChecks));
        Meter.CreateObservableGauge("lyomir2.combat.shadow.mismatches", () => Interlocked.Read(ref _combatShadowMismatches));
        Meter.CreateObservableGauge("lyomir2.combat.budget_exhaustions", () => Interlocked.Read(ref _combatBudgetExhaustions));
        Meter.CreateObservableGauge("lyomir2.combat.events.submitted", () => Interlocked.Read(ref _combatDomainEventsSubmitted));
        Meter.CreateObservableGauge("lyomir2.combat.events.processed", () => Interlocked.Read(ref _combatDomainEventsProcessed));
        Meter.CreateObservableGauge("lyomir2.combat.events.stages_processed", () => Interlocked.Read(ref _combatDomainEventStagesProcessed));
        Meter.CreateObservableGauge("lyomir2.combat.events.rejected.capacity", () => Interlocked.Read(ref _combatDomainEventCapacityRejections));
        Meter.CreateObservableGauge("lyomir2.combat.events.rejected.generation", () => Interlocked.Read(ref _combatDomainEventGenerationRejections));
        Meter.CreateObservableGauge("lyomir2.combat.events.stage_aborts", () => Interlocked.Read(ref _combatDomainEventStageAborts));
        Meter.CreateObservableGauge("lyomir2.combat.events.authority.applied", () => Interlocked.Read(ref _combatDomainEventAuthorityApplied));
        Meter.CreateObservableGauge("lyomir2.combat.events.legacy_fallbacks", () => Interlocked.Read(ref _combatDomainEventLegacyFallbacks));
        Meter.CreateObservableGauge("lyomir2.combat.events.shadow.checks", () => Interlocked.Read(ref _combatDomainEventShadowChecks));
        Meter.CreateObservableGauge("lyomir2.combat.events.shadow.mismatches", () => Interlocked.Read(ref _combatDomainEventShadowMismatches));
        Meter.CreateObservableGauge("lyomir2.combat.events.budget_exhaustions", () => Interlocked.Read(ref _combatDomainEventBudgetExhaustions));
        Meter.CreateObservableGauge("lyomir2.aoe.queries", () => Interlocked.Read(ref _aoeQueries));
        Meter.CreateObservableGauge("lyomir2.aoe.spatial_candidates", () => Interlocked.Read(ref _aoeSpatialCandidates));
        Meter.CreateObservableGauge("lyomir2.aoe.targets_written", () => Interlocked.Read(ref _aoeTargetsWritten));
        Meter.CreateObservableGauge("lyomir2.aoe.component_batches", () => Interlocked.Read(ref _aoeComponentBatches));
        Meter.CreateObservableGauge("lyomir2.aoe.authority.applied", () => Interlocked.Read(ref _aoeAuthorityApplies));
        Meter.CreateObservableGauge("lyomir2.aoe.legacy_fallbacks", () => Interlocked.Read(ref _aoeLegacyFallbacks));
        Meter.CreateObservableGauge("lyomir2.aoe.rejected.capacity", () => Interlocked.Read(ref _aoeCapacityRejections));
        Meter.CreateObservableGauge("lyomir2.aoe.rejected.generation", () => Interlocked.Read(ref _aoeGenerationRejections));
        Meter.CreateObservableGauge("lyomir2.aoe.shadow.checks", () => Interlocked.Read(ref _aoeShadowChecks));
        Meter.CreateObservableGauge("lyomir2.aoe.shadow.mismatches", () => Interlocked.Read(ref _aoeShadowMismatches));
        Meter.CreateObservableGauge("lyomir2.buff.advances", () => Interlocked.Read(ref _buffAdvances));
        Meter.CreateObservableGauge("lyomir2.buff.buckets_visited", () => Interlocked.Read(ref _buffBucketsVisited));
        Meter.CreateObservableGauge("lyomir2.buff.entries_inspected", () => Interlocked.Read(ref _buffEntriesInspected));
        Meter.CreateObservableGauge("lyomir2.buff.expired", () => Interlocked.Read(ref _buffExpired));
        Meter.CreateObservableGauge("lyomir2.buff.scheduled", () => Interlocked.Read(ref _buffScheduled));
        Meter.CreateObservableGauge("lyomir2.buff.cancelled", () => Interlocked.Read(ref _buffCancelled));
        Meter.CreateObservableGauge("lyomir2.buff.actors_hydrated", () => Interlocked.Read(ref _buffActorsHydrated));
        Meter.CreateObservableGauge("lyomir2.buff.authority_actors", () => Interlocked.Read(ref _buffAuthorityActors));
        Meter.CreateObservableGauge("lyomir2.buff.legacy_actors", () => Interlocked.Read(ref _buffLegacyActors));
        Meter.CreateObservableGauge("lyomir2.buff.shadow.due", () => Interlocked.Read(ref _buffShadowDue));
        Meter.CreateObservableGauge("lyomir2.buff.shadow.divergences", () => Interlocked.Read(ref _buffShadowDivergences));
        Meter.CreateObservableGauge("lyomir2.buff.fallbacks", () => Interlocked.Read(ref _buffFallbacks));
        Meter.CreateObservableGauge("lyomir2.buff.active_entries", () => Interlocked.Read(ref _buffActiveEntries));
        Meter.CreateObservableGauge("lyomir2.buff.tracked_actors", () => Interlocked.Read(ref _buffTrackedActors));
        Meter.CreateObservableGauge("lyomir2.random.draws", () => RandomStreamRuntime.GetMetrics().Draws);
        Meter.CreateObservableGauge("lyomir2.random.streams.active", () => RandomStreamRuntime.GetMetrics().ActiveStreams);
        Meter.CreateObservableGauge("lyomir2.random.streams.rejected", () => RandomStreamRuntime.GetMetrics().StreamRejections);
        Meter.CreateObservableGauge("lyomir2.random.legacy_fallbacks", () => RandomStreamRuntime.GetMetrics().LegacyFallbacks);
        Meter.CreateObservableGauge("lyomir2.random.shadow.checks", () => RandomStreamRuntime.GetMetrics().ShadowChecks);
        Meter.CreateObservableGauge("lyomir2.random.shadow.mismatches", () => RandomStreamRuntime.GetMetrics().ShadowMismatches);
        Meter.CreateObservableGauge("lyomir2.random.cross_thread_rejections", () => RandomStreamRuntime.GetMetrics().CrossThreadRejections);
        Meter.CreateObservableGauge("lyomir2.random.replay.restores", () => RandomStreamRuntime.GetMetrics().ReplayRestores);
    }

    internal static GameServerMetricsSnapshot CaptureSnapshot()
    {
        GameServerShardMetricSnapshot[] shards = ShardMetrics.Values
            .Select(static state => state.Snapshot())
            .OrderBy(static state => state.ShardId, StringComparer.Ordinal)
            .ToArray();
        var counters = new GameServerMetricCountersSnapshot(
            ReadSnapshotCounter(SnapshotTicks),
            ReadSnapshotCounter(SnapshotWorldInputsEnqueued),
            ReadSnapshotCounter(SnapshotWorldInputsRejected),
            ReadSnapshotCounter(SnapshotWorldOutputsEnqueued),
            ReadSnapshotCounter(SnapshotWorldOutputsRejected),
            ReadSnapshotCounter(SnapshotNetworkMessagesEnqueued),
            ReadSnapshotCounter(SnapshotNetworkMessagesSent),
            ReadSnapshotCounter(SnapshotNetworkMessagesRejected),
            ReadSnapshotCounter(SnapshotNetworkMessagesReceived),
            ReadSnapshotCounter(SnapshotNetworkBytesSent),
            ReadSnapshotCounter(SnapshotNetworkBytesRejected),
            ReadSnapshotCounter(SnapshotDatabaseSaves),
            ReadSnapshotCounter(SnapshotDatabaseSaveFailures),
            ReadSnapshotCounter(SnapshotSchedulerCatchUpTicks),
            ReadSnapshotCounter(SnapshotSchedulerSkippedTicks),
            ReadSnapshotCounter(SnapshotShardAssignments),
            ReadSnapshotCounter(SnapshotShardWorkItemsQueued),
            ReadSnapshotCounter(SnapshotShardWorkItemsCompleted),
            ReadSnapshotCounter(SnapshotShardWorkItemsRejected),
            ReadSnapshotCounter(SnapshotShardTickTimeouts),
            ReadSnapshotCounter(SnapshotShardWorkerStopTimeouts),
            ReadSnapshotCounter(SnapshotShardMetricRegistrationRejected),
            ReadSnapshotCounter(SnapshotLogMessagesDropped));
        return new GameServerMetricsSnapshot(
            MetricsStartedAtUtc,
            Math.Max(0, Stopwatch.GetElapsedTime(MetricsStartedTimestamp).TotalSeconds),
            counters,
            ReadDurationMilliseconds(ref _lastTickDurationMicroseconds),
            ReadDurationMilliseconds(ref _maximumTickDurationMicroseconds),
            ReadDurationMilliseconds(ref _lastDatabaseSaveDurationMicroseconds),
            ReadDurationMilliseconds(ref _maximumDatabaseSaveDurationMicroseconds),
            ReadDurationMilliseconds(ref _lastShardTickDurationMicroseconds),
            ReadDurationMilliseconds(ref _maximumShardTickDurationMicroseconds),
            TickLatencyWindow.Capture(),
            DatabaseSaveLatencyWindow.Capture(),
            ShardTickLatencyWindow.Capture(),
            Math.Max(0, Volatile.Read(ref _worldInputQueueDepth)),
            Math.Max(0, Volatile.Read(ref _worldOutputQueueDepth)),
            Math.Max(0, Interlocked.Read(ref _worldOutputQueueBytes)),
            Math.Max(0, Volatile.Read(ref _networkSendQueueDepth)),
            Math.Max(0, Interlocked.Read(ref _networkSendQueueBytes)),
            Math.Max(0, Volatile.Read(ref _networkReceiveQueueDepth)),
            Math.Max(0, Volatile.Read(ref _databaseSaveQueueDepth)),
            Math.Max(0, Volatile.Read(ref _logQueueDepth)),
            Math.Max(0, Volatile.Read(ref _mapShardQueueDepth)),
            shards);
    }

    public static DurationScope MeasureTick()
    {
        TickCounter.Add(1);
        SnapshotCounters.Increment(SnapshotTicks);
        return new DurationScope(TickDuration, DurationMetricKind.Tick);
    }

    public static DurationScope MeasureStage(WorldStage stage)
    {
        return new DurationScope(stage switch
        {
            WorldStage.Inputs => InputsDuration,
            WorldStage.Humans => HumansDuration,
            WorldStage.Monsters => MonstersDuration,
            WorldStage.Merchants => MerchantsDuration,
            WorldStage.Npcs => NpcsDuration,
            WorldStage.Missions => MissionsDuration,
            WorldStage.Events => EventsDuration,
            WorldStage.MapDoors => MapDoorsDuration,
            WorldStage.Outputs => OutputsDuration,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
        });
    }

    public static DurationScope MeasureTickStage(
        WorldTickStage stage,
        WorldTickStageBudgetTracker budgetTracker = null)
    {
        return new DurationScope(stage switch
        {
            WorldTickStage.Inputs => TickStageInputsDuration,
            WorldTickStage.Movement => TickStageMovementDuration,
            WorldTickStage.Ai => TickStageAiDuration,
            WorldTickStage.Combat => TickStageCombatDuration,
            WorldTickStage.Buff => TickStageBuffDuration,
            WorldTickStage.Scripts => TickStageScriptsDuration,
            WorldTickStage.StructuralChanges => TickStageStructuralChangesDuration,
            WorldTickStage.InterestManagement => TickStageInterestManagementDuration,
            WorldTickStage.Outputs => TickStageOutputsDuration,
            WorldTickStage.Snapshots => TickStageSnapshotsDuration,
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
        }, budgetTracker: budgetTracker, tickStage: stage);
    }

    public static void ConfigureTickStageBudgets(WorldTickStageBudgetOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        WorldTickStage[] stages = Enum.GetValues<WorldTickStage>();
        var measurements = new Measurement<double>[stages.Length];
        for (int i = 0; i < stages.Length; i++)
        {
            WorldTickStage stage = stages[i];
            measurements[i] = new Measurement<double>(
                options.GetBudget(stage).TotalMilliseconds,
                new KeyValuePair<string, object>("stage", GetTickStageTag(stage)));
        }
        Volatile.Write(ref _tickStageBudgetLimits, measurements);
    }

    public static void RecordTickStageBudget(
        WorldTickStage stage,
        double durationMilliseconds,
        double budgetMilliseconds,
        bool overBudget,
        bool sustainedViolation)
    {
        var stageTag = new KeyValuePair<string, object>("stage", GetTickStageTag(stage));
        TickStageBudgetUtilization.Record(
            budgetMilliseconds <= 0 ? 0 : (durationMilliseconds / budgetMilliseconds) * 100d,
            stageTag);
        if (overBudget)
        {
            TickStageBudgetOverruns.Add(1, stageTag);
        }
        if (sustainedViolation)
        {
            TickStageBudgetSustainedViolations.Add(1, stageTag);
        }
    }

    private static string GetTickStageTag(WorldTickStage stage)
    {
        return stage switch
        {
            WorldTickStage.Inputs => "inputs",
            WorldTickStage.Movement => "movement",
            WorldTickStage.Ai => "ai",
            WorldTickStage.Combat => "combat",
            WorldTickStage.Buff => "buff",
            WorldTickStage.Scripts => "scripts",
            WorldTickStage.StructuralChanges => "structural_changes",
            WorldTickStage.InterestManagement => "interest_management",
            WorldTickStage.Outputs => "outputs",
            WorldTickStage.Snapshots => "snapshots",
            _ => throw new ArgumentOutOfRangeException(nameof(stage), stage, null)
        };
    }

    public static void WorldInputEnqueued(int queueDepth)
    {
        WorldInputsEnqueued.Add(1);
        SnapshotCounters.Increment(SnapshotWorldInputsEnqueued);
        WorldInputDepthChanged(queueDepth);
    }

    public static void WorldInputRejected()
    {
        WorldInputsRejected.Add(1);
        SnapshotCounters.Increment(SnapshotWorldInputsRejected);
    }

    public static void WorldInputDepthChanged(int queueDepth)
    {
        Volatile.Write(ref _worldInputQueueDepth, queueDepth);
    }

    public static void WorldOutputEnqueued(int queueDepth, long queuedBytes)
    {
        WorldOutputsEnqueued.Add(1);
        SnapshotCounters.Increment(SnapshotWorldOutputsEnqueued);
        WorldOutputDepthChanged(queueDepth, queuedBytes);
    }

    public static void WorldOutputRejected(int bytes)
    {
        WorldOutputsRejected.Add(1);
        WorldOutputBytesRejected.Add(bytes);
        SnapshotCounters.Increment(SnapshotWorldOutputsRejected);
    }

    public static void WorldOutputFallback() => WorldOutputFallbacks.Add(1);

    public static void WorldOutputCoalesced(long coalesced, long superseded, long bytes)
    {
        if (coalesced > 0)
        {
            WorldOutputsCoalesced.Add(coalesced);
        }
        if (superseded > 0)
        {
            WorldOutputsSuperseded.Add(superseded);
        }
        if (bytes > 0)
        {
            WorldOutputBytesCoalesced.Add(bytes);
        }
    }

    public static void BroadcastPayloadSerialized(int bytes)
    {
        BroadcastPayloadsSerialized.Add(1);
        BroadcastPayloadBytesSerialized.Add(bytes);
    }

    public static void BroadcastPayloadReused(int bytes)
    {
        BroadcastPayloadsReused.Add(1);
        BroadcastPayloadBytesReused.Add(bytes);
    }

    public static void BroadcastPayloadCacheRejected() => BroadcastPayloadCacheRejections.Add(1);

    public static void BroadcastBatchFlushed(int messageCount, int bytes)
    {
        BroadcastBatches.Add(1);
        BroadcastBatchMessageCount.Record(messageCount);
        BroadcastBatchBytes.Record(bytes);
    }

    public static void WorldOutputDepthChanged(int queueDepth, long queuedBytes)
    {
        Volatile.Write(ref _worldOutputQueueDepth, queueDepth);
        Interlocked.Exchange(ref _worldOutputQueueBytes, queuedBytes);
    }

    public static DurationScope MeasureNetworkSend() => new(NetworkSendDuration);

    public static DurationScope MeasureDatabaseSave()
    {
        SnapshotCounters.Increment(SnapshotDatabaseSaves);
        return new DurationScope(DatabaseSaveDuration, DurationMetricKind.DatabaseSave);
    }

    public static void NetworkSendQueueReserved(int bytes)
    {
        Interlocked.Increment(ref _networkSendQueueDepth);
        Interlocked.Add(ref _networkSendQueueBytes, bytes);
    }

    public static void NetworkSendQueueReleased(int bytes)
    {
        Interlocked.Decrement(ref _networkSendQueueDepth);
        Interlocked.Add(ref _networkSendQueueBytes, -bytes);
    }

    public static void NetworkMessageEnqueued()
    {
        NetworkMessagesEnqueued.Add(1);
        SnapshotCounters.Increment(SnapshotNetworkMessagesEnqueued);
    }

    public static void NetworkMessageRejected(int bytes)
    {
        NetworkMessagesRejected.Add(1);
        NetworkBytesRejected.Add(bytes);
        SnapshotCounters.Increment(SnapshotNetworkMessagesRejected);
        SnapshotCounters.Add(SnapshotNetworkBytesRejected, bytes);
    }

    public static void NetworkBatchSent(int messageCount, int bytes)
    {
        NetworkMessagesSent.Add(messageCount);
        NetworkBytesSent.Add(bytes);
        NetworkBatchesSent.Add(1);
        NetworkBatchMessageCount.Record(messageCount);
        NetworkBatchBytes.Record(bytes);
        SnapshotCounters.Add(SnapshotNetworkMessagesSent, messageCount);
        SnapshotCounters.Add(SnapshotNetworkBytesSent, bytes);
    }

    public static void NetworkMessageReceived(int queueDepth)
    {
        NetworkMessagesReceived.Add(1);
        SnapshotCounters.Increment(SnapshotNetworkMessagesReceived);
        NetworkReceiveQueueDepthChanged(queueDepth);
    }

    public static void NetworkReceiveQueueDepthChanged(int queueDepth)
    {
        Volatile.Write(ref _networkReceiveQueueDepth, queueDepth);
    }

    public static void NetworkReceiveQueueBytesChanged(long queueBytes)
    {
        Interlocked.Exchange(ref _networkReceiveQueueBytes, queueBytes);
    }

    public static void NetworkReceiveLeaseRented() => NetworkReceiveLeasesRented.Add(1);

    public static void NetworkReceiveLeaseReturned() => NetworkReceiveLeasesReturned.Add(1);

    public static void NetworkReceiveDispatchFailed() => NetworkReceiveDispatchFailures.Add(1);

    public static void NetworkReceiveDisconnectFailed() => NetworkReceiveDisconnectFailures.Add(1);

    public static void DatabaseQueueDepthChanged(int queueDepth)
    {
        Volatile.Write(ref _databaseSaveQueueDepth, queueDepth);
    }

    public static void DatabaseSaveFailed()
    {
        DatabaseSaveFailures.Add(1);
        SnapshotCounters.Increment(SnapshotDatabaseSaveFailures);
    }

    public static void RecordSchedulerTick(TimeSpan schedulingLag, TimeSpan executionDuration, bool catchUp)
    {
        SchedulerLag.Record(schedulingLag.TotalMilliseconds);
        SchedulerExecutionDuration.Record(executionDuration.TotalMilliseconds);
        if (catchUp)
        {
            SchedulerCatchUpTicks.Add(1);
            SnapshotCounters.Increment(SnapshotSchedulerCatchUpTicks);
        }
    }

    public static void RecordSchedulerSkippedTicks(int count)
    {
        if (count > 0)
        {
            SchedulerSkippedTicks.Add(count);
            SnapshotCounters.Add(SnapshotSchedulerSkippedTicks, count);
        }
    }

    public static void MapShardAssigned(int workerIndex, string shardId)
    {
        MapShardAssignments.Add(1, new KeyValuePair<string, object>("worker", workerIndex));
        SnapshotCounters.Increment(SnapshotShardAssignments);
        TryGetShardMetric(shardId)?.Assign(workerIndex);
    }

    public static void MapShardWorkQueued(int queueDepth)
    {
        MapShardWorkItemsQueued.Add(1);
        SnapshotCounters.Increment(SnapshotShardWorkItemsQueued);
        MapShardQueueDepthChanged(queueDepth);
    }

    public static void MapShardWriteLeaseAcquired(string shardId)
    {
        MapShardWriteLeases.Add(
            1,
            new KeyValuePair<string, object>("shard", shardId ?? string.Empty));
    }

    public static void MapShardWriteOwnershipViolated(string shardId, string operation)
    {
        var tags = new TagList
        {
            { "shard", shardId ?? string.Empty },
            { "operation", operation ?? string.Empty }
        };
        MapShardWriteOwnershipViolations.Add(1, tags);
    }

    public static void MapShardQueueDepthChanged(int queueDepth)
    {
        Volatile.Write(ref _mapShardQueueDepth, Math.Max(0, queueDepth));
    }

    public static void MapShardWorkRejected(string shardId)
    {
        MapShardWorkItemsRejected.Add(1, new KeyValuePair<string, object>("shard", shardId ?? string.Empty));
        SnapshotCounters.Increment(SnapshotShardWorkItemsRejected);
    }

    public static void RecordMapShardWork(string shardId, int workerIndex, TimeSpan duration)
    {
        var tags = new TagList
        {
            { "shard", shardId ?? string.Empty },
            { "worker", workerIndex }
        };
        MapShardWorkItemsCompleted.Add(1, tags);
        MapShardWorkDuration.Record(duration.TotalMilliseconds, tags);
        SnapshotCounters.Increment(SnapshotShardWorkItemsCompleted);
        TryGetShardMetric(shardId)?.RecordWork(workerIndex, duration);
    }

    public static void RecordMapShardTick(int workItemCount, TimeSpan duration)
    {
        MapShardWorkItemsPerTick.Record(workItemCount);
        MapShardTickDuration.Record(duration.TotalMilliseconds);
        ShardTickLatencyWindow.Record(duration.TotalMilliseconds);
        RecordDuration(
            ref _lastShardTickDurationMicroseconds,
            ref _maximumShardTickDurationMicroseconds,
            duration.TotalMilliseconds);
    }

    public static void MapSimulationThrottleObserved(MapSimulationActivity activity, bool ran)
    {
        var tag = new KeyValuePair<string, object>("state", MapSimulationActivityTag(activity));
        if (ran)
        {
            MapSimulationThrottleRuns.Add(1, tag);
        }
        else
        {
            MapSimulationThrottleDeferrals.Add(1, tag);
        }
    }

    public static void MapSimulationCriticalBypassed(MapSimulationActivity activity)
    {
        MapSimulationCriticalBypasses.Add(
            1,
            new KeyValuePair<string, object>("state", MapSimulationActivityTag(activity)));
    }

    private static string MapSimulationActivityTag(MapSimulationActivity activity) => activity switch
    {
        MapSimulationActivity.Empty => "empty",
        MapSimulationActivity.Overloaded => "overloaded",
        _ => "active"
    };

    public static void CrossMapTransferCompleted(string sourceShard, string targetShard)
    {
        CrossMapTransfersCompleted.Add(1, CrossMapTags(sourceShard, targetShard));
    }

    public static void CrossMapTransferFailed(string sourceShard, string targetShard)
    {
        CrossMapTransfersFailed.Add(1, CrossMapTags(sourceShard, targetShard));
    }

    public static void CrossMapTransferRolledBack() => CrossMapTransfersRolledBack.Add(1);

    public static void CrossMapTransferDuplicate() => CrossMapTransferDuplicates.Add(1);

    public static void CrossMapTransferStep(string step)
    {
        CrossMapTransferSteps.Add(1, new KeyValuePair<string, object>("step", step));
    }

    public static void RecordMonsterEcsShadow(MonsterEcsShadowTickResult result)
    {
        MonsterEcsShadowTicks.Add(1);
        MonsterEcsShadowObserved.Record(result.Observed);
        MonsterEcsShadowSpawned.Add(result.Spawned);
        MonsterEcsShadowDestroyed.Add(result.Destroyed);
        MonsterEcsShadowSynchronized.Add(result.Synchronized);
        MonsterEcsShadowRejected.Add(result.Rejected);
        if (!result.Matched)
        {
            MonsterEcsShadowDivergences.Add(1);
        }
    }

    public static void RecordScriptEcsCommandSubmission(bool accepted)
    {
        (accepted ? ScriptEcsCommandsSubmitted : ScriptEcsCommandsRejected).Add(1);
    }

    public static void RecordScriptEcsCommandPlayback(MonsterScriptCommandPlaybackResult result)
    {
        ScriptEcsCommandsApplied.Add(result.Applied);
        ScriptEcsCommandsInvalid.Add(result.Rejected);
        ScriptEcsCommandsStale.Add(result.Stale);
        ScriptEcsCommandsRemaining.Record(result.Remaining);
    }

    public static void RecordWorldObjectEcsShadow(HighVolumeEcsShadowTickResult result)
    {
        WorldObjectEcsShadowTicks.Add(1);
        WorldObjectEcsShadowUpserted.Add(result.Upserted);
        WorldObjectEcsShadowDestroyed.Add(result.Destroyed);
        WorldObjectEcsShadowRejected.Add(result.Rejected);
        WorldObjectEcsShadowAlive.Record(result.Alive);
        if (!result.Matched)
        {
            WorldObjectEcsShadowDivergences.Add(1);
        }
    }

    public static void RecordWorldObjectEcsAuthorityHydration(int count)
    {
        if (count > 0) WorldObjectEcsAuthorityHydrated.Add(count);
    }

    public static void RecordWorldObjectEcsAuthorityFallback() => WorldObjectEcsAuthorityFallbacks.Add(1);

    public static void RecordProjectileSubmission(bool accepted)
    {
        (accepted ? ProjectileSubmitted : ProjectileSubmissionFallbacks).Add(1);
    }

    public static void RecordProjectileAdvance(
        ProjectileAdvanceResult result,
        int authorityApplied,
        int shadowProjected,
        int alive,
        int pending)
    {
        ProjectileMoved.Record(result.Moved);
        ProjectileExpired.Record(result.Expired);
        ProjectileAuthorityApplied.Add(authorityApplied);
        ProjectileShadowProjected.Add(shadowProjected);
        ProjectileAlive.Record(alive);
        ProjectilePending.Record(pending);
        if (result.OutputTruncated) ProjectileOutputTruncations.Add(1);
    }

    public static void RecordPlayerEcsProjection(PlayerEcsProjectionTickResult result)
    {
        PlayerEcsProjectionTicks.Add(1);
        PlayerEcsProjectionObserved.Record(result.Observed);
        PlayerEcsProjectionUpserted.Add(result.Upserted);
        PlayerEcsProjectionRemoved.Add(result.Removed);
        PlayerEcsProjectionRejected.Add(result.Rejected);
        PlayerEcsProjectionMismatches.Add(result.Mismatches);
        PlayerEcsProjectionAlive.Record(result.Alive);
    }
    public static void PublishVisibilityGrid(VisibilityGridMetrics metrics)
    {
        Interlocked.Exchange(ref _visibilityObserverSyncs, metrics.ObserverSyncs);
        Interlocked.Exchange(ref _visibilityEntered, metrics.Entered);
        Interlocked.Exchange(ref _visibilityLeft, metrics.Left);
        Interlocked.Exchange(ref _visibilityChanged, metrics.Changed);
        Interlocked.Exchange(ref _visibilityResyncs, metrics.Resyncs);
        Interlocked.Exchange(ref _visibilityActorMismatches, metrics.ActorMismatches);
        Interlocked.Exchange(ref _visibilityItemMismatches, metrics.ItemMismatches);
        Interlocked.Exchange(ref _visibilityEventMismatches, metrics.EventMismatches);
        Interlocked.Exchange(ref _visibilityRejections, metrics.Rejections);
        Interlocked.Exchange(ref _visibilityAuthorityApplies, metrics.AuthorityApplies);
        Interlocked.Exchange(ref _visibilityAuthorityFallbacks, metrics.AuthorityFallbacks);
        Interlocked.Exchange(ref _visibilityAuthorityResyncs, metrics.AuthorityResyncs);
    }

    public static void PublishUnifiedActorSpatial(UnifiedActorSpatialMetrics metrics)
    {
        Interlocked.Exchange(ref _unifiedActorSpatialQueries, metrics.Queries);
        Interlocked.Exchange(ref _unifiedActorSpatialCandidates, metrics.Candidates);
        Interlocked.Exchange(ref _unifiedActorSpatialResults, metrics.Results);
        Interlocked.Exchange(ref _unifiedActorSpatialAuthorityApplies, metrics.AuthorityApplies);
        Interlocked.Exchange(ref _unifiedActorSpatialAuthorityFallbacks, metrics.AuthorityFallbacks);
        Interlocked.Exchange(ref _unifiedActorSpatialShadowChecks, metrics.ShadowChecks);
        Interlocked.Exchange(ref _unifiedActorSpatialShadowMismatches, metrics.ShadowMismatches);
    }

    public static void PublishSellOffMarketWriter(SellOffMarketWriterMetrics metrics)
    {
        Volatile.Write(ref _sellOffMarketWriterEnabled, metrics.Enabled ? 1 : 0);
        Volatile.Write(ref _sellOffMarketWriterCapacity, metrics.QueueCapacity);
        Volatile.Write(ref _sellOffMarketWriterPending, metrics.Pending);
        Interlocked.Exchange(ref _sellOffMarketWriterEnqueued, metrics.Enqueued);
        Interlocked.Exchange(ref _sellOffMarketWriterRejected, metrics.Rejected);
        Interlocked.Exchange(ref _sellOffMarketWriterDrained, metrics.Drained);
        Interlocked.Exchange(ref _sellOffMarketWriterFailed, metrics.Failed);
        Interlocked.Exchange(ref _sellOffMarketWriterStopTimeouts, metrics.StopTimeouts);
        Volatile.Write(ref _sellOffMarketWriterRunning, metrics.Running);
        Volatile.Write(ref _sellOffMarketWriterThreadId, metrics.WriterThreadId);
    }

    public static void PublishGlobalDomainStateWriter(GlobalDomainRuntimeMetrics metrics)
    {
        Volatile.Write(ref _globalDomainStateWriterEnabled, metrics.StateWritesEnabled ? 1 : 0);
        Volatile.Write(ref _globalDomainStateWriterCapacity, metrics.QueueCapacity);
        Volatile.Write(ref _globalDomainStateWriterPending, metrics.Pending);
        Interlocked.Exchange(ref _globalDomainStateWriterEnqueued, metrics.Enqueued);
        Interlocked.Exchange(ref _globalDomainStateWriterRejected, metrics.Rejected);
        Interlocked.Exchange(ref _globalDomainStateWriterDrained, metrics.Drained);
        Interlocked.Exchange(ref _globalDomainStateWriterFailed, metrics.Failed);
        Volatile.Write(ref _globalDomainStateWriterRunning, metrics.Running);
        Volatile.Write(ref _globalDomainStateWriterThreadId, metrics.WriterThreadId);
    }

    public static void PublishGlobalPostCommit(GlobalPostCommitMetrics metrics)
    {
        Volatile.Write(ref _globalPostCommitCapacity, metrics.QueueCapacity);
        Volatile.Write(ref _globalPostCommitPending, metrics.Pending);
        Interlocked.Exchange(ref _globalPostCommitEnqueued, metrics.Enqueued);
        Interlocked.Exchange(ref _globalPostCommitBackpressureWaits, metrics.BackpressureWaits);
        Interlocked.Exchange(ref _globalPostCommitRejected, metrics.Rejected);
        Interlocked.Exchange(ref _globalPostCommitDrained, metrics.Drained);
        Interlocked.Exchange(ref _globalPostCommitFailed, metrics.Failed);
        Interlocked.Exchange(ref _globalPostCommitStopTimeouts, metrics.StopTimeouts);
        Volatile.Write(ref _globalPostCommitRunning, metrics.Running);
        Volatile.Write(ref _globalPostCommitThreadId, metrics.ThreadId);
    }

    public static void PublishMonsterTargetSearch(MonsterTargetSearchMetrics metrics)
    {
        Interlocked.Exchange(ref _monsterTargetQueries, metrics.Queries);
        Interlocked.Exchange(ref _monsterTargetSpatialCandidates, metrics.SpatialCandidates);
        Interlocked.Exchange(ref _monsterTargetStaticCandidates, metrics.StaticCandidates);
        Interlocked.Exchange(ref _monsterTargetProperChecks, metrics.ProperTargetChecks);
        Interlocked.Exchange(ref _monsterTargetFactionFilteredQueries, metrics.FactionFilteredQueries);
        Interlocked.Exchange(ref _monsterTargetAuthoritySelections, metrics.AuthoritySelections);
        Interlocked.Exchange(ref _monsterTargetAuthorityNoTargets, metrics.AuthorityNoTargets);
        Interlocked.Exchange(ref _monsterTargetAuthorityFallbacks, metrics.AuthorityFallbacks);
        Interlocked.Exchange(ref _monsterTargetTruncations, metrics.Truncations);
        Interlocked.Exchange(ref _monsterTargetShadowChecks, metrics.ShadowChecks);
        Interlocked.Exchange(ref _monsterTargetShadowMismatches, metrics.ShadowMismatches);
    }

    public static void MapShardTickTimedOut()
    {
        MapShardTickTimeouts.Add(1);
        SnapshotCounters.Increment(SnapshotShardTickTimeouts);
    }

    public static void MapShardWorkerStarted(int workerIndex)
    {
        MapShardWorkersActive.Add(1, new KeyValuePair<string, object>("worker", workerIndex));
    }

    public static void MapShardWorkerStopped(int workerIndex)
    {
        MapShardWorkersActive.Add(-1, new KeyValuePair<string, object>("worker", workerIndex));
    }

    public static void MapShardWorkerStopTimedOut(int workerIndex)
    {
        MapShardWorkerStopTimeouts.Add(1, new KeyValuePair<string, object>("worker", workerIndex));
        SnapshotCounters.Increment(SnapshotShardWorkerStopTimeouts);
    }

    private static TagList CrossMapTags(string sourceShard, string targetShard)
    {
        return new TagList
        {
            { "source", sourceShard ?? string.Empty },
            { "target", targetShard ?? string.Empty }
        };
    }

    public static void LogQueueReserved() => Interlocked.Increment(ref _logQueueDepth);

    public static void LogQueueReleased() => Interlocked.Decrement(ref _logQueueDepth);

    public static void LogMessageDropped(bool sampled, bool critical)
    {
        LogMessagesDropped.Add(1);
        SnapshotCounters.Increment(SnapshotLogMessagesDropped);
        if (sampled)
        {
            LogMessagesSampled.Add(1);
        }

        if (critical)
        {
            LogCriticalFallbacks.Add(1);
        }
    }

    public static void LogBatchWritten(int messageCount)
    {
        LogBatchesWritten.Add(1);
        LogBatchMessageCount.Record(messageCount);
    }

    public static void LogWriteFailed(int messageCount) => LogWriteFailures.Add(messageCount);



    public static void PublishMonsterPathfinding(MonsterPathfindingMetrics metrics)
    {
        Interlocked.Exchange(ref _monsterPathRequestsAccepted, metrics.RequestsAccepted);
        Interlocked.Exchange(ref _monsterPathRequestsRejected, metrics.RequestsRejected);
        Interlocked.Exchange(ref _monsterPathBatchesProcessed, metrics.BatchesProcessed);
        Interlocked.Exchange(ref _monsterPathSearches, metrics.Searches);
        Interlocked.Exchange(ref _monsterPathCacheHits, metrics.CacheHits);
        Interlocked.Exchange(ref _monsterPathPathsFound, metrics.PathsFound);
        Interlocked.Exchange(ref _monsterPathPathsNotFound, metrics.PathsNotFound);
        Interlocked.Exchange(ref _monsterPathResultsDropped, metrics.ResultsDropped);
        Interlocked.Exchange(ref _monsterPathNodesExpanded, metrics.NodesExpanded);
        Interlocked.Exchange(ref _monsterPathAuthorityApplied, metrics.AuthorityApplied);
        Interlocked.Exchange(ref _monsterPathAuthorityWaits, metrics.AuthorityWaits);
        Interlocked.Exchange(ref _monsterPathLegacyFallbacks, metrics.LegacyFallbacks);
        Interlocked.Exchange(ref _monsterPathGenerationRejects, metrics.GenerationRejects);
        Interlocked.Exchange(ref _monsterPathMapVersionRejects, metrics.MapVersionRejects);
        Interlocked.Exchange(ref _monsterPathPositionRejects, metrics.PositionRejects);
        Interlocked.Exchange(ref _monsterPathTimeouts, metrics.Timeouts);
        Interlocked.Exchange(ref _monsterPathSnapshotRebuilds, metrics.SnapshotRebuilds);
        Interlocked.Exchange(ref _monsterPathSnapshotRejections, metrics.SnapshotRejections);
    }

    public static void PublishCombatPipeline(CombatPipelineMetrics metrics)
    {
        Interlocked.Exchange(ref _combatHitsSubmitted, metrics.HitsSubmitted);
        Interlocked.Exchange(ref _combatDamagesSubmitted, metrics.DamagesSubmitted);
        Interlocked.Exchange(ref _combatDeathsSubmitted, metrics.DeathsSubmitted);
        Interlocked.Exchange(ref _combatHitsProcessed, metrics.HitsProcessed);
        Interlocked.Exchange(ref _combatDamagesProcessed, metrics.DamagesProcessed);
        Interlocked.Exchange(ref _combatDeathsProcessed, metrics.DeathsProcessed);
        Interlocked.Exchange(ref _combatCapacityRejections, metrics.CapacityRejections);
        Interlocked.Exchange(ref _combatGenerationRejections, metrics.GenerationRejections);
        Interlocked.Exchange(ref _combatAuthorityApplied, metrics.AuthorityApplied);
        Interlocked.Exchange(ref _combatLegacyFallbacks, metrics.LegacyFallbacks);
        Interlocked.Exchange(ref _combatShadowChecks, metrics.ShadowChecks);
        Interlocked.Exchange(ref _combatShadowMismatches, metrics.ShadowMismatches);
        Interlocked.Exchange(ref _combatBudgetExhaustions, metrics.BudgetExhaustions);
    }

    public static void PublishCombatDomainEvents(CombatDomainEventMetrics metrics)
    {
        Interlocked.Exchange(ref _combatDomainEventsSubmitted, metrics.Submitted);
        Interlocked.Exchange(ref _combatDomainEventsProcessed, metrics.Processed);
        Interlocked.Exchange(ref _combatDomainEventStagesProcessed, metrics.StagesProcessed);
        Interlocked.Exchange(ref _combatDomainEventCapacityRejections, metrics.CapacityRejections);
        Interlocked.Exchange(ref _combatDomainEventGenerationRejections, metrics.GenerationRejections);
        Interlocked.Exchange(ref _combatDomainEventStageAborts, metrics.StageAborts);
        Interlocked.Exchange(ref _combatDomainEventAuthorityApplied, metrics.AuthorityApplied);
        Interlocked.Exchange(ref _combatDomainEventLegacyFallbacks, metrics.LegacyFallbacks);
        Interlocked.Exchange(ref _combatDomainEventShadowChecks, metrics.ShadowChecks);
        Interlocked.Exchange(ref _combatDomainEventShadowMismatches, metrics.ShadowMismatches);
        Interlocked.Exchange(ref _combatDomainEventBudgetExhaustions, metrics.BudgetExhaustions);
    }

    public static void PublishAoeSpatial(AoeSpatialMetrics metrics)
    {
        Interlocked.Exchange(ref _aoeQueries, metrics.Queries);
        Interlocked.Exchange(ref _aoeSpatialCandidates, metrics.SpatialCandidates);
        Interlocked.Exchange(ref _aoeTargetsWritten, metrics.TargetsWritten);
        Interlocked.Exchange(ref _aoeComponentBatches, metrics.ComponentBatches);
        Interlocked.Exchange(ref _aoeAuthorityApplies, metrics.AuthorityApplies);
        Interlocked.Exchange(ref _aoeLegacyFallbacks, metrics.LegacyFallbacks);
        Interlocked.Exchange(ref _aoeCapacityRejections, metrics.CapacityRejections);
        Interlocked.Exchange(ref _aoeGenerationRejections, metrics.GenerationRejections);
        Interlocked.Exchange(ref _aoeShadowChecks, metrics.ShadowChecks);
        Interlocked.Exchange(ref _aoeShadowMismatches, metrics.ShadowMismatches);
    }

    public static void PublishBuffScheduler(BuffSchedulerMetrics metrics)
    {
        Interlocked.Exchange(ref _buffAdvances, metrics.Advances);
        Interlocked.Exchange(ref _buffBucketsVisited, metrics.BucketsVisited);
        Interlocked.Exchange(ref _buffEntriesInspected, metrics.EntriesInspected);
        Interlocked.Exchange(ref _buffExpired, metrics.Expired);
        Interlocked.Exchange(ref _buffScheduled, metrics.Scheduled);
        Interlocked.Exchange(ref _buffCancelled, metrics.Cancelled);
        Interlocked.Exchange(ref _buffActorsHydrated, metrics.ActorsHydrated);
        Interlocked.Exchange(ref _buffAuthorityActors, metrics.AuthorityActors);
        Interlocked.Exchange(ref _buffLegacyActors, metrics.LegacyActors);
        Interlocked.Exchange(ref _buffShadowDue, metrics.ShadowDue);
        Interlocked.Exchange(ref _buffShadowDivergences, metrics.ShadowDivergences);
        Interlocked.Exchange(ref _buffFallbacks, metrics.Fallbacks);
        Interlocked.Exchange(ref _buffActiveEntries, metrics.ActiveEntries);
        Interlocked.Exchange(ref _buffTrackedActors, metrics.TrackedActors);
    }

    private static long ReadSnapshotCounter(int index) => SnapshotCounters.Read(index);

    private static double ReadDurationMilliseconds(ref long microseconds) =>
        Math.Max(0, Interlocked.Read(ref microseconds)) / 1_000d;

    private static void RecordDuration(ref long lastMicroseconds, ref long maximumMicroseconds, double milliseconds)
    {
        long microseconds = Math.Max(0, (long)Math.Round(milliseconds * 1_000d));
        Interlocked.Exchange(ref lastMicroseconds, microseconds);
        UpdateMaximum(ref maximumMicroseconds, microseconds);
    }

    private static void UpdateMaximum(ref long target, long value)
    {
        long current;
        while (value > (current = Interlocked.Read(ref target))
               && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }

    private static void RecordMeasuredDuration(DurationMetricKind kind, double milliseconds)
    {
        switch (kind)
        {
            case DurationMetricKind.Tick:
                TickLatencyWindow.Record(milliseconds);
                RecordDuration(ref _lastTickDurationMicroseconds, ref _maximumTickDurationMicroseconds, milliseconds);
                break;
            case DurationMetricKind.DatabaseSave:
                DatabaseSaveLatencyWindow.Record(milliseconds);
                RecordDuration(
                    ref _lastDatabaseSaveDurationMicroseconds,
                    ref _maximumDatabaseSaveDurationMicroseconds,
                    milliseconds);
                break;
        }
    }

    private static ShardMetricState TryGetShardMetric(string shardId)
    {
        string normalized = shardId ?? string.Empty;
        if (ShardMetrics.TryGetValue(normalized, out ShardMetricState existing))
        {
            return existing;
        }

        int reserved = Interlocked.Increment(ref _registeredShardMetricCount);
        if (reserved > MaximumShardMetricCount)
        {
            Interlocked.Decrement(ref _registeredShardMetricCount);
            SnapshotCounters.Increment(SnapshotShardMetricRegistrationRejected);
            return null;
        }

        var created = new ShardMetricState(normalized);
        if (ShardMetrics.TryAdd(normalized, created))
        {
            return created;
        }

        Interlocked.Decrement(ref _registeredShardMetricCount);
        return ShardMetrics.TryGetValue(normalized, out existing) ? existing : null;
    }

    internal enum DurationMetricKind : byte
    {
        None = 0,
        Tick = 1,
        DatabaseSave = 2
    }

    private sealed class ShardMetricState
    {
        private readonly string _shardId;
        private int _workerIndex = -1;
        private long _workItems;
        private long _lastWorkDurationMicroseconds;
        private long _maximumWorkDurationMicroseconds;

        public ShardMetricState(string shardId)
        {
            _shardId = shardId;
        }

        public void Assign(int workerIndex)
        {
            Volatile.Write(ref _workerIndex, workerIndex);
        }

        public void RecordWork(int workerIndex, TimeSpan duration)
        {
            Assign(workerIndex);
            Interlocked.Increment(ref _workItems);
            RecordDuration(
                ref _lastWorkDurationMicroseconds,
                ref _maximumWorkDurationMicroseconds,
                duration.TotalMilliseconds);
        }

        public GameServerShardMetricSnapshot Snapshot() => new(
            _shardId,
            Volatile.Read(ref _workerIndex),
            Interlocked.Read(ref _workItems),
            ReadDurationMilliseconds(ref _lastWorkDurationMicroseconds),
            ReadDurationMilliseconds(ref _maximumWorkDurationMicroseconds));
    }

    internal readonly struct DurationScope : IDisposable
    {
        private readonly Histogram<double> _histogram;
        private readonly long _startedTimestamp;
        private readonly DurationMetricKind _kind;
        private readonly WorldTickStageBudgetTracker _budgetTracker;
        private readonly WorldTickStage _tickStage;

        public DurationScope(
            Histogram<double> histogram,
            DurationMetricKind kind = DurationMetricKind.None,
            WorldTickStageBudgetTracker budgetTracker = null,
            WorldTickStage tickStage = default)
        {
            _histogram = histogram;
            _startedTimestamp = Stopwatch.GetTimestamp();
            _kind = kind;
            _budgetTracker = budgetTracker;
            _tickStage = tickStage;
        }

        public void Dispose()
        {
            double milliseconds = Stopwatch.GetElapsedTime(_startedTimestamp).TotalMilliseconds;
            _histogram.Record(milliseconds);
            RecordMeasuredDuration(_kind, milliseconds);
            _budgetTracker?.RecordStage(_tickStage, milliseconds);
        }
    }
}
