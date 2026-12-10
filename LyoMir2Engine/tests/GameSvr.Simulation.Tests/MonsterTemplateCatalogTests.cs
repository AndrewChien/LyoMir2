using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterTemplateCatalogTests
{
    [Fact]
    public void CatalogFreezesStartupInputAndReturnsSharedColdRecord()
    {
        var source = new List<MonsterTemplate> { CreateTemplate(10, "稻草人") };
        var catalog = new MonsterTemplateCatalog(source);
        source.Clear();

        MonsterTemplate first = catalog.GetRequired(10);
        Assert.True(catalog.TryGet(10, out MonsterTemplate second));
        Assert.Same(first, second);
        Assert.Equal("稻草人", first.Name);
        Assert.Equal(1, catalog.Count);
    }

    [Fact]
    public void EntitiesKeepOnlyTemplateIdAndResolveOneSharedTemplate()
    {
        MonsterTemplate template = CreateTemplate(10, "半兽人");
        var catalog = new MonsterTemplateCatalog(new[] { template });
        using var world = new DefaultEcsMonsterWorld(
            maxEntities: 64,
            structuralCapacity: 128,
            templates: catalog);

        for (var id = 1; id <= 64; id++)
        {
            Assert.True(world.StructuralChanges.TrySpawn(CreateSpawn(id, template.Id)));
        }

        Assert.Equal(new StructuralPlaybackResult(64, 0), world.ApplyStructuralChanges());
        for (var id = 1; id <= 64; id++)
        {
            Assert.True(world.TryGetEntity(id, out EntityId entity));
            Assert.True(world.TryGetTemplate(entity, out MonsterTemplate resolved));
            Assert.Same(template, resolved);
        }
    }

    [Fact]
    public void UnknownTemplateIsRejectedAtStructuralBoundary()
    {
        var catalog = new MonsterTemplateCatalog(new[] { CreateTemplate(10, "沃玛") });
        using var world = new DefaultEcsMonsterWorld(templates: catalog);

        Assert.True(world.StructuralChanges.TrySpawn(CreateSpawn(1, templateId: 99)));
        Assert.Equal(new StructuralPlaybackResult(0, 1), world.ApplyStructuralChanges());
        Assert.Equal(0, world.AliveCount);
    }

    private static MonsterTemplate CreateTemplate(int id, string name) => new(
        id,
        name,
        Level: 10,
        BaseAttack: 30,
        BaseDefense: 20,
        ThinkIntervalMilliseconds: 100,
        MoveIntervalMilliseconds: 200,
        AttackIntervalMilliseconds: 500,
        ViewRange: 12,
        HomeRange: 20);

    private static MonsterSpawn CreateSpawn(int externalObjectId, int templateId) => new(
        externalObjectId,
        templateId,
        new TransformComponent { MapId = 1, X = externalObjectId, Y = 20 },
        default,
        new HealthComponent { Current = 100, Maximum = 100 },
        default,
        default,
        default,
        default,
        default,
        default);
}
