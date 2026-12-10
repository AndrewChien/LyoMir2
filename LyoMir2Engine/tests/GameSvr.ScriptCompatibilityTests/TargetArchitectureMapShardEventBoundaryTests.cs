using System.Collections.Concurrent;

namespace GameSvr.ScriptCompatibilityTests;

[Collection(ScriptMainTickIsolationCollection.Name)]
public sealed class TargetArchitectureMapShardEventBoundaryTests
{
    [Fact]
    public void ConcurrentRegistrationsExecuteInReverseGlobalRegistrationOrder()
    {
        var executionOrder = new ConcurrentQueue<int>();
        var manager = new EventManager(512);
        int now = Environment.TickCount;

        Parallel.For(0, 256, index =>
        {
            Assert.True(manager.AddEvent(new ProbeEvent(index, now, executionOrder)));
        });

        int[] registrationOrder = manager.GetEventsSnapshot()
            .Cast<ProbeEvent>()
            .Select(item => item.Value)
            .ToArray();
        Assert.Equal(256, registrationOrder.Length);
        Assert.Equal(256, manager.PendingCount);

        Run(manager, now);

        Assert.Equal(registrationOrder.AsEnumerable().Reverse().ToArray(), executionOrder.ToArray());
        Assert.Equal(0, manager.PendingCount);
        Assert.Equal(0, manager.RejectedCount);
    }

    [Fact]
    public void FullRegistrationQueueRejectsAndClosesWithoutExceedingCapacity()
    {
        var manager = new EventManager(2);
        int now = Environment.TickCount;
        var acceptedA = new ProbeEvent(1, now, new ConcurrentQueue<int>());
        var acceptedB = new ProbeEvent(2, now, new ConcurrentQueue<int>());
        var rejected = new ProbeEvent(3, now, new ConcurrentQueue<int>());

        Assert.True(manager.AddEvent(acceptedA));
        Assert.True(manager.AddEvent(acceptedB));
        Assert.False(manager.AddEvent(rejected));

        Assert.Equal(manager.PendingCapacity, manager.PendingCount);
        Assert.Equal(2, manager.GetEventsSnapshot().Count);
        Assert.DoesNotContain(rejected, manager.GetEventsSnapshot());
        Assert.True(rejected.m_boClosed);
        Assert.Equal(1, manager.RejectedCount);
    }

    [Fact]
    public void ClosedEventIsRemovedWithoutWaitingForItsNextRunInterval()
    {
        var manager = new EventManager(4);
        int now = Environment.TickCount;
        var closed = new ProbeEvent(1, now, new ConcurrentQueue<int>())
        {
            m_dwRunTick = int.MaxValue,
            m_boClosed = true
        };
        Assert.True(manager.AddEvent(closed));

        Run(manager, now);

        Assert.Empty(manager.GetEventsSnapshot());
    }

    private static void Run(EventManager manager, int now)
    {
        var config = new GameSvrConfig { nMonGenRate = 10 };
        WorldTickSnapshot snapshot = WorldTickSnapshot.Create(1, now, DateTime.UtcNow, config);
        using WorldTickSnapshotContext.Scope scope = WorldTickSnapshotContext.Enter(snapshot);
        manager.Run();
    }

    private sealed class ProbeEvent : Event
    {
        private readonly ConcurrentQueue<int> _executionOrder;

        public ProbeEvent(int value, int now, ConcurrentQueue<int> executionOrder)
            : base(null, 0, 0, 0, int.MaxValue, false)
        {
            Value = value;
            _executionOrder = executionOrder;
            m_dwRunStart = unchecked(now - 1);
            m_dwRunTick = 0;
        }

        public int Value { get; }

        public override void Run()
        {
            _executionOrder.Enqueue(Value);
        }
    }
}
