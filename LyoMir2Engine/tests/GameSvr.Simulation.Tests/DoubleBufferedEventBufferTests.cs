using GameSvr.Simulation;

namespace GameSvr.Simulation.Tests;

public sealed class DoubleBufferedEventBufferTests
{
    [Fact]
    public void SwapSeparatesProducerAndConsumerPhasesWithoutGrowing()
    {
        var buffer = new DoubleBufferedEventBuffer<DamageEvent>(2);

        Assert.True(buffer.TryWrite(new DamageEvent(1, 2, 10)));
        Assert.True(buffer.TryWrite(new DamageEvent(2, 3, 20)));
        Assert.False(buffer.TryWrite(new DamageEvent(3, 4, 30)));

        ReadOnlySpan<DamageEvent> events = buffer.SwapAndRead();
        Assert.Equal(2, events.Length);
        Assert.Equal(0, buffer.PendingCount);
        Assert.Equal(1, buffer.RejectedCount);
        Assert.True(buffer.TryWrite(new DamageEvent(4, 5, 40)));
        Assert.Equal(2, events[0].Target);

        buffer.CompleteRead();
        Assert.Equal(0, buffer.ReadCount);
        Assert.Single(buffer.SwapAndRead().ToArray());
    }

    private readonly record struct DamageEvent(int Source, int Target, int Amount);
}
