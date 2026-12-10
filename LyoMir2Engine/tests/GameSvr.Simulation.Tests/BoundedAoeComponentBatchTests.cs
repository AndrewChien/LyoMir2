using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class BoundedAoeComponentBatchTests
{
    [Fact]
    public void StoresHotComponentsInContiguousFixedCapacityArrays()
    {
        var batch = new BoundedAoeComponentBatch(2);
        Assert.True(batch.TryAdd(Create(1, 10, 4, 5, 80, 100, 3, 7, 4, 0)));
        Assert.True(batch.TryAdd(Create(2, 11, 6, 7, 60, 90, 5, 9, 5, 1)));
        Assert.False(batch.TryAdd(Create(3, 12, 8, 9, 40, 80, 7, 11, 6, 0)));

        Assert.Equal(new[] { 4, 6 }, batch.X.ToArray());
        Assert.Equal(new[] { 80, 60 }, batch.CurrentHealth.ToArray());
        Assert.Equal(new[] { 3, 5 }, batch.PhysicalDefense.ToArray());
        Assert.Equal(new byte[] { 4, 5 }, batch.Race.ToArray());
    }

    [Fact]
    public void ComputesUniformAndUndeadScaledPowerByContiguousLifeArray()
    {
        var batch = new BoundedAoeComponentBatch(3);
        Assert.True(batch.TryAdd(Create(1, 10, 0, 0, 10, 10, 0, 0, 1, 0)));
        Assert.True(batch.TryAdd(Create(2, 11, 1, 0, 10, 10, 0, 0, 1, 3)));
        Assert.True(batch.TryAdd(Create(3, 12, 2, 0, 10, 10, 0, 0, 1, 0)));

        batch.PrepareUniformPower(50);
        Assert.Equal(new[] { 50, 50, 50 }, batch.ComputedPower.ToArray());
        batch.PrepareUndeadScaledPower(50, undeadLifeAttribute: 3, livingDivisor: 10);
        Assert.Equal(new[] { 5, 50, 5 }, batch.ComputedPower.ToArray());
    }

    [Fact]
    public void ClearReusesStorageWithoutSteadyStateAllocation()
    {
        var batch = new BoundedAoeComponentBatch(8);
        AoeComponentSnapshot snapshot = Create(1, 10, 1, 2, 3, 4, 5, 6, 7, 8);
        for (int i = 0; i < 16; i++)
        {
            Assert.True(batch.TryAdd(snapshot));
            batch.PrepareUniformPower(i);
            batch.Clear();
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            if (!batch.TryAdd(snapshot)) throw new InvalidOperationException();
            batch.PrepareUndeadScaledPower(100, 8, 10);
            batch.Clear();
        }
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static AoeComponentSnapshot Create(
        int index,
        int externalId,
        int x,
        int y,
        int health,
        int maximumHealth,
        int physicalDefense,
        int magicDefense,
        byte race,
        byte lifeAttribute) =>
        new(
            new EntityId(index, 1),
            externalId,
            x,
            y,
            health,
            maximumHealth,
            physicalDefense,
            magicDefense,
            race,
            lifeAttribute,
            AoeComponentFlags.None);
}
