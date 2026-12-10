using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameSvr.Simulation;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase3ShardMessageBusBenchmarks
{
    private const int MessagesPerInvoke = 64;
    private readonly EntityId _entity = new(17, 3);
    private readonly ShardMessageBus<Payload> _bus = new(1, 1, 128);
    private readonly Func<EntityId, bool> _isCurrent;
    private readonly ShardMessageHandler<Payload> _handler;
    private long _targetTick;
    private int _checksum;

    public Phase3ShardMessageBusBenchmarks()
    {
        _isCurrent = entity => entity == _entity;
        _handler = Handle;
    }

    [GlobalSetup]
    public void Setup()
    {
        _bus.TryRegisterTarget("target");
        _bus.TryRegisterRoute("source", "target");
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = MessagesPerInvoke)]
    public int LegacyConstructMetadataOnly()
    {
        int checksum = 0;
        for (int index = 0; index < MessagesPerInvoke; index++)
        {
            var header = new ShardMessageHeader(
                ShardMessageKind.Command,
                "source",
                "target",
                42,
                _entity,
                index + 1);
            checksum += header.TargetEntity.Index;
        }
        return checksum;
    }

    [Benchmark(OperationsPerInvoke = MessagesPerInvoke)]
    public int PublishAndDrainBoundedRoute()
    {
        long tick = ++_targetTick;
        for (int index = 0; index < MessagesPerInvoke; index++)
        {
            if (!_bus.TryPublish(
                    ShardMessageKind.Command,
                    "source",
                    "target",
                    tick,
                    _entity,
                    new Payload(index),
                    out _))
            {
                throw new InvalidOperationException("基准消息队列意外拒绝。");
            }
        }
        ShardMessageDrainResult result = _bus.DrainTarget(
            "target",
            tick,
            MessagesPerInvoke,
            _isCurrent,
            _handler);
        return result.Delivered + _checksum;
    }

    private void Handle(in ShardMessage<Payload> message)
    {
        _checksum = message.Payload.Value;
    }

    private readonly record struct Payload(int Value);
}