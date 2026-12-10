using System.Collections.Concurrent;
using System.Diagnostics;
using GameSvr;

namespace Performance.LoadTests.Concurrency;

internal sealed partial class ConcurrencyGateRunner
{
    private static LockContentionGateResult RunLockContentionGate(ConcurrencyGateOptions options)
    {
        var trials = new List<ContentionTrialResult>(options.Trials * 2);
        RunContentionTrial(new LegacyLockedBudgetHarness(), 0, Math.Min(2_000, options.ContentionIterationsPerThread), 2, 10);
        RunContentionTrial(new CurrentBudgetHarness(), 0, Math.Min(2_000, options.ContentionIterationsPerThread), 2, 10);

        for (int trial = 1; trial <= options.Trials; trial++)
        {
            if ((trial & 1) == 0)
            {
                trials.Add(RunContentionTrial(
                    new CurrentBudgetHarness(), trial, options.ContentionIterationsPerThread,
                    options.WorkerCount, options.TimeoutSeconds));
                trials.Add(RunContentionTrial(
                    new LegacyLockedBudgetHarness(), trial, options.ContentionIterationsPerThread,
                    options.WorkerCount, options.TimeoutSeconds));
            }
            else
            {
                trials.Add(RunContentionTrial(
                    new LegacyLockedBudgetHarness(), trial, options.ContentionIterationsPerThread,
                    options.WorkerCount, options.TimeoutSeconds));
                trials.Add(RunContentionTrial(
                    new CurrentBudgetHarness(), trial, options.ContentionIterationsPerThread,
                    options.WorkerCount, options.TimeoutSeconds));
            }
        }

        ContentionTrialResult[] legacy = trials.Where(item => item.Implementation == "legacy-monitor").ToArray();
        ContentionTrialResult[] current = trials.Where(item => item.Implementation == "current-single-writer-seqlock").ToArray();
        double legacyMedian = Median(legacy.Select(item => item.MonitorContentions));
        double currentMedian = Median(current.Select(item => item.MonitorContentions));
        double operationsPerTrial = legacy[0].Operations;
        double legacyRate = legacyMedian / operationsPerTrial * 1_000_000d;
        double currentRate = currentMedian / operationsPerTrial * 1_000_000d;
        double reduction = legacyMedian <= 0 ? 0 : (legacyMedian - currentMedian) / legacyMedian * 100d;
        bool finalStatesEquivalent = legacy.All(item => item.FinalStateHash == legacy[0].FinalStateHash)
            && current.All(item => item.FinalStateHash == legacy[0].FinalStateHash);
        var failures = new List<string>();
        if (trials.Any(item => !item.Completed)) failures.Add("至少一个对照试次未在超时内完成。");
        if (trials.Any(item => item.Errors.Length != 0)) failures.Add("至少一个对照试次检测到状态异常或线程异常。");
        if (!finalStatesEquivalent) failures.Add("旧锁路径与当前单写者路径的最终状态哈希不一致。");
        if (legacyRate < 100d)
        {
            failures.Add($"旧锁路径竞争信号不足：每百万操作仅 {legacyRate:F2} 次。");
        }
        if (reduction < 80d)
        {
            failures.Add($"Monitor 竞争下降 {reduction:F2}%，未达到 80% 门槛。");
        }

        return new LockContentionGateResult(
            trials,
            legacyMedian,
            currentMedian,
            legacyRate,
            currentRate,
            reduction,
            finalStatesEquivalent,
            failures.Count == 0,
            failures.ToArray());
    }

    private static ContentionTrialResult RunContentionTrial(
        IBudgetHarness harness,
        int trial,
        int iterations,
        int workerCount,
        int timeoutSeconds)
    {
        int readerCount = workerCount - 1;
        var errors = new ConcurrentQueue<string>();
        var start = new ManualResetEventSlim(false);
        var done = new CountdownEvent(workerCount);
        int cancel = 0;
        var threads = new Thread[workerCount];
        threads[0] = CreateBackgroundThread(() =>
        {
            try
            {
                start.Wait();
                for (int i = 0; i < iterations && Volatile.Read(ref cancel) == 0; i++)
                {
                    harness.Publish(i);
                }
            }
            catch (Exception exception)
            {
                errors.Enqueue($"writer: {exception.GetType().Name}: {exception.Message}");
            }
            finally
            {
                done.Signal();
            }
        }, $"phase9-{harness.Name}-writer");

        for (int reader = 0; reader < readerCount; reader++)
        {
            int readerIndex = reader;
            threads[reader + 1] = CreateBackgroundThread(() =>
            {
                try
                {
                    start.Wait();
                    long previousTick = long.MinValue;
                    for (int i = 0; i < iterations && Volatile.Read(ref cancel) == 0; i++)
                    {
                        RobotDecisionBudgetSnapshot snapshot = harness.Read();
                        if (!IsValidSnapshot(snapshot) || snapshot.WorldTick < previousTick)
                        {
                            errors.Enqueue($"reader-{readerIndex}: 观察到撕裂或倒退快照。");
                            Volatile.Write(ref cancel, 1);
                            break;
                        }

                        previousTick = snapshot.WorldTick;
                    }
                }
                catch (Exception exception)
                {
                    errors.Enqueue($"reader-{readerIndex}: {exception.GetType().Name}: {exception.Message}");
                }
                finally
                {
                    done.Signal();
                }
            }, $"phase9-{harness.Name}-reader-{readerIndex}");
        }

        foreach (Thread thread in threads) thread.Start();
        long contentionsBefore = Monitor.LockContentionCount;
        var stopwatch = Stopwatch.StartNew();
        start.Set();
        bool completed = done.Wait(TimeSpan.FromSeconds(timeoutSeconds));
        stopwatch.Stop();
        long contentions = Monitor.LockContentionCount - contentionsBefore;
        if (!completed)
        {
            errors.Enqueue($"试次超过 {timeoutSeconds} 秒，判定存在死锁或活锁风险。");
            Volatile.Write(ref cancel, 1);
            done.Wait(TimeSpan.FromSeconds(5));
        }

        foreach (Thread thread in threads) thread.Join(TimeSpan.FromSeconds(1));
        RobotDecisionBudgetSnapshot final = harness.Read();
        if (completed && final.WorldTick != iterations - 1)
        {
            errors.Enqueue($"最终 Tick {final.WorldTick}，期望 {iterations - 1}。");
        }

        return new ContentionTrialResult(
            harness.Name,
            trial,
            (long)iterations * workerCount,
            stopwatch.Elapsed.TotalMilliseconds,
            contentions,
            HashSnapshot(final),
            completed,
            errors.ToArray());
    }
}
