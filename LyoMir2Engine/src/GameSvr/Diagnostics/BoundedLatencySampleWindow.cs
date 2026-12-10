using System.Buffers;
using System.Diagnostics;

namespace GameSvr;

internal readonly record struct LatencyWindowSnapshot(
    double RetentionSeconds,
    int SampleCapacity,
    int SampleCount,
    long TotalSamples,
    double P50Milliseconds,
    double P95Milliseconds,
    double P99Milliseconds,
    double P999Milliseconds,
    double MaximumMilliseconds);

/// <summary>
/// 保留固定数量的最近延迟样本；记录路径无逐次分配，读取时计算保留窗口内的精确分位数。
/// </summary>
internal sealed class BoundedLatencySampleWindow
{
    internal const int MaximumSampleCapacity = 65_536;
    private readonly SampleSlot[] _slots;
    private readonly long _retentionTimestampTicks;
    private readonly double _retentionSeconds;
    private long _nextSequence;

    public BoundedLatencySampleWindow(int sampleCapacity, TimeSpan retention)
    {
        if (sampleCapacity is <= 0 or > MaximumSampleCapacity)
        {
            throw new ArgumentOutOfRangeException(nameof(sampleCapacity));
        }

        if (retention <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retention));
        }

        _slots = new SampleSlot[sampleCapacity];
        _retentionSeconds = retention.TotalSeconds;
        _retentionTimestampTicks = Math.Max(
            1,
            (long)Math.Ceiling(retention.TotalSeconds * Stopwatch.Frequency));
    }

    public void Record(double milliseconds)
    {
        RecordAt(milliseconds, Stopwatch.GetTimestamp());
    }

    internal void RecordAt(double milliseconds, long timestamp)
    {
        long microseconds = ToMicroseconds(milliseconds);
        long sequence = Interlocked.Increment(ref _nextSequence);
        ref SampleSlot slot = ref _slots[(int)((sequence - 1) % _slots.Length)];
        var spinner = new SpinWait();
        while (Interlocked.CompareExchange(ref slot.Gate, 1, 0) != 0)
        {
            spinner.SpinOnce();
        }

        try
        {
            Volatile.Write(ref slot.Timestamp, timestamp);
            Volatile.Write(ref slot.Microseconds, microseconds);
            Volatile.Write(ref slot.Sequence, sequence);
        }
        finally
        {
            Volatile.Write(ref slot.Gate, 0);
        }
    }

    public LatencyWindowSnapshot Capture()
    {
        return CaptureAt(Stopwatch.GetTimestamp());
    }

    internal LatencyWindowSnapshot CaptureAt(long timestamp)
    {
        long[] samples = ArrayPool<long>.Shared.Rent(_slots.Length);
        int count = 0;
        try
        {
            for (int index = 0; index < _slots.Length; index++)
            {
                ref SampleSlot slot = ref _slots[index];
                if (Volatile.Read(ref slot.Gate) != 0)
                {
                    continue;
                }

                long firstSequence = Volatile.Read(ref slot.Sequence);
                long sampleTimestamp = Volatile.Read(ref slot.Timestamp);
                long microseconds = Volatile.Read(ref slot.Microseconds);
                long secondSequence = Volatile.Read(ref slot.Sequence);
                if (Volatile.Read(ref slot.Gate) != 0
                    || firstSequence <= 0
                    || firstSequence != secondSequence
                    || sampleTimestamp > timestamp
                    || timestamp - sampleTimestamp > _retentionTimestampTicks)
                {
                    continue;
                }

                samples[count++] = microseconds;
            }

            if (count == 0)
            {
                return new LatencyWindowSnapshot(
                    _retentionSeconds,
                    _slots.Length,
                    0,
                    Math.Max(0, Interlocked.Read(ref _nextSequence)),
                    0,
                    0,
                    0,
                    0,
                    0);
            }

            Array.Sort(samples, 0, count);
            return new LatencyWindowSnapshot(
                _retentionSeconds,
                _slots.Length,
                count,
                Math.Max(0, Interlocked.Read(ref _nextSequence)),
                SelectPercentile(samples, count, 0.50d),
                SelectPercentile(samples, count, 0.95d),
                SelectPercentile(samples, count, 0.99d),
                SelectPercentile(samples, count, 0.999d),
                samples[count - 1] / 1_000d);
        }
        finally
        {
            ArrayPool<long>.Shared.Return(samples, clearArray: false);
        }
    }

    private static long ToMicroseconds(double milliseconds)
    {
        if (double.IsNaN(milliseconds) || milliseconds <= 0)
        {
            return 0;
        }

        if (double.IsPositiveInfinity(milliseconds)
            || milliseconds >= long.MaxValue / 1_000d)
        {
            return long.MaxValue;
        }

        return Math.Max(0, (long)Math.Round(milliseconds * 1_000d));
    }

    private static double SelectPercentile(long[] samples, int count, double percentile)
    {
        int rank = Math.Clamp((int)Math.Ceiling(percentile * count) - 1, 0, count - 1);
        return samples[rank] / 1_000d;
    }

    private struct SampleSlot
    {
        public int Gate;
        public long Sequence;
        public long Timestamp;
        public long Microseconds;
    }
}
