namespace GameSvr.ScriptCompatibilityTests;

public sealed class AIPlayObjectRegistryTests
{
    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("1", true)]
    [InlineData("true", true)]
    [InlineData("0", false)]
    [InlineData("false", false)]
    [InlineData("off", false)]
    [InlineData("OFF", false)]
    public void ShardingFeatureDefaultsOnAndSupportsSingleShardRollback(string? value, bool expected)
    {
        string? previousFlag = Environment.GetEnvironmentVariable(AIPlayObjectShardingFeature.EnvironmentVariable);
        string? previousCount = Environment.GetEnvironmentVariable(AIPlayObjectShardingFeature.ShardCountEnvironmentVariable);
        try
        {
            Environment.SetEnvironmentVariable(AIPlayObjectShardingFeature.EnvironmentVariable, value);
            Environment.SetEnvironmentVariable(AIPlayObjectShardingFeature.ShardCountEnvironmentVariable, "7");

            Assert.Equal(expected, AIPlayObjectShardingFeature.IsEnabled);
            Assert.Equal(expected ? 7 : 1, AIPlayObjectShardingFeature.ResolveShardCount());
        }
        finally
        {
            Environment.SetEnvironmentVariable(AIPlayObjectShardingFeature.EnvironmentVariable, previousFlag);
            Environment.SetEnvironmentVariable(AIPlayObjectShardingFeature.ShardCountEnvironmentVariable, previousCount);
        }
    }

    [Fact]
    public void RegistryPublishesOrderedReadOnlySnapshotsAndStableShardOwnership()
    {
        var registry = new AIPlayObjectRegistry(4);
        var first = new RobotPlayObject { m_sCharName = "First" };
        var second = new RobotPlayObject { m_sCharName = "Second" };
        var third = new RobotPlayObject { m_sCharName = "Third" };

        int firstOwner = registry.GetOwnerShardIndex(first);
        Assert.InRange(firstOwner, 0, 3);
        Assert.Equal(firstOwner, registry.GetOwnerShardIndex(first));
        Assert.True(registry.TryAdd(first));
        Assert.True(registry.TryAdd(second));
        Assert.True(registry.TryAdd(third));
        Assert.False(registry.TryAdd(second));

        IReadOnlyList<TPlayObject> beforeRemove = registry.Snapshot();
        Assert.Equal(new TPlayObject[] { first, second, third }, beforeRemove);
        Assert.Equal(3, registry.Count);
        Assert.True(registry.Contains(second));

        Assert.True(registry.TryRemove(second));
        Assert.False(registry.TryRemove(second));
        Assert.False(registry.Contains(second));
        Assert.Equal(new TPlayObject[] { first, third }, registry.Snapshot());
        Assert.Equal(new TPlayObject[] { first, second, third }, beforeRemove);
    }

    [Fact]
    public async Task RegistrySnapshotsRemainConsistentDuringConcurrentShardWrites()
    {
        var registry = new AIPlayObjectRegistry(8);
        RobotPlayObject[] robots = Enumerable.Range(0, 256)
            .Select(index => new RobotPlayObject { m_sCharName = "Robot-" + index })
            .ToArray();

        Parallel.ForEach(robots, robot => Assert.True(registry.TryAdd(robot)));
        Assert.Equal(robots.Length, registry.Count);
        Assert.Equal(robots.Length, registry.Snapshot().Count);

        var errors = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        Task reader = Task.Run(() =>
        {
            try
            {
                for (int iteration = 0; iteration < 500; iteration++)
                {
                    IReadOnlyList<TPlayObject> snapshot = registry.Snapshot();
                    Assert.Equal(snapshot.Count, snapshot.Distinct(ReferenceEqualityComparer.Instance).Count());
                }
            }
            catch (Exception ex)
            {
                errors.Enqueue(ex);
            }
        });

        Parallel.ForEach(robots.Where((_, index) => index % 2 == 0), robot => Assert.True(registry.TryRemove(robot)));
        await reader;

        Assert.Empty(errors);
        Assert.Equal(robots.Length / 2, registry.Count);
        Assert.Equal(robots.Length / 2, registry.Snapshot().Count);
    }

    [Fact]
    public void UserEngineQueriesUsePublishedSnapshotsWithoutExposingLegacyListLocks()
    {
        var engine = new UserEngine();
        try
        {
            var active = new RobotPlayObject { m_sCharName = "ActiveRobot" };
            var ghost = new RobotPlayObject { m_sCharName = "GhostRobot", m_boGhost = true };
            engine.AddAIPlayObjectForValidation(active);
            engine.AddAIPlayObjectForValidation(ghost);
            engine.AddAIPlayObjectForValidation(active);

            Assert.Equal(2, engine.AIPlayObjectCount);
            Assert.InRange(engine.AIPlayObjectShardCount, 1, 64);
            Assert.Equal(new[] { "ActiveRobot" }, engine.SnapshotActiveAICharacterNames());
            Assert.True(engine.HasActiveAIPlayObject(" activerobot "));
            Assert.False(engine.HasActiveAIPlayObject("GhostRobot"));
            Assert.Single(engine.SnapshotActiveAIPlayObjects());
        }
        finally
        {
            engine.Stop();
        }

        string source = File.ReadAllText(Path.Combine(FindRepositoryRoot(), "src", "GameSvr", "UsrSystem", "UsrEngn.cs"));
        Assert.DoesNotContain("m_AiPlayObjectList", source, StringComparison.Ordinal);
        Assert.DoesNotContain("_aiPlayObjectListLock", source, StringComparison.Ordinal);
        Assert.Contains("AIPlayObjectRegistry _aiPlayObjects", source, StringComparison.Ordinal);
        Assert.Contains("_aiPlayObjects.Snapshot()", source, StringComparison.Ordinal);
        Assert.Contains("_aiPlayObjects.TryAdd(", source, StringComparison.Ordinal);
        Assert.Contains("_aiPlayObjects.TryRemove(", source, StringComparison.Ordinal);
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