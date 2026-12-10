using System.Collections.Concurrent;
using SystemModule.Common;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class BoundedSerialExecutorTests
{
    [Fact]
    public async Task ExecutePreservesFifoAndNeverRunsOperationsConcurrently()
    {
        var executor = new BoundedSerialExecutor(capacity: 4);
        using var firstEntered = new ManualResetEventSlim(false);
        using var releaseFirst = new ManualResetEventSlim(false);
        var order = new ConcurrentQueue<int>();
        var active = 0;
        var maxActive = 0;

        void Run(int value, Action? block = null)
        {
            var current = Interlocked.Increment(ref active);
            UpdateMaximum(ref maxActive, current);
            try
            {
                order.Enqueue(value);
                block?.Invoke();
            }
            finally
            {
                Interlocked.Decrement(ref active);
            }
        }

        Task first = Task.Run(() => executor.Execute(() => Run(1, () =>
        {
            firstEntered.Set();
            Assert.True(releaseFirst.Wait(TimeSpan.FromSeconds(10)));
        })));

        Assert.True(firstEntered.Wait(TimeSpan.FromSeconds(10)));
        Task second = Task.Run(() => executor.Execute(() => Run(2)));
        Assert.True(SpinWait.SpinUntil(() => executor.PendingCount == 2, TimeSpan.FromSeconds(10)));
        Task third = Task.Run(() => executor.Execute(() => Run(3)));
        Assert.True(SpinWait.SpinUntil(() => executor.PendingCount == 3, TimeSpan.FromSeconds(10)));

        releaseFirst.Set();
        await Task.WhenAll(first, second, third);

        Assert.Equal(new[] { 1, 2, 3 }, order.ToArray());
        Assert.Equal(1, maxActive);
        Assert.Equal(0, executor.PendingCount);
    }

    [Fact]
    public async Task CapacityIsAHardLimitIncludingTheRunningOperation()
    {
        var executor = new BoundedSerialExecutor(capacity: 2);
        using var firstEntered = new ManualResetEventSlim(false);
        using var releaseFirst = new ManualResetEventSlim(false);

        Task first = Task.Run(() => executor.Execute(() =>
        {
            firstEntered.Set();
            Assert.True(releaseFirst.Wait(TimeSpan.FromSeconds(10)));
        }));

        Assert.True(firstEntered.Wait(TimeSpan.FromSeconds(10)));
        Task second = Task.Run(() => executor.Execute(() => { }));
        Assert.True(SpinWait.SpinUntil(() => executor.PendingCount == 2, TimeSpan.FromSeconds(10)));

        try
        {
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(
                () => executor.Execute(() => { }));
            Assert.Contains("2", error.Message, StringComparison.Ordinal);
        }
        finally
        {
            releaseFirst.Set();
        }

        await Task.WhenAll(first, second);
        Assert.Equal(0, executor.PendingCount);
    }

    [Fact]
    public void ExecutePreservesTheOriginalExceptionObject()
    {
        var executor = new BoundedSerialExecutor(capacity: 1);
        var expected = new InvalidOperationException("expected");

        InvalidOperationException actual = Assert.Throws<InvalidOperationException>(
            () => executor.Execute(() => throw expected));

        Assert.Same(expected, actual);
    }

    [Fact]
    public void ReentrantExecuteRunsImmediatelyWithoutDeadlock()
    {
        var executor = new BoundedSerialExecutor(capacity: 1);
        var order = new List<int>();

        int result = executor.Execute(() =>
        {
            order.Add(1);
            int nested = executor.Execute(() =>
            {
                order.Add(2);
                return 42;
            });
            order.Add(3);
            return nested;
        });

        Assert.Equal(42, result);
        Assert.Equal(new[] { 1, 2, 3 }, order);
        Assert.Equal(0, executor.PendingCount);
    }

    private static void UpdateMaximum(ref int target, int candidate)
    {
        int current;
        while (candidate > (current = Volatile.Read(ref target)))
        {
            if (Interlocked.CompareExchange(ref target, candidate, current) == current)
            {
                return;
            }
        }
    }
}
