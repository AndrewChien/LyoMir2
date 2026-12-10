using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class BoundedCombatPipelineTests
{
    [Fact]
    public void DrainsHitDamageAndDeathInStableStageOrder()
    {
        var pipeline = new BoundedCombatPipeline(4, 4, 4);
        var consumer = new RecordingConsumer();
        EntityId target = new(7, 3);
        Assert.True(pipeline.TryEnqueue(Command(target, 1, CombatPipelineStage.Death)));
        Assert.True(pipeline.TryEnqueue(Command(target, 2, CombatPipelineStage.Damage)));
        Assert.True(pipeline.TryEnqueue(Command(target, 3, CombatPipelineStage.Hit)));
        Assert.True(pipeline.TryEnqueue(Command(target, 4, CombatPipelineStage.Damage)));

        CombatPipelineDrainResult result = pipeline.Drain(consumer, 8);

        Assert.Equal(1, result.Hits);
        Assert.Equal(2, result.Damages);
        Assert.Equal(1, result.Deaths);
        Assert.False(result.BudgetExhausted);
        Assert.Equal(new uint[] { 3, 2, 4, 1 }, consumer.Sequences);
    }

    [Fact]
    public void EveryStageHasIndependentHardCapacity()
    {
        var pipeline = new BoundedCombatPipeline(1, 1, 1);
        EntityId target = new(1, 1);
        Assert.True(pipeline.TryEnqueue(Command(target, 1, CombatPipelineStage.Hit)));
        Assert.False(pipeline.TryEnqueue(Command(target, 2, CombatPipelineStage.Hit)));
        Assert.True(pipeline.TryEnqueue(Command(target, 3, CombatPipelineStage.Damage)));
        Assert.False(pipeline.TryEnqueue(Command(target, 4, CombatPipelineStage.Damage)));
        Assert.True(pipeline.TryEnqueue(Command(target, 5, CombatPipelineStage.Death)));
        Assert.False(pipeline.TryEnqueue(Command(target, 6, CombatPipelineStage.Death)));
        Assert.Equal(3, pipeline.Metrics.Rejected);
    }

    [Fact]
    public void DrainBudgetLeavesCommandsForNextBoundary()
    {
        var pipeline = new BoundedCombatPipeline(2, 2, 2);
        var consumer = new RecordingConsumer();
        EntityId target = new(2, 9);
        Assert.True(pipeline.TryEnqueue(Command(target, 1, CombatPipelineStage.Hit)));
        Assert.True(pipeline.TryEnqueue(Command(target, 2, CombatPipelineStage.Damage)));
        Assert.True(pipeline.TryEnqueue(Command(target, 3, CombatPipelineStage.Death)));

        CombatPipelineDrainResult first = pipeline.Drain(consumer, 2);
        CombatPipelineDrainResult second = pipeline.Drain(consumer, 2);

        Assert.True(first.BudgetExhausted);
        Assert.Equal(2, first.Processed);
        Assert.False(second.BudgetExhausted);
        Assert.Equal(1, second.Processed);
        Assert.Equal(1, pipeline.Metrics.BudgetExhaustions);
    }

    [Fact]
    public void CommandsRetainGenerationAndPayloadAcrossWraparound()
    {
        var pipeline = new BoundedCombatPipeline(1, 1, 1);
        var consumer = new RecordingConsumer();
        var first = new CombatPipelineCommand(new EntityId(3, 5), new EntityId(4, 6), 10, CombatPipelineStage.Damage, 99, 11, 12, 13);
        Assert.True(pipeline.TryEnqueue(first));
        pipeline.Drain(consumer, 1);
        var second = first with { Target = new EntityId(3, 7), Sequence = 11, Value = 101 };
        Assert.True(pipeline.TryEnqueue(second));
        pipeline.Drain(consumer, 1);

        Assert.Equal(first, consumer.Commands[0]);
        Assert.Equal(second, consumer.Commands[1]);
    }

    [Fact]
    public void SteadyStateEnqueueAndDrainAllocatesNothingOnCurrentThread()
    {
        var pipeline = new BoundedCombatPipeline(8, 8, 8);
        var consumer = new CountingConsumer();
        EntityId target = new(5, 1);
        for (var i = 0; i < 32; i++)
        {
            Assert.True(pipeline.TryEnqueue(Command(target, (uint)i + 1, CombatPipelineStage.Damage)));
            pipeline.Drain(consumer, 8);
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1_000; i++)
        {
            if (!pipeline.TryEnqueue(Command(target, (uint)i + 100, CombatPipelineStage.Damage)))
                throw new InvalidOperationException();
            pipeline.Drain(consumer, 8);
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        Assert.Equal(0, allocated);
        Assert.Equal(1_032, consumer.Count);
    }

    private static CombatPipelineCommand Command(EntityId target, uint sequence, CombatPipelineStage stage) =>
        new(target, default, sequence, stage, (int)sequence, 0, 0, 0);

    private sealed class RecordingConsumer : ICombatPipelineConsumer
    {
        public List<uint> Sequences { get; } = new();
        public List<CombatPipelineCommand> Commands { get; } = new();

        public void ProcessHit(in CombatPipelineCommand command) => Record(command);
        public void ProcessDamage(in CombatPipelineCommand command) => Record(command);
        public void ProcessDeath(in CombatPipelineCommand command) => Record(command);

        private void Record(in CombatPipelineCommand command)
        {
            Sequences.Add(command.Sequence);
            Commands.Add(command);
        }
    }

    private sealed class CountingConsumer : ICombatPipelineConsumer
    {
        public int Count { get; private set; }
        public void ProcessHit(in CombatPipelineCommand command) => Count++;
        public void ProcessDamage(in CombatPipelineCommand command) => Count++;
        public void ProcessDeath(in CombatPipelineCommand command) => Count++;
    }
}
