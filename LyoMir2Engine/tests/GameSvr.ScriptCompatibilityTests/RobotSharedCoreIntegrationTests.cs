using System.Reflection;
using System.Text;
using Robot.Core;
using Robot.GameSvrAdapter;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotSharedCoreIntegrationTests
{
    [Fact]
    public void GameSvrAutoLoginUsesInProcessHostingPolicyBeforeCreatingRobots()
    {
        string sourcePath = Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "GameApp.cs");
        string source = File.ReadAllText(sourcePath);
        int methodStart = source.IndexOf("public void StartAutoLoginRobots()", StringComparison.Ordinal);
        int nextMethod = source.IndexOf("private static void ApplyDatabaseStartupOptions", methodStart, StringComparison.Ordinal);
        string startupSlice = source[methodStart..nextMethod];

        int policyIndex = startupSlice.IndexOf("RobotHostingPolicy.FromEnvironment()", StringComparison.Ordinal);
        int restoreIndex = startupSlice.IndexOf("RobotLifecycle.RestoreRuntimeState", StringComparison.Ordinal);
        int queueIndex = startupSlice.IndexOf("RobotLifecycle.QueueConfiguredRobots", StringComparison.Ordinal);

        Assert.True(policyIndex >= 0);
        Assert.True(policyIndex < restoreIndex);
        Assert.True(policyIndex < queueIndex);
        Assert.Contains("hostSelection.UsesProtocolAdapter", startupSlice, StringComparison.Ordinal);
        Assert.Contains("return;", startupSlice[policyIndex..restoreIndex], StringComparison.Ordinal);
    }

    [Fact]
    public void AuthorityModeCannotBeDisabledOrShadowed()
    {
        string root = FindRepositoryRoot();
        string adapter = Path.Combine(root, "src", "Robot.GameSvrAdapter");
        string shared = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "RobotPlay", "RobotPlayObject.SharedCore.cs"));

        Assert.False(File.Exists(Path.Combine(adapter, "RobotCoreRollout.cs")));
        Assert.DoesNotContain("LYOMIR_ROBOT_CORE_MODE", shared, StringComparison.Ordinal);
        Assert.DoesNotContain("Rollout", shared, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreCommandSink.TrySubmit", shared, StringComparison.Ordinal);
    }

    [Fact]
    public void RobotPlayObjectContainsAuthoritativeSharedCoreDecision()
    {
        var method = typeof(RobotPlayObject).GetMethod(
            "RunSharedRobotCoreDecision",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        var metrics = typeof(RobotPlayObject).GetMethod(
            "GetSharedRobotCoreMetrics",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);

        Assert.NotNull(method);
        Assert.NotNull(metrics);
        Assert.Equal(typeof(RobotCoreAuthorityMetricSnapshot), metrics!.ReturnType);
    }

    [Fact]
    public void SharedCoreExposesQueuedWorldCommandExecutorAndCompletePerceptionBuffers()
    {
        const System.Reflection.BindingFlags instance =
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        Type type = typeof(RobotPlayObject);

        Assert.NotNull(type.GetMethod("ApplySharedRobotCoreCommand", instance));
        Assert.NotNull(type.GetField("_sharedRobotCoreCommandSink", instance));
        Assert.NotNull(type.GetField("_sharedRobotCoreActors", instance));
        Assert.NotNull(type.GetField("_sharedRobotCoreItems", instance));
        Assert.NotNull(type.GetField("_sharedRobotCoreSkills", instance));
        Assert.NotNull(type.GetField("_sharedRobotCoreInventory", instance));
    }

    [Fact]
    public void SharedCoreDecisionAlwaysQueuesCommandsAndCannotDirectlyMutateWorld()
    {
        string sourcePath = Path.Combine(
            FindRepositoryRoot(),
            "src", "GameSvr",
            "RobotPlay",
            "RobotPlayObject.SharedCore.cs");
        string source = File.ReadAllText(sourcePath);
        int compatibilityStart = source.IndexOf("private void RunSharedRobotCoreDecision", StringComparison.Ordinal);
        int executorStart = source.IndexOf("internal bool ApplySharedRobotCoreCommand", StringComparison.Ordinal);
        string compatibilitySlice = source[compatibilityStart..executorStart];

        Assert.Contains("GameSvrRobotPerceptionSnapshot", compatibilitySlice, StringComparison.Ordinal);
        Assert.Contains("_sharedRobotCoreCommandSink.TrySubmit", compatibilitySlice, StringComparison.Ordinal);
        Assert.DoesNotContain("Rollout", compatibilitySlice, StringComparison.Ordinal);
        Assert.DoesNotContain("SetTargetCreat(", compatibilitySlice, StringComparison.Ordinal);
        Assert.Contains("CaptureSharedRobotCoreDirective(actorCount, itemCount)", compatibilitySlice, StringComparison.Ordinal);
        Assert.Contains("ReadOnlyMemory<RobotTaskSummary>.Empty", compatibilitySlice, StringComparison.Ordinal);
    }

    [Fact]
    public void AiConfigReloadUpdatesRunningSharedCoreWithoutResettingBlackboard()
    {
        string directory = CreateTemporaryDirectory();
        string configPath = Path.Combine(directory, "RobotConfig.txt");
        string previousConfigPath = M2Share.sConfigPath;
        var engine = new UserEngine();
        try
        {
            M2Share.sConfigPath = directory;
            WriteRobotCoreConfig(configPath, enableWander: false, wanderRadius: 2, searchRange: 8);
            var robot = new RobotPlayObject
            {
                m_sCharName = "HotReloadRobot",
                m_sFilePath = directory,
                m_sConfigFileName = "RobotConfig.txt"
            };
            engine.AddAIPlayObjectForValidation(robot);

            RobotAIConfigBatchReloadResult initialReload = engine.ReloadActiveAIObjectConfigs();
            Assert.Equal(1, initialReload.Succeeded);
            EnsureSharedCoreRuntime(robot);
            RobotRuntime runtime = GetSharedCoreRuntime(robot);
            Assert.Equal(RobotDecisionKind.None, runtime.Decide(Observe(1)).Kind);
            RobotRuntimeState stateBeforeReload = runtime.State;

            WriteRobotCoreConfig(configPath, enableWander: true, wanderRadius: 5, searchRange: 21);
            RobotAIConfigBatchReloadResult hotReload = engine.ReloadActiveAIObjectConfigs();
            RobotBehaviorConfig behavior = robot.GetSharedRobotCoreBehaviorConfig();

            Assert.Equal(1, hotReload.Succeeded);
            Assert.True(behavior.EnableWander);
            Assert.Equal(5, behavior.WanderRadius);
            Assert.Equal(21, behavior.SearchRange);
            Assert.Same(runtime, GetSharedCoreRuntime(robot));
            Assert.Equal(stateBeforeReload, runtime.State);
            Assert.Equal(RobotDecisionKind.Wander, runtime.Decide(Observe(2)).Kind);
        }
        finally
        {
            M2Share.sConfigPath = previousConfigPath;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SharedCoreCheckpointRestoresAcrossRobotRecreationWithStableIdentity()
    {
        string directory = CreateTemporaryDirectory();
        string previousConfigPath = M2Share.sConfigPath;
        try
        {
            M2Share.sConfigPath = directory;
            var first = new RobotPlayObject { m_sCharName = "  PersistenceRobot  " };
            first.ApplySharedRobotCoreBehaviorConfig(new RobotBehaviorConfig
            {
                EnableWander = true,
                EnableItemPickup = false,
                WanderRadius = 3,
                WanderIntervalTicks = 1
            });
            EnsureSharedCoreRuntime(first);
            RobotRuntime firstRuntime = GetSharedCoreRuntime(first);
            _ = firstRuntime.Decide(Observe(10));
            RobotRuntimeState checkpointed = firstRuntime.State;
            first.CheckpointSharedRobotCoreRuntime();
            RobotIdentity identity = first.ResolveSharedRobotCoreIdentity();

            string[] snapshots = Directory.GetFiles(directory, $"robot-{identity.Value}.json", SearchOption.AllDirectories);
            Assert.Single(snapshots);
            Assert.Empty(Directory.GetFiles(directory, "*.tmp", SearchOption.AllDirectories));

            var recreated = new RobotPlayObject { m_sCharName = "persistencerobot" };
            recreated.ApplySharedRobotCoreBehaviorConfig(new RobotBehaviorConfig
            {
                EnableWander = false,
                EnableItemPickup = false,
                SearchRange = 30
            });
            Assert.Equal(identity, recreated.ResolveSharedRobotCoreIdentity());
            EnsureSharedCoreRuntime(recreated);
            RobotRuntime restored = GetSharedCoreRuntime(recreated);

            Assert.Equal(checkpointed.LastObservedTick, restored.State.LastObservedTick);
            Assert.Equal(checkpointed.StartCount + 1, restored.State.StartCount);
            Assert.Equal(checkpointed.Blackboard, restored.Blackboard);
            Assert.False(restored.Configuration.Behavior.EnableWander);
            Assert.Equal(30, restored.Configuration.Behavior.SearchRange);
        }
        finally
        {
            M2Share.sConfigPath = previousConfigPath;
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void RuntimeStateCaptureCheckpointsSharedCoreBeforeSerializingLegacyState()
    {
        string sourcePath = Path.Combine(
            FindRepositoryRoot(),
            "src", "GameSvr",
            "Scripting",
            "RobotRuntimeStateStore.cs");
        string source = File.ReadAllText(sourcePath);
        int methodStart = source.IndexOf(
            "private static RobotPlayerRuntimeStateEntry BuildEntry(RobotPlayObject robot)",
            StringComparison.Ordinal);
        int nextMethod = source.IndexOf("private static TAILogon ToAILogon", methodStart, StringComparison.Ordinal);
        string method = source[methodStart..nextMethod];

        Assert.Contains("robot.CheckpointSharedRobotCoreRuntime();", method, StringComparison.Ordinal);
        Assert.True(
            method.IndexOf("CheckpointSharedRobotCoreRuntime", StringComparison.Ordinal) <
            method.IndexOf("new RobotPlayerRuntimeStateEntry", StringComparison.Ordinal));
    }

    private static void EnsureSharedCoreRuntime(RobotPlayObject robot)
    {
        typeof(RobotPlayObject).GetMethod(
            "EnsureSharedRobotCoreRuntime",
            BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(robot, null);
    }

    private static RobotRuntime GetSharedCoreRuntime(RobotPlayObject robot)
    {
        return (RobotRuntime)typeof(RobotPlayObject).GetField(
            "_sharedRobotCoreRuntime",
            BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(robot)!;
    }

    private static RobotObservation Observe(long tick)
    {
        return new RobotObservation(
            tick,
            new RobotSelfState(10, 10, 100, 100, 0, -1, true, true),
            ReadOnlyMemory<RobotVisibleActor>.Empty,
            ReadOnlyMemory<RobotVisibleItem>.Empty);
    }

    private static void WriteRobotCoreConfig(
        string path,
        bool enableWander,
        int wanderRadius,
        int searchRange)
    {
        string content = $"""
            [Info]
            [RobotCore]
            EnableWander={(enableWander ? "YES" : "NO")}
            EnableItemPickup=NO
            WanderRadius={wanderRadius}
            WanderIntervalTicks=1
            SearchRange={searchRange}
            """;
        File.WriteAllText(path, content, new UTF8Encoding(false));
    }

    private static string CreateTemporaryDirectory()
    {
        string path = Path.Combine(
            Path.GetTempPath(),
            "LyoMir2-SharedCore-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("未找到仓库根目录。");
    }

    [Fact]
    public void AuthorityMetricsTrackDecisionsAndQueueOutcomes()
    {
        var metrics = new RobotCoreAuthorityMetrics();

        metrics.RecordDecision();
        metrics.RecordCommand(accepted: true);
        metrics.RecordCommand(accepted: false);

        Assert.Equal(
            new RobotCoreAuthorityMetricSnapshot(1, 1, 1),
            metrics.Snapshot());
    }
}
