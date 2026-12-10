using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class BoundedCombatDomainEventBufferTests
{
    [Fact]
    public void DeathEventUsesFixedConsumerOrder()
    {
        var buffer = new BoundedCombatDomainEventBuffer(2);
        var consumer = new RecordingConsumer();
        Assert.True(buffer.TryEnqueue(Event(1)));

        CombatDomainEventDrainResult result = buffer.Drain(consumer, 1);

        Assert.Equal(1, result.Processed);
        Assert.False(result.BudgetExhausted);
        Assert.Equal(Enum.GetValues<CombatDomainEventStage>(), consumer.Stages);
        Assert.Equal(new[] { "begin:1", "end:1:True" }, consumer.Boundaries);
    }

    [Fact]
    public void EventsAreFifoAndCapacityIncludesActiveReentrantEvent()
    {
        var buffer = new BoundedCombatDomainEventBuffer(2);
        var consumer = new RecordingConsumer(buffer);
        Assert.True(buffer.TryEnqueue(Event(1)));
        Assert.True(buffer.TryEnqueue(Event(2)));

        CombatDomainEventDrainResult result = buffer.Drain(consumer, 2);

        Assert.Equal(2, result.Processed);
        Assert.Equal(new uint[] { 1, 2 }, consumer.Sequences);
        Assert.False(consumer.ReentrantAccepted);
        Assert.Equal(0, buffer.ReservedCount);
        Assert.Equal(1, buffer.Metrics.CapacityRejected);
    }

    [Fact]
    public void ConsumerRejectionDoesNotRunAnyStage()
    {
        var buffer = new BoundedCombatDomainEventBuffer(1);
        var consumer = new RecordingConsumer { RejectBegin = true };
        Assert.True(buffer.TryEnqueue(Event(7)));

        CombatDomainEventDrainResult result = buffer.Drain(consumer, 1);

        Assert.Equal(0, result.Processed);
        Assert.Equal(1, result.Rejected);
        Assert.Empty(consumer.Stages);
        Assert.Empty(consumer.Boundaries);
        Assert.Equal(1, buffer.Metrics.ConsumerRejected);
    }

    [Fact]
    public void StageAbortStopsLaterConsumersWithoutSplittingBudgetUnit()
    {
        var buffer = new BoundedCombatDomainEventBuffer(1);
        var consumer = new RecordingConsumer { AbortAt = CombatDomainEventStage.Drop };
        Assert.True(buffer.TryEnqueue(Event(3)));

        CombatDomainEventDrainResult result = buffer.Drain(consumer, 1);

        Assert.Equal(1, result.Processed);
        Assert.Equal(CombatDomainEventStage.Drop, consumer.Stages[^1]);
        Assert.DoesNotContain(CombatDomainEventStage.WorldAndNetwork, consumer.Stages);
        Assert.Equal("end:3:False", consumer.Boundaries[^1]);
        Assert.Equal(1, buffer.Metrics.StageAborted);
    }

    [Fact]
    public void BudgetExhaustionLeavesWholeEventsPending()
    {
        var buffer = new BoundedCombatDomainEventBuffer(3);
        var consumer = new RecordingConsumer();
        Assert.True(buffer.TryEnqueue(Event(1)));
        Assert.True(buffer.TryEnqueue(Event(2)));

        CombatDomainEventDrainResult first = buffer.Drain(consumer, 1);
        Assert.True(first.BudgetExhausted);
        Assert.Equal(1, buffer.PendingCount);

        CombatDomainEventDrainResult second = buffer.Drain(consumer, 1);
        Assert.False(second.BudgetExhausted);
        Assert.Equal(0, buffer.PendingCount);
        Assert.Equal(1, buffer.Metrics.BudgetExhaustions);
    }

    [Fact]
    public void SteadyStateEnqueueAndDrainAllocateNothing()
    {
        var buffer = new BoundedCombatDomainEventBuffer(4);
        var consumer = new NoopConsumer();
        for (int i = 0; i < 32; i++)
        {
            Assert.True(buffer.TryEnqueue(Event((uint)i + 1)));
            buffer.Drain(consumer, 1);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 1_000; i++)
        {
            if (!buffer.TryEnqueue(Event((uint)i + 100))) throw new InvalidOperationException();
            buffer.Drain(consumer, 1);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
    }

    private static CombatDomainEvent Event(uint sequence) => new(
        new EntityId(1, 1),
        new EntityId(2, 1),
        sequence,
        CombatDomainEventKind.Death,
        0,
        0,
        0);

    private sealed class NoopConsumer : ICombatDomainEventConsumer
    {
        public bool TryBegin(in CombatDomainEvent combatEvent) => true;
        public bool ProcessStage(in CombatDomainEvent combatEvent, CombatDomainEventStage stage) => true;
        public void End(in CombatDomainEvent combatEvent, bool completed) { }
    }

    private sealed class RecordingConsumer : ICombatDomainEventConsumer
    {
        private readonly BoundedCombatDomainEventBuffer? _buffer;

        public RecordingConsumer(BoundedCombatDomainEventBuffer? buffer = null) => _buffer = buffer;

        public bool RejectBegin { get; init; }
        public CombatDomainEventStage? AbortAt { get; init; }
        public bool ReentrantAccepted { get; private set; }
        public List<CombatDomainEventStage> Stages { get; } = new();
        public List<string> Boundaries { get; } = new();
        public List<uint> Sequences { get; } = new();

        public bool TryBegin(in CombatDomainEvent combatEvent)
        {
            if (RejectBegin) return false;
            Boundaries.Add($"begin:{combatEvent.Sequence}");
            Sequences.Add(combatEvent.Sequence);
            if (_buffer != null && combatEvent.Sequence == 1)
            {
                ReentrantAccepted = _buffer.TryEnqueue(Event(99));
            }
            return true;
        }

        public bool ProcessStage(in CombatDomainEvent combatEvent, CombatDomainEventStage stage)
        {
            Stages.Add(stage);
            return stage != AbortAt;
        }

        public void End(in CombatDomainEvent combatEvent, bool completed) =>
            Boundaries.Add($"end:{combatEvent.Sequence}:{completed}");
    }
}