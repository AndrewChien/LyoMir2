using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class MonsterAiFrequencySchedulerTests
{
    [Theory]
    [InlineData(MonsterAiFrequency.EveryTick, 20)]
    [InlineData(MonsterAiFrequency.HundredMilliseconds, 100)]
    [InlineData(MonsterAiFrequency.FiveHundredMilliseconds, 500)]
    [InlineData(MonsterAiFrequency.OneSecond, 1000)]
    public void FrequencyBoundariesDispatchOnlyWhenDue(MonsterAiFrequency frequency, int cadence)
    {
        var scheduler = new MonsterAiFrequencyScheduler(4);
        Assert.True(scheduler.TryRegister(1, 1000, frequency, cadence, out var handle));
        Assert.False(scheduler.TryDequeueDue(1000 + cadence - 1, out _));
        Assert.True(scheduler.TryDequeueDue(1000 + cadence, out var dispatch));
        Assert.Equal(handle, dispatch.Handle);
        Assert.Equal(frequency, dispatch.Frequency);
    }

    [Fact]
    public void EventDrivenEntrySleepsUntilWokenAndDuplicateWakeIsCoalesced()
    {
        var scheduler = new MonsterAiFrequencyScheduler(2);
        Assert.True(scheduler.TryRegister(7, 0, MonsterAiFrequency.EventDriven, 0, out var handle));
        Assert.False(scheduler.TryDequeueDue(10_000, out _));

        Assert.True(scheduler.Wake(handle, 10_000));
        Assert.True(scheduler.Wake(handle, 10_000));
        Assert.True(scheduler.TryDequeueDue(10_000, out var dispatch));
        Assert.Equal(handle, dispatch.Handle);
        Assert.False(scheduler.TryDequeueDue(10_000, out _));
        Assert.True(scheduler.Complete(handle, 10_000, MonsterAiFrequency.EventDriven, 0));
        Assert.False(scheduler.TryDequeueDue(20_000, out _));
    }

    [Fact]
    public void WakeDuringDispatchProducesExactlyOneFollowUpDispatch()
    {
        var scheduler = new MonsterAiFrequencyScheduler(2);
        Assert.True(scheduler.TryRegister(8, 0, MonsterAiFrequency.OneSecond, 1000, out var handle));
        Assert.True(scheduler.TryDequeueDue(1000, out _));
        Assert.True(scheduler.Wake(handle, 1000));
        Assert.True(scheduler.Wake(handle, 1000));
        Assert.True(scheduler.Complete(handle, 1000, MonsterAiFrequency.OneSecond, 1000));
        Assert.False(scheduler.TryDequeueDue(1000, out _));
        Assert.True(scheduler.TryDequeueDue(1001, out _));
        Assert.False(scheduler.TryDequeueDue(1001, out _));
    }

    [Fact]
    public void ClassificationCanMoveBetweenAllFrequencyBands()
    {
        var scheduler = new MonsterAiFrequencyScheduler(2);
        Assert.True(scheduler.TryRegister(9, 0, MonsterAiFrequency.OneSecond, 1000, out var handle));
        Assert.True(scheduler.Reschedule(handle, 0, MonsterAiFrequency.FiveHundredMilliseconds, 500));
        Assert.False(scheduler.TryDequeueDue(499, out _));
        Assert.True(scheduler.TryDequeueDue(500, out _));
        Assert.True(scheduler.Complete(handle, 500, MonsterAiFrequency.HundredMilliseconds, 100));
        Assert.True(scheduler.TryDequeueDue(600, out _));
        Assert.True(scheduler.Complete(handle, 600, MonsterAiFrequency.EveryTick, 20));
        Assert.True(scheduler.TryDequeueDue(620, out _));
        Assert.True(scheduler.Complete(handle, 620, MonsterAiFrequency.EventDriven, 0));
        Assert.False(scheduler.TryDequeueDue(50_000, out _));
    }

    [Fact]
    public void DueOrderIsStableByRegistrationSequence()
    {
        var scheduler = new MonsterAiFrequencyScheduler(4);
        Assert.True(scheduler.TryRegister(30, 0, MonsterAiFrequency.HundredMilliseconds, 100, out _));
        Assert.True(scheduler.TryRegister(10, 0, MonsterAiFrequency.HundredMilliseconds, 100, out _));
        Assert.True(scheduler.TryRegister(20, 0, MonsterAiFrequency.HundredMilliseconds, 100, out _));
        Assert.True(scheduler.TryDequeueDue(100, out var first));
        Assert.True(scheduler.TryDequeueDue(100, out var second));
        Assert.True(scheduler.TryDequeueDue(100, out var third));
        Assert.Equal(new[] { 30, 10, 20 }, new[] { first.Handle.ObjectId, second.Handle.ObjectId, third.Handle.ObjectId });
    }

    [Fact]
    public void TimeJumpDoesNotDuplicateOrLoseEntries()
    {
        var scheduler = new MonsterAiFrequencyScheduler(4);
        Assert.True(scheduler.TryRegister(1, 0, MonsterAiFrequency.HundredMilliseconds, 100, out var first));
        Assert.True(scheduler.TryRegister(2, 0, MonsterAiFrequency.FiveHundredMilliseconds, 500, out var second));
        Assert.True(scheduler.TryDequeueDue(10_000, out var dueFirst));
        Assert.True(scheduler.TryDequeueDue(10_000, out var dueSecond));
        Assert.Equal(first, dueFirst.Handle);
        Assert.Equal(second, dueSecond.Handle);
        Assert.False(scheduler.TryDequeueDue(10_000, out _));
    }

    [Fact]
    public void StaleGenerationCannotWakeReusedSlot()
    {
        var scheduler = new MonsterAiFrequencyScheduler(1);
        Assert.True(scheduler.TryRegister(11, 0, MonsterAiFrequency.EventDriven, 0, out var stale));
        Assert.True(scheduler.Unregister(stale));
        Assert.True(scheduler.TryRegister(12, 0, MonsterAiFrequency.EventDriven, 0, out var current));
        Assert.Equal(stale.Slot, current.Slot);
        Assert.NotEqual(stale.Generation, current.Generation);
        Assert.False(scheduler.Wake(stale, 1));
        Assert.True(scheduler.Wake(current, 1));
        Assert.True(scheduler.TryDequeueDue(1, out var dispatch));
        Assert.Equal(12, dispatch.Handle.ObjectId);
    }

    [Fact]
    public void CapacityIsHardBoundedAndReleasedOnUnregister()
    {
        var scheduler = new MonsterAiFrequencyScheduler(2);
        Assert.True(scheduler.TryRegister(1, 0, MonsterAiFrequency.OneSecond, 1000, out var first));
        Assert.True(scheduler.TryRegister(2, 0, MonsterAiFrequency.OneSecond, 1000, out _));
        Assert.False(scheduler.TryRegister(3, 0, MonsterAiFrequency.OneSecond, 1000, out _));
        Assert.Equal(2, scheduler.Count);
        Assert.True(scheduler.Unregister(first));
        Assert.True(scheduler.TryRegister(3, 0, MonsterAiFrequency.OneSecond, 1000, out _));
    }

    [Fact]
    public void DueBatchCanBeContinuedAcrossBoundedTicks()
    {
        var scheduler = new MonsterAiFrequencyScheduler(32);
        for (var id = 1; id <= 20; id++)
            Assert.True(scheduler.TryRegister(id, 0, MonsterAiFrequency.HundredMilliseconds, 100, out _));

        var processed = 0;
        for (var tick = 0; tick < 4; tick++)
        {
            var budget = 5;
            while (budget-- > 0 && scheduler.TryDequeueDue(100, out _)) processed++;
        }
        Assert.Equal(20, processed);
        Assert.False(scheduler.TryDequeueDue(100, out _));
    }

    [Fact]
    public void SteadyStateDispatchAndRescheduleDoesNotAllocate()
    {
        var scheduler = new MonsterAiFrequencyScheduler(256);
        var handles = new MonsterAiScheduleHandle[256];
        for (var index = 0; index < handles.Length; index++)
            Assert.True(scheduler.TryRegister(index + 1, 0, MonsterAiFrequency.EveryTick, 20, out handles[index]));

        for (var tick = 20; tick <= 200; tick += 20)
            DrainAndReschedule(scheduler, tick, handles.Length);

        var processed = 0;
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var tick = 220; tick <= 20_200; tick += 20)
            processed += DrainWithoutAssertions(scheduler, tick);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.Equal(handles.Length * 1000, processed);
        Assert.True(allocated <= 4096, $"steady-state allocation was {allocated} bytes");
    }

    private static void DrainAndReschedule(MonsterAiFrequencyScheduler scheduler, long now, int expected)
    {
        Assert.Equal(expected, DrainWithoutAssertions(scheduler, now));
    }

    private static int DrainWithoutAssertions(MonsterAiFrequencyScheduler scheduler, long now)
    {
        var count = 0;
        while (scheduler.TryDequeueDue(now, out var dispatch))
        {
            if (!scheduler.Complete(dispatch.Handle, now, MonsterAiFrequency.EveryTick, 20))
                throw new InvalidOperationException("Unable to reschedule dispatched monster.");
            count++;
        }
        return count;
    }
}
