using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class EntityRegistryTests
{
    [Fact]
    public void DefaultHandleIsInvalid()
    {
        Assert.False(EntityId.Invalid.IsValid);
        Assert.Equal(0UL, EntityId.Invalid.Packed);
    }

    [Fact]
    public void DestroyedHandleCannotAddressReusedSlot()
    {
        var registry = new EntityRegistry(1);
        var first = registry.Create();

        Assert.True(registry.Destroy(first));
        var replacement = registry.Create();

        Assert.Equal(first.Index, replacement.Index);
        Assert.NotEqual(first.Generation, replacement.Generation);
        Assert.False(registry.IsAlive(first));
        Assert.True(registry.IsAlive(replacement));
        Assert.Throws<InvalidOperationException>(() => registry.ValidateAlive(first));
    }

    [Fact]
    public void DoubleDestroyIsRejectedWithoutCorruptingCounts()
    {
        var registry = new EntityRegistry();
        var entity = registry.Create();

        Assert.True(registry.Destroy(entity));
        Assert.False(registry.Destroy(entity));
        Assert.Equal(0, registry.AliveCount);
    }

    [Fact]
    public void CapacityGrowthPreservesExistingGenerations()
    {
        var registry = new EntityRegistry(1);
        var entities = Enumerable.Range(0, 100).Select(_ => registry.Create()).ToArray();

        Assert.Equal(100, registry.AliveCount);
        Assert.True(registry.Capacity >= 100);
        Assert.All(entities, entity => Assert.True(registry.IsAlive(entity)));
        Assert.Equal(entities.Length, entities.Select(entity => entity.Packed).Distinct().Count());
    }
}