using System.Collections.Concurrent;
using System.Net.Sockets;
using GameSvr;
using SystemModule.Common;
using SystemModule.Sockets;

namespace Performance.LoadTests.Concurrency;

internal sealed partial class ConcurrencyGateRunner
{
    private static SerialExecutorStressResult RunSerialExecutorStress(ConcurrencyGateOptions options)
    {
        var executor = new BoundedSerialExecutor(options.WorkerCount + 2);
        int active = 0;
        int maximumActive = 0;
        long outerCompleted = 0;
        long nestedCompleted = 0;
        var errors = new ConcurrentQueue<string>();
        ThreadRunResult run = RunWorkers(options.WorkerCount, options.TimeoutSeconds, (_, cancelled) =>
        {
            for (int i = 0; i < options.ExecutorIterationsPerThread && Volatile.Read(ref cancelled.Value) == 0; i++)
            {
                executor.Execute(() =>
                {
                    int nowActive = Interlocked.Increment(ref active);
                    UpdateMaximum(ref maximumActive, nowActive);
                    if (nowActive != 1) errors.Enqueue($"串行区同时存在 {nowActive} 个执行者。");
                    long sequence = Interlocked.Increment(ref outerCompleted);
                    if (sequence % 257 == 0)
                    {
                        executor.Execute(() => Interlocked.Increment(ref nestedCompleted));
                    }

                    Interlocked.Decrement(ref active);
                });
            }
        });

        long expectedOuter = (long)options.WorkerCount * options.ExecutorIterationsPerThread;
        long expectedNested = expectedOuter / 257;
        var failures = new List<string>();
        if (!run.Completed) failures.Add($"串行执行器压力在 {options.TimeoutSeconds} 秒内未完成。");
        failures.AddRange(run.Errors);
        failures.AddRange(errors);
        if (outerCompleted != expectedOuter) failures.Add($"外层执行数 {outerCompleted}，期望 {expectedOuter}。");
        if (nestedCompleted != expectedNested) failures.Add($"重入执行数 {nestedCompleted}，期望 {expectedNested}。");
        if (maximumActive != 1) failures.Add($"最大并发执行数为 {maximumActive}，期望 1。");
        if (executor.PendingCount != 0) failures.Add($"结束后仍有 {executor.PendingCount} 个待处理操作。");

        return new SerialExecutorStressResult(
            outerCompleted,
            nestedCompleted,
            maximumActive,
            executor.PendingCount,
            run.Elapsed.TotalMilliseconds,
            run.Completed,
            failures.Count == 0,
            failures.ToArray());
    }

