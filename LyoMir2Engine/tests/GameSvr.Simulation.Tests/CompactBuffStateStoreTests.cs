using System.Runtime.CompilerServices;

namespace GameSvr.Simulation.Tests;

public sealed class CompactBuffStateStoreTests
{
    [Fact]
    public void CommitHydrateAndRemovePreserveGenerationSafeState()
    {
        var store = new CompactBuffStateStore(1);
        var owner = new EntityId(0, 1);
        ushort[] statusTimes = Enumerable.Range(1, CompactBuffStateStore.StatusKindCount)
            .Select(value => (ushort)value).ToArray();
        int[] statusTicks = Enumerable.Range(100, CompactBuffStateStore.StatusKindCount).ToArray();
        ushort[] abilityValues = Enumerable.Range(20, CompactBuffStateStore.AbilityKindCount)
            .Select(value => (ushort)value).ToArray();
        int[] abilityTicks = Enumerable.Range(200, CompactBuffStateStore.AbilityKindCount).ToArray();

        Assert.True(store.TryCommit(
            owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, 300, 9));
        Assert.Equal(1, store.AliveCount);
        ulong hash = store.ComputeStateHash();
        var hydratedStatusTimes = new ushort[CompactBuffStateStore.StatusKindCount];
        var hydratedStatusTicks = new int[CompactBuffStateStore.StatusKindCount];
        var hydratedAbilityValues = new ushort[CompactBuffStateStore.AbilityKindCount];
        var hydratedAbilityTicks = new int[CompactBuffStateStore.AbilityKindCount];

        Assert.True(store.TryHydrate(
            owner, 77,
            hydratedStatusTimes, hydratedStatusTicks, hydratedAbilityValues, hydratedAbilityTicks,
            out int poisoningTick, out byte point));
        Assert.Equal(statusTimes, hydratedStatusTimes);
        Assert.Equal(statusTicks, hydratedStatusTicks);
        Assert.Equal(abilityValues, hydratedAbilityValues);
        Assert.Equal(abilityTicks, hydratedAbilityTicks);
        Assert.Equal(300, poisoningTick);
        Assert.Equal(9, point);
        Assert.Equal(hash, store.ComputeStateHash());

        Assert.False(store.TryHydrate(
            owner with { Generation = 2 }, 77,
            hydratedStatusTimes, hydratedStatusTicks, hydratedAbilityValues, hydratedAbilityTicks,
            out _, out _));
        Assert.False(store.TryHydrate(
            owner, 78,
            hydratedStatusTimes, hydratedStatusTicks, hydratedAbilityValues, hydratedAbilityTicks,
            out _, out _));
        Assert.True(store.TryRemove(owner, 77));
        Assert.Equal(0, store.AliveCount);
        Assert.False(store.TryHydrate(
            owner, 77,
            hydratedStatusTimes, hydratedStatusTicks, hydratedAbilityValues, hydratedAbilityTicks,
            out _, out _));
    }

    [Fact]
    public void SteadyCommitAndHydrateAllocateZeroBytes()
    {
        var store = new CompactBuffStateStore(1);
        var owner = new EntityId(0, 1);
        Span<ushort> statusTimes = stackalloc ushort[CompactBuffStateStore.StatusKindCount];
        Span<int> statusTicks = stackalloc int[CompactBuffStateStore.StatusKindCount];
        Span<ushort> abilityValues = stackalloc ushort[CompactBuffStateStore.AbilityKindCount];
        Span<int> abilityTicks = stackalloc int[CompactBuffStateStore.AbilityKindCount];
        statusTimes[1] = 10;
        abilityValues[2] = 7;
        Assert.True(store.TryCommit(owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, 5, 3));
        for (var index = 0; index < 64; index++)
        {
            Assert.True(store.TryHydrate(
                owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, out _, out _));
            Assert.True(store.TryCommit(owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, 5, 3));
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var index = 0; index < 10_000; index++)
        {
            if (!store.TryHydrate(owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, out _, out _) ||
                !store.TryCommit(owner, 77, statusTimes, statusTicks, abilityValues, abilityTicks, 5, 3))
            {
                throw new InvalidOperationException();
            }
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.False(RuntimeHelpers.IsReferenceOrContainsReferences<EntityId>());
    }
}
