using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterEcsShadowRunnerTests
{
    [Fact]
    public void OptionsDefaultToDisabledAndAcceptShadowConfiguration()
    {
        var empty = new Dictionary<string, string?>();
        MonsterEcsRolloutOptions defaults = MonsterEcsRolloutOptions.FromEnvironment(empty.GetValueOrDefault);
        Assert.Equal(MonsterEcsRolloutMode.Disabled, defaults.Mode);
        Assert.Equal(100_000, defaults.MaxEntities);
        Assert.Equal(65_536, defaults.StructuralCapacity);

        var values = new Dictionary<string, string?>
        {
            [MonsterEcsRolloutOptions.ModeEnvironmentVariable] = "shadow",
            [MonsterEcsRolloutOptions.MaxEntitiesEnvironmentVariable] = "2048",
            [MonsterEcsRolloutOptions.StructuralCapacityEnvironmentVariable] = "512"
        };
        MonsterEcsRolloutOptions configured = MonsterEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault);
        Assert.Equal(MonsterEcsRolloutMode.Shadow, configured.Mode);
        Assert.Equal(2048, configured.MaxEntities);
        Assert.Equal(512, configured.StructuralCapacity);

        values[MonsterEcsRolloutOptions.ModeEnvironmentVariable] = "authority";
        Assert.Equal(MonsterEcsRolloutMode.Authority,
            MonsterEcsRolloutOptions.FromEnvironment(values.GetValueOrDefault).Mode);
    }

    [Fact]
    public void ShadowMatchesLegacyAcrossSpawnUpdateAndDestroyWithoutWritingBack()
    {
        var catalog = new MonsterTemplateCatalog(new[] { Template(1, "稻草人"), Template(2, "半兽人") });
        using var runner = new MonsterEcsShadowRunner(new DefaultEcsMonsterWorld(32, 32, catalog));
        LegacyMonsterProjection first = Projection(101, 1, 10, 102);
        LegacyMonsterProjection second = Projection(102, 2, 20, 101);

        runner.BeginTick(); runner.Observe(first); runner.Observe(second);
        MonsterEcsShadowTickResult initial = runner.CompleteTick();
        Assert.True(initial.Matched);
        Assert.Equal(2, initial.Spawned);

        first = first with { X = 11, CurrentHealth = 77 };
        runner.BeginTick(); runner.Observe(first);
        MonsterEcsShadowTickResult updated = runner.CompleteTick();
        Assert.True(updated.Matched);
        Assert.Equal(1, updated.Destroyed);
        Assert.Equal(11, first.X);
        Assert.Equal(77, first.CurrentHealth);
        Assert.Equal(new MonsterEcsShadowMetrics(2, 2, 0, 2, 1, 3, 0, updated.LegacyHash, updated.EcsHash), runner.Metrics);
    }

    [Fact]
    public void UnknownTemplateAndDuplicateAreReportedAsDivergence()
    {
        var catalog = new MonsterTemplateCatalog(new[] { Template(1, "稻草人") });
        using var runner = new MonsterEcsShadowRunner(new DefaultEcsMonsterWorld(8, 8, catalog));
        LegacyMonsterProjection projection = Projection(101, 99, 10);
        runner.BeginTick();
        Assert.True(runner.Observe(projection));
        Assert.False(runner.Observe(projection));
        MonsterEcsShadowTickResult result = runner.CompleteTick();
        Assert.False(result.Matched);
        Assert.True(result.Rejected >= 2);
        Assert.NotEqual(result.LegacyHash, result.EcsHash);
        Assert.Equal(1, runner.Metrics.DivergedTicks);
    }

    private static MonsterTemplate Template(int id, string name) => new(id, name, 1, 10, 5, 500, 250, 1000, 12, 20);

    private static LegacyMonsterProjection Projection(int id, int templateId, int x, int target = 0) => new(
        id, templateId, 1, x, 20, 2, x + 1, 20, 250, 100, 100, 100, 10, 5, 4, 3, 2,
        target, 200, 500, 300, 0, 1, 10, 20, 20, 0);
}