using GameSvr.Simulation;
using SystemModule;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotWorldInputPipelineTests
{
    [Fact]
    public void LifecycleTickIsDeduplicatedAndRunsOnlyDuringWorldInputDrain()
    {
        WithPipelineEnvironment(inputCapacity: 8, () =>
        {
            UserEngine? engine = null;
            Action<RobotPlayObject>? previousObserver = UserEngine.RobotWorldTickObserverForValidation;
            try
            {
                engine = new UserEngine();
                var robot = new RobotPlayObject
                {
                    m_nSessionID = 73,
                    m_boOffLineFlag = true,
                    m_boGhost = true,
                    m_sCharName = "PipelineRobot"
                };
                engine.AddAIPlayObjectForValidation(robot);

                var executions = new List<RobotPlayObject>();
                UserEngine.RobotWorldTickObserverForValidation = executions.Add;

                Assert.True(engine.ScheduleAIPlayObjectWorldTickForValidation(robot));
                Assert.False(engine.ScheduleAIPlayObjectWorldTickForValidation(robot));
                Assert.Equal(1, engine.PendingAIWorldTickCountForValidation);
                Assert.Empty(executions);

                Assert.Equal(1, engine.DrainWorldInputsForValidation(1));
                Assert.Single(executions);
                Assert.Same(robot, executions[0]);
                Assert.Equal(0, engine.PendingAIWorldTickCountForValidation);

                Assert.True(engine.ScheduleAIPlayObjectWorldTickForValidation(robot));
                Assert.Equal(1, engine.DrainWorldInputsForValidation(1));
                Assert.Equal(2, executions.Count);
            }
            finally
            {
                UserEngine.RobotWorldTickObserverForValidation = previousObserver;
                engine?.Stop();
            }
        });
    }

    [Fact]
    public void CapacityAndStopRejectionsDoNotLeakPendingLifecycleTicks()
    {
        WithPipelineEnvironment(inputCapacity: 1, () =>
        {
            UserEngine? engine = null;
            Action<RobotPlayObject>? previousObserver = UserEngine.RobotWorldTickObserverForValidation;
            try
            {
                engine = new UserEngine();
                var first = new RobotPlayObject { m_nSessionID = 81, m_sCharName = "CapacityRobot" };
                var second = new RobotPlayObject { m_nSessionID = 82, m_sCharName = "CapacityRobot" };
                engine.AddAIPlayObjectForValidation(first);
                engine.AddAIPlayObjectForValidation(second);
                UserEngine.RobotWorldTickObserverForValidation = _ => { };

                Assert.True(engine.ScheduleAIPlayObjectWorldTickForValidation(first));
                Assert.False(engine.ScheduleAIPlayObjectWorldTickForValidation(second));
                Assert.Equal(1, engine.PendingAIWorldTickCountForValidation);

                Assert.Equal(1, engine.DrainWorldInputsForValidation(1));
                Assert.Equal(0, engine.PendingAIWorldTickCountForValidation);

                engine.Stop();
                Assert.False(engine.ScheduleAIPlayObjectWorldTickForValidation(first));
                Assert.Equal(0, engine.PendingAIWorldTickCountForValidation);
                engine = null;
            }
            finally
            {
                UserEngine.RobotWorldTickObserverForValidation = previousObserver;
                engine?.Stop();
            }
        });
    }

    [Fact]
    public void SchedulerOnlyProducesInputsAndWorldDrainOwnsLifecycleSideEffects()
    {
        string root = FindRepositoryRoot();
        string source = File.ReadAllText(Path.Combine(root, "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string scheduler = ExtractMethod(source, "private void ScheduleAIPlayObjectWorldInputs()");
        string executor = ExtractMethod(source, "private void ExecuteWorldInput(PlayerInputCommand command)");
        string worldTick = ExtractMethod(source, "private void ProcessAIPlayObjectWorldTick(RobotPlayObject playObject)");
        string lifecycleSemantics = ExtractMethod(source, "private bool ProcessAIPlayObjectLifecycleTick(TPlayObject playObject, int currentTick)");

        Assert.Contains("SnapshotAIPlayObjectsForScheduling()", scheduler, StringComparison.Ordinal);
        Assert.Contains("_robotDecisionBudgetScheduler.Schedule(", scheduler, StringComparison.Ordinal);
        Assert.Contains("TryScheduleAIWorldTick", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain(".Run(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain(".RunNotice(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain(".UserLogon(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain(".SearchViewRange(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain(".GameTimeChanged(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain("ReclaimAIPlayObject(", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain("m_dwRunTick =", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain("m_dwSearchTick =", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain("m_boReadyRun =", scheduler, StringComparison.Ordinal);

        Assert.Contains("PlayerInputKind.RobotLifecycleTick", executor, StringComparison.Ordinal);
        Assert.Contains("ProcessAIPlayObjectWorldTick(lifecycleRobot)", executor, StringComparison.Ordinal);
        Assert.True(
            executor.IndexOf("PlayerInputKind.RobotLifecycleTick", StringComparison.Ordinal)
            < executor.IndexOf("m_boOffLineFlag", StringComparison.Ordinal));
        Assert.Contains("ProcessAIPlayObjectLifecycleTick(playObject", worldTick, StringComparison.Ordinal);
        Assert.Contains("playObject.RunNotice()", lifecycleSemantics, StringComparison.Ordinal);
        Assert.Contains("playObject.UserLogon()", lifecycleSemantics, StringComparison.Ordinal);
        Assert.Contains("playObject.SearchViewRange()", lifecycleSemantics, StringComparison.Ordinal);
        Assert.Contains("playObject.GameTimeChanged()", lifecycleSemantics, StringComparison.Ordinal);
        Assert.Contains("playObject.Run()", lifecycleSemantics, StringComparison.Ordinal);
        Assert.Contains("ReclaimAIPlayObject(playObject", lifecycleSemantics, StringComparison.Ordinal);
        Assert.DoesNotContain("ProcessAiPlayObjectDataLegacy", source, StringComparison.Ordinal);
        Assert.DoesNotContain("ScheduleAIPlayObjectWorldInputsWithoutBudgets", source, StringComparison.Ordinal);
    }

    private static void WithPipelineEnvironment(int inputCapacity, Action action)
    {
        string? previousWorldBuffers = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS");
        string? previousCapacity = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY");
        try
        {
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", "0");
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY", inputCapacity.ToString());
            action();
        }
        finally
        {
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", previousWorldBuffers);
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_INPUT_CAPACITY", previousCapacity);
        }
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method not found: {signature}");
        int openBrace = source.IndexOf('{', start);
        Assert.True(openBrace >= 0, $"Method body not found: {signature}");
        int depth = 0;
        for (int index = openBrace; index < source.Length; index++)
        {
            if (source[index] == '{')
            {
                depth++;
            }
            else if (source[index] == '}' && --depth == 0)
            {
                return source[start..(index + 1)];
            }
        }

        throw new InvalidOperationException($"Method body not found: {signature}");
    }

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("Unable to locate LyoMir2.sln.");
    }
}
