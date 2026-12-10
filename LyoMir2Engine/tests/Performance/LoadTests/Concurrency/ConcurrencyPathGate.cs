using System.Collections.Concurrent;
using System.Diagnostics;
using GameSvr;
using GameSvr.Simulation;

namespace Performance.LoadTests.Concurrency;

internal sealed partial class ConcurrencyGateRunner
{
    private static PathWorkerStressResult RunPathWorkerStress(ConcurrencyGateOptions options)
    {
        int requestsPerProducer = Math.Clamp(options.ExecutorIterationsPerThread / 2, 100, 1_000);
        int producerCount = options.WorkerCount;
        int targetRequests = checked(producerCount * requestsPerProducer);
        byte[] cells = new byte[16 * 16];
        Array.Fill(cells, (byte)1);
        var navigation = new PathNavigationSnapshot(1, 1, 16, 16, cells);
        using var service = new BoundedPathfindingService(
            requestCapacity: Math.Min(targetRequests, 4_096),
            resultCapacity: targetRequests,
            batchSize: Math.Min(128, targetRequests),
            cacheCapacity: 1_024,
            maxExpandedNodes: 512,
            startWorker: true);
        var seen = new int[targetRequests];
        int consumed = 0;
        int duplicate = 0;
        int invalid = 0;
        int cancel = 0;
        var errors = new ConcurrentQueue<string>();
        var start = new ManualResetEventSlim(false);
        var done = new CountdownEvent(producerCount + 1);
        var threads = new Thread[producerCount + 1];
        for (int producer = 0; producer < producerCount; producer++)
        {
            int producerIndex = producer;
            threads[producer] = CreateBackgroundThread(() =>
            {
                try
                {
                    start.Wait();
                    var spinner = new SpinWait();
                    for (int i = 0; i < requestsPerProducer && Volatile.Read(ref cancel) == 0; i++)
                    {
                        int id = producerIndex * requestsPerProducer + i + 1;
                        int startX = id & 7;
                        int startY = (id >> 3) & 7;
                        var request = new PathfindingRequest(
                            new EntityId(id, 1),
                            (uint)id,
                            navigation,
                            startX,
                            startY,
                            15 - startX,
                            15 - startY);
                        while (Volatile.Read(ref cancel) == 0 && !service.TryEnqueue(request))
                        {
                            spinner.SpinOnce();
                        }
                    }
                }
                catch (Exception exception)
                {
                    errors.Enqueue($"producer-{producerIndex}: {exception.GetType().Name}: {exception.Message}");
                }
                finally
                {
                    done.Signal();
                }
            }, $"phase9-path-producer-{producerIndex}");
        }

        threads[^1] = CreateBackgroundThread(() =>
        {
            try
            {
                start.Wait();
                var spinner = new SpinWait();
                while (Volatile.Read(ref consumed) < targetRequests && Volatile.Read(ref cancel) == 0)
                {
                    if (!service.TryDequeueResult(out PathfindingResult result))
                    {
                        spinner.SpinOnce();
                        continue;
                    }

                    int id = checked((int)result.RequestId);
                    if (id <= 0 || id > targetRequests || result.Entity.Index != id || result.Entity.Generation != 1)
                    {
                        Interlocked.Increment(ref invalid);
                    }
                    else if (Interlocked.Exchange(ref seen[id - 1], 1) != 0)
                    {
                        Interlocked.Increment(ref duplicate);
                    }

                    Interlocked.Increment(ref consumed);
                }
            }
            catch (Exception exception)
            {
                errors.Enqueue($"consumer: {exception.GetType().Name}: {exception.Message}");
            }
            finally
            {
                done.Signal();
            }
        }, "phase9-path-consumer");

        foreach (Thread thread in threads) thread.Start();
        var stopwatch = Stopwatch.StartNew();
        start.Set();
        bool completed = done.Wait(TimeSpan.FromSeconds(options.TimeoutSeconds));
        stopwatch.Stop();
        if (!completed)
        {
            Volatile.Write(ref cancel, 1);
            errors.Enqueue($"路径工作线程压力超过 {options.TimeoutSeconds} 秒。");
            done.Wait(TimeSpan.FromSeconds(5));
        }
        foreach (Thread thread in threads) thread.Join(TimeSpan.FromSeconds(1));

        BoundedPathfindingMetrics metrics = service.Metrics;
        var failures = new List<string>();
        if (!completed) failures.Add("路径生产者/消费者存在死锁、活锁或无法推进风险。");
        failures.AddRange(errors);
        if (metrics.RequestsAccepted != targetRequests)
            failures.Add($"接受请求 {metrics.RequestsAccepted}，期望 {targetRequests}。");
        if (consumed != targetRequests) failures.Add($"消费结果 {consumed}，期望 {targetRequests}。");
        if (metrics.ResultsDropped != 0) failures.Add($"结果队列丢弃 {metrics.ResultsDropped} 项。");
        if (duplicate != 0) failures.Add($"检测到 {duplicate} 个重复结果。");
        if (invalid != 0) failures.Add($"检测到 {invalid} 个损坏结果。");
        if (service.PendingRequestCount != 0) failures.Add($"仍有 {service.PendingRequestCount} 个请求未处理。");
        if (service.PendingResultCount != 0) failures.Add($"仍有 {service.PendingResultCount} 个结果未消费。");

        return new PathWorkerStressResult(
            targetRequests,
            metrics.RequestsAccepted,
            consumed,
            metrics.ResultsDropped,
            duplicate,
            invalid,
            service.PendingRequestCount,
            service.PendingResultCount,
            stopwatch.Elapsed.TotalMilliseconds,
            completed,
            failures.Count == 0,
            failures.ToArray());
    }

    private static OwnershipBoundaryResult RunOwnershipBoundaryChecks()
    {
        var failures = new List<string>();
        var scheduler = new RobotDecisionBudgetScheduler(new RobotDecisionBudgetOptions(16, 100, 300, 4, 3, 2, 1));
        Exception? ownerError = null;
        var owner = CreateBackgroundThread(() =>
        {
            try
            {
                scheduler.Schedule(1, 0, EmptyRobots, AcceptRobot);
            }
            catch (Exception exception)
            {
                ownerError = exception;
            }
        }, "phase9-owner-boundary");
        owner.Start();
        bool ownerCompleted = owner.Join(TimeSpan.FromSeconds(5));
        if (!ownerCompleted || ownerError is not null)
        {
            failures.Add("无法建立机器人预算单写者所有权。");
        }

        bool foreignWriterRejected = false;
        try
        {
            scheduler.Schedule(2, 0, EmptyRobots, AcceptRobot);
        }
        catch (InvalidOperationException)
        {
            foreignWriterRejected = true;
        }
        if (!foreignWriterRejected) failures.Add("机器人预算调度器未拒绝异线程写入。");

        bool directPathExecutionRejected = false;
        using (var pathService = new BoundedPathfindingService(8, 8, 4, 16, 64, startWorker: true))
        {
            try
            {
                pathService.ProcessBatchForTests();
            }
            catch (InvalidOperationException)
            {
                directPathExecutionRejected = true;
            }
        }
        if (!directPathExecutionRejected) failures.Add("后台路径 worker 未拒绝外部直接执行批次。");

        return new OwnershipBoundaryResult(
            foreignWriterRejected,
            directPathExecutionRejected,
            failures.Count == 0,
            failures.ToArray());
    }
}
