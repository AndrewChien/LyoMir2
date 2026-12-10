using AdminContracts;
using DBSvr;
using GameSvr.Runtime;
using GameSvr.Simulation;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RuntimeTuningTests
{
    [Fact]
    public void GameCoordinatorPublishesVersionedPendingStateAndRestoresStartupDefaults()
    {
        var defaults = new GameRuntimeTuningValues(256, 65_536, 256, 0);
        var coordinator = new GameRuntimeTuningCoordinator(defaults);
        var request = new GameServerRuntimeTuningUpdateRequestDto
        {
            ExpectedVersion = 0,
            Values = new GameServerRuntimeTuningValuesDto
            {
                NonCriticalAiDecisionsPerTick = 96,
                BroadcastMaxBatchBytes = 32_768,
                BroadcastMaxBatchMessages = 64,
                MaxMonsterSpawnsPerTick = 20
            },
            Actor = "operator",
            Reason = "load test"
        };

        GameServerRuntimeTuningPreviewDto preview = coordinator.Preview(request);
        Assert.True(preview.Valid);
        Assert.Equal(4, preview.Changes.Count);

        GameServerRuntimeTuningUpdateResultDto queued = coordinator.RequestUpdate(request);
        Assert.True(queued.Success);
        Assert.True(queued.Accepted);
        Assert.True(queued.Snapshot.Pending);
        Assert.Equal(1, queued.Snapshot.RequestedVersion);
        Assert.Equal(0, queued.Snapshot.AppliedVersion);

        GameRuntimeTuningValues applied = default;
        Assert.True(coordinator.TryApplyPending(73, value => applied = value, out var appliedSnapshot));
        Assert.Equal(96, applied.NonCriticalAiDecisionsPerTick);
        Assert.False(appliedSnapshot.Pending);
        Assert.Equal(73, appliedSnapshot.AppliedAtWorldTick);
        Assert.Equal("operator", appliedSnapshot.RequestedBy);

        GameServerRuntimeTuningUpdateResultDto conflict = coordinator.RequestUpdate(request);
        Assert.False(conflict.Success);
        Assert.True(conflict.VersionConflict);

        var restore = new GameServerRuntimeTuningUpdateRequestDto
        {
            ExpectedVersion = 1,
            RestoreStartupDefaults = true,
            Actor = "operator",
            Reason = "recover baseline"
        };
        Assert.True(coordinator.RequestUpdate(restore).Accepted);
        Assert.True(coordinator.TryApplyPending(74, value => applied = value, out var restored));
        Assert.Equal(defaults, applied);
        Assert.Equal(2, restored.AppliedVersion);
        Assert.Equal(256, restored.Applied.NonCriticalAiDecisionsPerTick);
    }

    [Fact]
    public void AiBudgetPublicationDoesNotStealSchedulerWriterAndAppliesAtNextObservedTick()
    {
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(8, 100, 300, 1, 1, 1, 1));
        var robots = Enumerable.Range(0, 12)
            .Select(index => new RobotPlayObject
            {
                m_boReadyRun = false,
                m_nRunTime = 0,
                m_dwRunTick = 0,
                m_sCharName = "Lifecycle-" + index
            })
            .ToArray();

        Assert.Equal(8, scheduler.Schedule(10, 1_000, robots, _ => true));
        Exception? publicationError = null;
        var publisher = new Thread(() =>
        {
            try
            {
                scheduler.PublishMaxDecisionsPerTick(3);
            }
            catch (Exception exception)
            {
                publicationError = exception;
            }
        });
        publisher.Start();
        Assert.True(publisher.Join(TimeSpan.FromSeconds(5)));
        Assert.Null(publicationError);
        Assert.Equal(8, scheduler.Snapshot().MaxDecisionsPerTick);

        Assert.Equal(3, scheduler.Schedule(11, 1_000, robots, _ => true));
        Assert.Equal(3, scheduler.Snapshot().MaxDecisionsPerTick);
        Assert.Equal(0, scheduler.Snapshot().RemainingThisTick);
    }

    [Fact]
    public void BroadcastLimitsCanChangeOnlyBetweenDrainsAndNewLimitControlsFollowingBatch()
    {
        var payload = new SharedWorldOutputPayload(701, new ClientPacket { Ident = 701 }.GetBuffer());
        using var commands = new WorldCommandBuffer(inputCapacity: 2, outputCapacity: 16, maxOutputBytes: 16_384);
        using var batcher = new WorldOutputBatcher(maxBatchBytes: 4096, maxBatchMessages: 8);

        EnqueueOutputs(commands, payload, count: 4, tick: 1);
        var first = new List<byte[]>();
        Assert.Equal(4, batcher.Drain(
            commands,
            16,
            (_, buffer) => first.Add(buffer.ToArray()),
            (_, batch) =>
            {
                first.Add(ConsumeSharedBatch(batch));
                return true;
            }));
        Assert.Single(first);

        batcher.UpdateLimits(maxBatchBytes: 4096, maxBatchMessages: 2);
        EnqueueOutputs(commands, payload, count: 5, tick: 2);
        var second = new List<byte[]>();
        Assert.Equal(5, batcher.Drain(
            commands,
            16,
            (_, buffer) => second.Add(buffer.ToArray()),
            (_, batch) =>
            {
                second.Add(ConsumeSharedBatch(batch));
                return true;
            }));
        Assert.Equal(3, second.Count);
    }

    private static byte[] ConsumeSharedBatch(SharedGateSendBatch batch)
    {
        using (batch)
        {
            var wire = new byte[batch.SendLength];
            batch.CopyTo(wire);
            return wire;
        }
    }

    [Fact]
    public void UserEngineAppliesPublishedGameSettingsAtExplicitWorldBoundary()
    {
        var engine = new UserEngine();
        try
        {
            GameServerRuntimeTuningSnapshotDto before = engine.GetRuntimeTuningSnapshot();
            var request = new GameServerRuntimeTuningUpdateRequestDto
            {
                ExpectedVersion = before.RequestedVersion,
                Values = new GameServerRuntimeTuningValuesDto
                {
                    NonCriticalAiDecisionsPerTick = 32,
                    BroadcastMaxBatchBytes = 8192,
                    BroadcastMaxBatchMessages = 16,
                    MaxMonsterSpawnsPerTick = 7
                },
                Actor = "test",
                Reason = "boundary"
            };

            Assert.True(engine.RequestRuntimeTuningUpdate(request).Snapshot.Pending);
            Assert.True(engine.GetRuntimeTuningSnapshot().Pending);
            engine.ApplyPendingRuntimeTuningForValidation(901);

            GameServerRuntimeTuningSnapshotDto after = engine.GetRuntimeTuningSnapshot();
            Assert.False(after.Pending);
            Assert.Equal(901, after.AppliedAtWorldTick);
            Assert.Equal(32, after.Applied.NonCriticalAiDecisionsPerTick);
            Assert.Equal(8192, after.Applied.BroadcastMaxBatchBytes);
            Assert.Equal(16, after.Applied.BroadcastMaxBatchMessages);
            Assert.Equal(7, after.Applied.MaxMonsterSpawnsPerTick);
        }
        finally
        {
            engine.Stop();
        }
    }

    [Fact]
    public void DatabaseBatchSizeUsesVersionChecksAndRestoresStartupDefault()
    {
        PlayDataSaveBatchSizeRuntime.ResetForValidation(16);
        var request = new DatabaseServerRuntimeTuningUpdateRequestDto
        {
            ExpectedVersion = 0,
            Values = new DatabaseServerRuntimeTuningValuesDto { SaveBatchSize = 8 },
            Actor = "operator",
            Reason = "reduce statement size"
        };

        Assert.True(PlayDataSaveBatchSizeRuntime.Preview(request).Valid);
        DatabaseServerRuntimeTuningUpdateResultDto updated = PlayDataSaveBatchSizeRuntime.Update(request);
        Assert.True(updated.Success);
        Assert.Equal(1, updated.Snapshot.AppliedVersion);
        Assert.Equal(8, PlayDataSaveBatchSizeRuntime.CaptureForTransaction());

        Assert.True(PlayDataSaveBatchSizeRuntime.Update(request).VersionConflict);
        var restore = new DatabaseServerRuntimeTuningUpdateRequestDto
        {
            ExpectedVersion = 1,
            RestoreStartupDefaults = true,
            Actor = "operator",
            Reason = "recover baseline"
        };
        Assert.True(PlayDataSaveBatchSizeRuntime.Update(restore).Success);
        Assert.Equal(16, PlayDataSaveBatchSizeRuntime.CaptureForTransaction());
    }

    private static void EnqueueOutputs(
        WorldCommandBuffer commands,
        SharedWorldOutputPayload payload,
        int count,
        long tick)
    {
        for (int index = 0; index < count; index++)
        {
            Assert.True(commands.TryEnqueueClientOutput(
                tick,
                3,
                new WorldClientOutput(1_000 + index, (ushort)index, payload)));
        }
    }
}
