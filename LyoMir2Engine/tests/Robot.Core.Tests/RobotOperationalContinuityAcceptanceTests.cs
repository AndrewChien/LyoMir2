using Robot.Core;
using System.Text.Json;

namespace Robot.Core.Tests;

public sealed class RobotOperationalContinuityAcceptanceTests
{
    [Fact]
    public void ReloadBehaviorAppliesNewPolicyWithoutResettingRuntimeState()
    {
        RobotConfiguration configuration = Configuration(
            id: 5001,
            seed: 0x12345678,
            behavior: new RobotBehaviorConfig
            {
                EnableWander = false,
                EnableItemPickup = false,
                SearchRange = 12
            });
        var runtime = new RobotRuntime(configuration);
        runtime.Start();

        RobotDecision beforeReload = runtime.Decide(Observe(10));
        RobotRuntimeState stateBeforeReload = runtime.State;

        runtime.ReloadBehavior(configuration.Behavior with
        {
            EnableWander = true,
            WanderRadius = 3,
            WanderIntervalTicks = 1
        });

        RobotDecision afterReload = runtime.Decide(Observe(11));

        Assert.Equal(RobotDecisionKind.None, beforeReload.Kind);
        Assert.Equal(RobotDecisionKind.Wander, afterReload.Kind);
        Assert.Equal(stateBeforeReload.StartCount, runtime.State.StartCount);
        Assert.Equal(stateBeforeReload.LastObservedTick + 1, runtime.State.LastObservedTick);
        Assert.Equal(stateBeforeReload.Blackboard.DecisionSequence + 1, runtime.Blackboard.DecisionSequence);
        Assert.Equal(stateBeforeReload.Blackboard.StateTransitionCount + 1, runtime.Blackboard.StateTransitionCount);
        Assert.Equal(RobotBehaviorState.Wander, runtime.Blackboard.CurrentState);
    }

    [Fact]
    public void InvalidReloadLeavesPreviousPolicyAndStateIntact()
    {
        RobotConfiguration configuration = Configuration(
            id: 5002,
            seed: 77,
            behavior: new RobotBehaviorConfig { EnableWander = false });
        var runtime = new RobotRuntime(configuration);
        runtime.Start();
        _ = runtime.Decide(Observe(1));
        RobotRuntimeState stateBeforeReload = runtime.State;
        RobotConfiguration configurationBeforeReload = runtime.Configuration;

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            runtime.ReloadBehavior(configuration.Behavior with { WanderIntervalTicks = 0 }));

