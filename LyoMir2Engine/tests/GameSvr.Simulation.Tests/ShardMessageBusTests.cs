using System.Collections.Concurrent;
using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class ShardMessageBusTests
{
    private readonly record struct Payload(int Code, int Value);

    [Fact]
    public void CommandsAndEventsCarryTickTargetGenerationAndPerRouteSequence()
    {
        var bus = CreateBus(capacity: 8);
        Assert.True(bus.TryRegisterTarget("target"));
        Assert.True(bus.TryRegisterRoute("source", "target"));
        var entity = new EntityId(17, 3);

        Assert.True(bus.TryPublish(ShardMessageKind.Command, "source", "target", 41, entity, new Payload(1, 10), out long first));
        Assert.True(bus.TryPublish(ShardMessageKind.Event, "source", "target", 42, entity, new Payload(2, 20), out long second));

        Assert.Equal(1, first);
        Assert.Equal(2, second);
        var received = new List<ShardMessage<Payload>>();
        ShardMessageDrainResult result = bus.DrainTarget(
            "target",
            42,
            8,
            candidate => candidate == entity,
            (in ShardMessage<Payload> message) => received.Add(message));

        Assert.Equal(2, result.Delivered);
        Assert.Equal(0, result.Stale);
        Assert.Equal(0, result.Remaining);
        Assert.Equal(new[] { 1L, 2L }, received.Select(item => item.Header.Sequence));
        Assert.Equal(new[] { ShardMessageKind.Command, ShardMessageKind.Event }, received.Select(item => item.Header.Kind));
        Assert.All(received, message =>
        {
            Assert.Equal("source", message.Header.SourceShard);
            Assert.Equal("target", message.Header.TargetShard);
            Assert.Equal(entity.Index, message.Header.TargetEntity.Index);
            Assert.Equal(entity.Generation, message.Header.TargetEntity.Generation);
            Assert.True(message.Header.IsValid);
        });
    }

    [Fact]
    public void StaleGenerationIsRejectedAndFutureTickRemainsDeferred()
    {
        var bus = CreateBus(capacity: 4);
        bus.TryRegisterTarget("target");
        bus.TryRegisterRoute("source", "target");
        var stale = new EntityId(5, 1);
        var future = new EntityId(5, 2);
        bus.TryPublish(ShardMessageKind.Command, "source", "target", 10, stale, new Payload(1, 1), out _);
        bus.TryPublish(ShardMessageKind.Event, "source", "target", 12, future, new Payload(2, 2), out _);
        int delivered = 0;

        ShardMessageDrainResult first = bus.DrainTarget(
            "target",
            10,
            4,
            candidate => candidate == future,
            (in ShardMessage<Payload> _) => delivered++);

        Assert.Equal(0, delivered);
        Assert.Equal(1, first.Stale);
        Assert.Equal(1, first.Deferred);
        Assert.Equal(1, first.Remaining);

        ShardMessageDrainResult second = bus.DrainTarget(
            "target",
            12,
            4,
            candidate => candidate == future,
            (in ShardMessage<Payload> _) => delivered++);
        Assert.Equal(1, delivered);
        Assert.Equal(1, second.Delivered);
        Assert.Equal(0, second.Remaining);
    }

    [Fact]
    public void CapacityAndRouteRegistrationAreHardBounded()
    {
        var bus = new ShardMessageBus<Payload>(1, 1, 2);
        Assert.True(bus.TryRegisterTarget("target"));
        Assert.False(bus.TryRegisterTarget("overflow-target"));
        Assert.True(bus.TryRegisterRoute("source", "target"));
        Assert.False(bus.TryRegisterRoute("overflow-source", "target"));
        var entity = new EntityId(1, 1);

        Assert.True(bus.TryPublish(ShardMessageKind.Command, "source", "target", 1, entity, new Payload(1, 1), out long first));
        Assert.True(bus.TryPublish(ShardMessageKind.Command, "source", "target", 1, entity, new Payload(1, 2), out long second));
        Assert.False(bus.TryPublish(ShardMessageKind.Command, "source", "target", 1, entity, new Payload(1, 3), out long rejected));

        Assert.Equal(1, first);
        Assert.Equal(2, second);
        Assert.Equal(0, rejected);
        ShardMessageBusMetrics metrics = bus.Metrics;
        Assert.Equal(1, metrics.RegisteredTargets);
        Assert.Equal(1, metrics.RegisteredRoutes);
        Assert.Equal(2, metrics.Pending);
        Assert.Equal(2, metrics.Capacity);
        Assert.Equal(2, metrics.Published);
        Assert.Equal(1, metrics.Rejected);
    }

    [Fact]
    public async Task ConcurrentProducersPreserveUniqueMonotonicRouteSequence()
    {
        const int producerCount = 8;
        const int messagesPerProducer = 50;
        var bus = CreateBus(capacity: producerCount * messagesPerProducer);
        bus.TryRegisterTarget("target");
        bus.TryRegisterRoute("source", "target");
        var entity = new EntityId(9, 7);

        Task[] producers = Enumerable.Range(0, producerCount)
            .Select(producer => Task.Run(() =>
            {
                for (int index = 0; index < messagesPerProducer; index++)
                {
                    Assert.True(bus.TryPublish(
                        ShardMessageKind.Command,
                        "source",
                        "target",
                        77,
                        entity,
                        new Payload(producer, index),
                        out _));
                }
            }))
            .ToArray();
        await Task.WhenAll(producers);

        var sequences = new List<long>(producerCount * messagesPerProducer);
        ShardMessageDrainResult result = bus.DrainTarget(
            "target",
            77,
            producerCount * messagesPerProducer,
            candidate => candidate == entity,
            (in ShardMessage<Payload> message) => sequences.Add(message.Header.Sequence));

        Assert.Equal(producerCount * messagesPerProducer, result.Delivered);
        Assert.Equal(Enumerable.Range(1, producerCount * messagesPerProducer).Select(value => (long)value), sequences);
    }

    [Fact]
    public async Task TargetAllowsOnlyOneLogicalConsumerAtATime()
    {
        var bus = CreateBus(capacity: 2);
        bus.TryRegisterTarget("target");
        bus.TryRegisterRoute("source", "target");
        var entity = new EntityId(2, 1);
        bus.TryPublish(ShardMessageKind.Command, "source", "target", 1, entity, new Payload(1, 1), out _);
        using var entered = new ManualResetEventSlim(false);
        using var release = new ManualResetEventSlim(false);

        Task owner = Task.Run(() => bus.DrainTarget(
            "target",
            1,
            1,
            candidate => candidate == entity,
            (in ShardMessage<Payload> _) =>
            {
                entered.Set();
                Assert.True(release.Wait(TimeSpan.FromSeconds(5)));
            }));
        Assert.True(entered.Wait(TimeSpan.FromSeconds(2)));
        Assert.Throws<InvalidOperationException>(() => bus.DrainTarget(
            "target",
            1,
            1,
            candidate => candidate == entity,
            (in ShardMessage<Payload> _) => { }));
        release.Set();
        await owner;
    }

    private static ShardMessageBus<Payload> CreateBus(int capacity) => new(4, 4, capacity);
}