    private static ObjectPoolStressResult RunObjectPoolStress(ConcurrencyGateOptions options)
    {
        int capacity = Math.Clamp(options.WorkerCount / 2, 2, 16);
        long resetCount = 0;
        var socketPool = new SocketAsyncEventArgsPool(capacity, item =>
        {
            item.UserToken = null;
            Interlocked.Increment(ref resetCount);
        });
        var eventArgs = new SocketAsyncEventArgs[capacity];
        for (int i = 0; i < capacity; i++)
        {
            eventArgs[i] = new SocketAsyncEventArgs();
            if (!socketPool.TryAdd(eventArgs[i])) throw new InvalidOperationException("无法初始化 Socket 事件参数池。");
        }

        var aoePool = new AoeTargetBatchPool(capacity, 64);
        long socketOperations = 0;
        long aoeOperations = 0;
        var errors = new ConcurrentQueue<string>();
        ThreadRunResult run;
        try
        {
            run = RunWorkers(options.WorkerCount, options.TimeoutSeconds, (worker, cancelled) =>
            {
                var spinner = new SpinWait();
                for (int i = 0; i < options.PoolIterationsPerThread && Volatile.Read(ref cancelled.Value) == 0; i++)
                {
                    SocketAsyncEventArgs? socketItem = null;
                    while (Volatile.Read(ref cancelled.Value) == 0 && !socketPool.TryRent(out socketItem))
                    {
                        spinner.SpinOnce();
                    }

                    if (socketItem is null) break;
                    socketItem.UserToken = worker;
                    if (!socketPool.TryReturn(socketItem))
                    {
                        errors.Enqueue("Socket 池拒绝归还有效租约。");
                        break;
                    }

                    Interlocked.Increment(ref socketOperations);
                    AoeTargetBatchLease aoeLease = default;
                    while (Volatile.Read(ref cancelled.Value) == 0 && !(aoeLease = aoePool.Rent()).IsAvailable)
                    {
                        spinner.SpinOnce();
                    }

                    if (!aoeLease.IsAvailable) break;
                    aoeLease.Dispose();
                    Interlocked.Increment(ref aoeOperations);
                }
            });
        }
        finally
        {
            foreach (SocketAsyncEventArgs item in eventArgs) item.Dispose();
        }

        var staleLeasePool = new AoeTargetBatchPool(1, 64);
        AoeTargetBatchLease first = staleLeasePool.Rent();
        AoeTargetBatchLease stale = first;
        first.Dispose();
        AoeTargetBatchLease second = staleLeasePool.Rent();
        stale.Dispose();
        AoeTargetBatchLease shouldBeUnavailable = staleLeasePool.Rent();
        bool staleRejected = second.IsAvailable && !shouldBeUnavailable.IsAvailable;
        shouldBeUnavailable.Dispose();
        second.Dispose();

        long expected = (long)options.WorkerCount * options.PoolIterationsPerThread;
        var failures = new List<string>();
        if (!run.Completed) failures.Add($"对象池压力在 {options.TimeoutSeconds} 秒内未完成。");
        failures.AddRange(run.Errors);
        failures.AddRange(errors);
        if (socketOperations != expected) failures.Add($"Socket 租借/归还 {socketOperations} 次，期望 {expected} 次。");
        if (aoeOperations != expected) failures.Add($"AOE 租借/归还 {aoeOperations} 次，期望 {expected} 次。");
        if (socketPool.Count != capacity) failures.Add($"Socket 池可用数 {socketPool.Count}，期望 {capacity}。");
        if (aoePool.AvailableCount != capacity) failures.Add($"AOE 池可用数 {aoePool.AvailableCount}，期望 {capacity}。");
        if (resetCount != capacity + socketOperations)
        {
            failures.Add($"Socket 重置次数 {resetCount}，期望 {capacity + socketOperations}。");
        }
        if (!staleRejected) failures.Add("陈旧 AOE 租约释放了新租户或租约状态异常。");

        return new ObjectPoolStressResult(
            socketOperations,
            aoeOperations,
            capacity,
            socketPool.Count,
            capacity,
            aoePool.AvailableCount,
            resetCount,
            staleRejected,
            run.Elapsed.TotalMilliseconds,
            run.Completed,
            failures.Count == 0,
            failures.ToArray());
    }

    private static LockDiagnosticsGateResult BuildLockDiagnosticsResult()
    {
        LockDiagnosticsStatistics statistics = LockDiagnostics.GetStatistics();
        var failures = new List<string>();
        if (statistics.Acquisitions == 0) failures.Add("压力期间未观察到生产锁采集，验证负载无效。");
        if (statistics.OrderViolations != 0) failures.Add($"检测到 {statistics.OrderViolations} 次锁顺序违规。");
        if (statistics.LongHolds != 0) failures.Add($"检测到 {statistics.LongHolds} 次超过 5 秒的长持锁。");
        if (statistics.RecordedEvents != 0) failures.Add($"诊断队列残留 {statistics.RecordedEvents} 条长持锁记录。");
        return new LockDiagnosticsGateResult(
            statistics.Acquisitions,
            statistics.OrderViolations,
            statistics.LongHolds,
            statistics.RecordedEvents,
            failures.Count == 0,
            failures.ToArray());
    }
}