        Assert.Equal(configurationBeforeReload, runtime.Configuration);
        Assert.Equal(stateBeforeReload, runtime.State);
        Assert.Equal(RobotDecisionKind.None, runtime.Decide(Observe(2)).Kind);
    }

    [Fact]
    public void JsonStoreRestoresAcrossNewStoreInstanceAndAcceptsBehaviorDrift()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "lyomir-robot-runtime-tests",
            Guid.NewGuid().ToString("N"));
        try
        {
            RobotBehaviorConfig originalBehavior = new()
            {
                EnableWander = true,
                WanderRadius = 4,
                WanderIntervalTicks = 1,
                EnableItemPickup = false
            };
            RobotConfiguration originalConfiguration = Configuration(5003, 0x10203040, originalBehavior);
            var firstStore = new JsonFileRobotRuntimeStore(directory);
            var firstRuntime = new RobotRuntime(originalConfiguration, firstStore);
            firstRuntime.Start();
            _ = firstRuntime.Decide(Observe(1));
            _ = firstRuntime.Decide(Observe(2));
            firstRuntime.ReloadBehavior(originalBehavior with { WanderRadius = 2 });
            _ = firstRuntime.Decide(Observe(3));
            firstRuntime.Checkpoint();
            RobotRuntimeState checkpointedState = firstRuntime.State;

            string snapshotPath = Path.Combine(directory, "robot-5003.json");
            Assert.True(File.Exists(snapshotPath));
            Assert.Empty(Directory.GetFiles(directory, "*.tmp", SearchOption.TopDirectoryOnly));

            RobotBehaviorConfig restartBehavior = originalBehavior with
            {
                WanderRadius = 1,
                WanderIntervalTicks = 2
            };
            RobotConfiguration restartConfiguration = Configuration(5003, 0x10203040, restartBehavior);
            var secondStore = new JsonFileRobotRuntimeStore(directory);
            var restoredRuntime = new RobotRuntime(restartConfiguration, secondStore);
            restoredRuntime.Start();

            Assert.Equal(checkpointedState.LastObservedTick, restoredRuntime.State.LastObservedTick);
            Assert.Equal(checkpointedState.StartCount + 1, restoredRuntime.State.StartCount);
            Assert.Equal(checkpointedState.Blackboard, restoredRuntime.Blackboard);
            Assert.Equal(restartBehavior, restoredRuntime.Configuration.Behavior);
            Assert.Equal(RobotLifecyclePhase.Running, restoredRuntime.State.Phase);

            RobotDecision continued = restoredRuntime.Decide(Observe(4));
            Assert.Equal(RobotDecisionKind.Wander, continued.Kind);
            Assert.Equal(checkpointedState.Blackboard.WanderX, continued.X);
            Assert.Equal(checkpointedState.Blackboard.WanderY, continued.Y);

            restoredRuntime.Stop();
            Assert.True(secondStore.Remove(restartConfiguration.Identity));
            Assert.False(File.Exists(snapshotPath));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    [Fact]
    public async Task JsonStoreSerializesConcurrentReadsAndAtomicWrites()
    {
        string directory = Path.Combine(
            Path.GetTempPath(),
            "lyomir-robot-runtime-concurrency-tests",
            Guid.NewGuid().ToString("N"));
        var identity = new RobotIdentity(5004);
        RobotConfiguration configuration = Configuration(
            identity.Value,
            0x55667788,
            new RobotBehaviorConfig
            {
                EnableWander = true,
                WanderRadius = 3,
                WanderIntervalTicks = 1
            });
        var store = new JsonFileRobotRuntimeStore(directory);

        RobotRuntimeSnapshot CreateSnapshot(int value)
        {
            var blackboard = new RobotBlackboard(unchecked((uint)(value + 1)))
            {
                DecisionSequence = value,
                StateTransitionCount = value
            };
            return new RobotRuntimeSnapshot(
                RobotRuntimeSnapshot.CurrentSchemaVersion,
                configuration,
                new RobotRuntimeState(RobotLifecyclePhase.Running, value, 1, blackboard));
        }

        try
        {
            Task[] workers = Enumerable.Range(0, 16)
                .Select(worker => Task.Run(() =>
                {
                    for (var iteration = 0; iteration < 50; iteration++)
                    {
                        RobotRuntimeSnapshot candidate = CreateSnapshot((worker * 100) + iteration);
                        store.Save(candidate);
                        Assert.True(store.TryLoad(identity, out RobotRuntimeSnapshot loaded));
                        loaded.Validate();
                        Assert.Equal(identity, loaded.Configuration.Identity);
                    }
                }))
                .ToArray();

            await Task.WhenAll(workers);

            RobotRuntimeSnapshot final = CreateSnapshot(10_000);
            store.Save(final);
            Assert.True(store.TryLoad(identity, out RobotRuntimeSnapshot restored));
            Assert.Equal(final, restored);

            string snapshotPath = Path.Combine(directory, "robot-5004.json");
            using JsonDocument document = JsonDocument.Parse(File.ReadAllBytes(snapshotPath));
            Assert.Equal(RobotRuntimeSnapshot.CurrentSchemaVersion, document.RootElement.GetProperty("SchemaVersion").GetInt32());
            Assert.Empty(Directory.GetFiles(directory, "*.tmp", SearchOption.TopDirectoryOnly));
        }
        finally
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }
    }

    private static RobotConfiguration Configuration(
        long id,
        uint seed,
        RobotBehaviorConfig behavior)
    {
        return new RobotConfiguration(new RobotIdentity(id), seed, behavior);
    }

    private static RobotObservation Observe(long tick)
    {
        return new RobotObservation(
            tick,
            new RobotSelfState(10, 10, 100, 100, 0, -1, true, true),
            ReadOnlyMemory<RobotVisibleActor>.Empty,
            ReadOnlyMemory<RobotVisibleItem>.Empty);
    }
}
