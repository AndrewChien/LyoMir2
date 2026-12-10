using GameSvr.Simulation;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class RobotDecisionBudgetSchedulerTests
{
    [Fact]
    public void WeightedBucketsEnforcePerTickMaximumAndAdvanceFairCursors()
    {
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(
            MaxDecisionsPerTick: 8,
            FastIntervalThresholdMilliseconds: 100,
            NormalIntervalThresholdMilliseconds: 300,
            LifecycleWeight: 1,
            FastWeight: 1,
            NormalWeight: 1,
            SlowWeight: 1));
        List<RobotPlayObject> robots = CreateFourBuckets(4);
        var firstTick = new List<RobotPlayObject>();

        int firstScheduled = scheduler.Schedule(100, 2_000, robots, robot =>
        {
            firstTick.Add(robot);
            return true;
        });

        Assert.Equal(8, firstScheduled);
        Assert.Equal(8, firstTick.Distinct(ReferenceEqualityComparer.Instance).Count());
        Assert.Equal(2, firstTick.Count(robot => scheduler.Classify(robot) == RobotDecisionBudgetBucket.Lifecycle));
        Assert.Equal(2, firstTick.Count(robot => scheduler.Classify(robot) == RobotDecisionBudgetBucket.Fast));
        Assert.Equal(2, firstTick.Count(robot => scheduler.Classify(robot) == RobotDecisionBudgetBucket.Normal));
        Assert.Equal(2, firstTick.Count(robot => scheduler.Classify(robot) == RobotDecisionBudgetBucket.Slow));
        Assert.Equal(0, scheduler.Schedule(100, 2_000, robots, _ => true));

        var secondTick = new List<RobotPlayObject>();
        Assert.Equal(8, scheduler.Schedule(101, 2_000, robots, robot =>
        {
            secondTick.Add(robot);
            return true;
        }));
        Assert.Empty(firstTick.Intersect(secondTick, ReferenceEqualityComparer.Instance));

        RobotDecisionBudgetSnapshot snapshot = scheduler.Snapshot();
        Assert.Equal(101, snapshot.WorldTick);
        Assert.Equal(8, snapshot.ScheduledThisTick);
        Assert.Equal(0, snapshot.RemainingThisTick);
        Assert.Equal(16, snapshot.TotalScheduled);
    }

    [Fact]
    public void CadenceUsesEachRobotsRunIntervalAndUnusedBucketsCanBeBorrowed()
    {
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(
            MaxDecisionsPerTick: 6,
            FastIntervalThresholdMilliseconds: 100,
            NormalIntervalThresholdMilliseconds: 300,
            LifecycleWeight: 1,
            FastWeight: 1,
            NormalWeight: 1,
            SlowWeight: 1));
        var fast = new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 50, m_dwRunTick = 0 };
        var normal = new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 250, m_dwRunTick = 0 };
        var slow = new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 1_000, m_dwRunTick = 0 };
        var scheduled = new List<RobotPlayObject>();

        Assert.Equal(1, scheduler.Schedule(7, 100, new[] { fast, normal, slow }, robot =>
        {
            scheduled.Add(robot);
            return true;
        }));
        Assert.Equal(new[] { fast }, scheduled);

        Assert.Equal(2, scheduler.Schedule(8, 300, new[] { fast, normal, slow }, robot =>
        {
            scheduled.Add(robot);
            return true;
        }));
        Assert.Contains(fast, scheduled);
        Assert.Contains(normal, scheduled);
        Assert.DoesNotContain(slow, scheduled);
        Assert.True(scheduler.Snapshot().TotalCadenceDeferred > 0);
    }

    [Fact]
    public void RejectedSchedulesDoNotConsumeBudgetAndCanRetryInSameTick()
    {
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(2, 100, 300, 1, 1, 1, 1));
        var first = new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 50, m_dwRunTick = 0 };
        var second = new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 50, m_dwRunTick = 0 };
        var robots = new[] { first, second };

        Assert.Equal(0, scheduler.Schedule(3, 500, robots, _ => false));
        Assert.Equal(2, scheduler.Snapshot().RemainingThisTick);

        var accepted = new List<RobotPlayObject>();
        Assert.Equal(2, scheduler.Schedule(3, 500, robots, robot =>
        {
            accepted.Add(robot);
            return true;
        }));
        Assert.Equal(2, accepted.Distinct(ReferenceEqualityComparer.Instance).Count());
        Assert.True(scheduler.Snapshot().TotalScheduleRejected >= 2);
    }

    [Fact]
    public void UserEngineAlwaysRoutesThroughBudgetSchedulerWithoutUnboundedFallback()
    {
        WithEnvironment(() =>
        {
            var engine = new UserEngine();
            try
            {
                Assert.Equal(256, engine.RobotDecisionBudgetSnapshotForValidation.MaxDecisionsPerTick);
            }
            finally
            {
                engine.Stop();
            }
        });

        string source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        string scheduler = ExtractMethod(source, "private void ScheduleAIPlayObjectWorldInputs()");
        Assert.Contains("_robotDecisionBudgetScheduler.Schedule(", scheduler, StringComparison.Ordinal);
        Assert.Contains("TryScheduleAIWorldTick", scheduler, StringComparison.Ordinal);
        Assert.DoesNotContain("ScheduleAIPlayObjectWorldInputsWithoutBudgets", source, StringComparison.Ordinal);
        Assert.DoesNotContain("RobotDecisionBudgetFeature", source, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SingleWriterPublishesLockFreeSnapshotsAndRejectsForeignWriter()
    {
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(8, 100, 300, 1, 1, 1, 1));
        List<RobotPlayObject> robots = CreateFourBuckets(2);
        Assert.Equal(8, scheduler.Schedule(1, 2_000, robots, _ => true));

        Task snapshotReader = Task.Run(() =>
        {
            for (int index = 0; index < 10_000; index++)
            {
                RobotDecisionBudgetSnapshot snapshot = scheduler.Snapshot();
                Assert.InRange(snapshot.ScheduledThisTick, 0, snapshot.MaxDecisionsPerTick);
                Assert.Equal(snapshot.MaxDecisionsPerTick,
                    snapshot.ScheduledThisTick + snapshot.RemainingThisTick);
            }
        });

        for (long worldTick = 2; worldTick <= 32; worldTick++)
        {
            scheduler.Schedule(worldTick, 2_000, robots, _ => true);
        }

        await snapshotReader;
        InvalidOperationException error = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Task.Run(() => scheduler.Schedule(33, 2_000, robots, _ => true)));
        Assert.Contains("writer thread", error.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(32, scheduler.Snapshot().WorldTick);
    }

    private static List<RobotPlayObject> CreateFourBuckets(int countPerBucket)
    {
        var result = new List<RobotPlayObject>(countPerBucket * 4);
        for (int index = 0; index < countPerBucket; index++)
        {
            result.Add(new RobotPlayObject { m_boReadyRun = false, m_nRunTime = 0, m_dwRunTick = 0, m_sCharName = "Lifecycle-" + index });
            result.Add(new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 50, m_dwRunTick = 0, m_sCharName = "Fast-" + index });
            result.Add(new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 250, m_dwRunTick = 0, m_sCharName = "Normal-" + index });
            result.Add(new RobotPlayObject { m_boReadyRun = true, m_nRunTime = 1_000, m_dwRunTick = 0, m_sCharName = "Slow-" + index });
        }

        return result;
    }

    private static void WithEnvironment(Action action)
    {
        string? previousWorldBuffers = Environment.GetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS");
        string? previousMaximum = Environment.GetEnvironmentVariable(RobotDecisionBudgetOptions.MaxDecisionsEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", "0");
            Environment.SetEnvironmentVariable(RobotDecisionBudgetOptions.MaxDecisionsEnvironmentVariable, null);
            action();
        }
        finally
        {
            Environment.SetEnvironmentVariable("LYOMIR2_WORLD_COMMAND_BUFFERS", previousWorldBuffers);
            Environment.SetEnvironmentVariable(RobotDecisionBudgetOptions.MaxDecisionsEnvironmentVariable, previousMaximum);
        }
    }

    private static string ExtractMethod(string source, string signature)
    {
        int start = source.IndexOf(signature, StringComparison.Ordinal);
        Assert.True(start >= 0, $"Method not found: {signature}");
        int openBrace = source.IndexOf('{', start);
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
