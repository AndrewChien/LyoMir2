#nullable enable

using System;
using System.Runtime.CompilerServices;
using System.Threading;

namespace SystemModule.Common;

/// <summary>
/// 固定容量的分片累计计数器集合。写入按当前处理器分散到独立槽位，读取时逐分片聚合。
/// </summary>
/// <remarks>
/// <para>该类型只适用于遥测累计值；跨分片读取不是线性化快照，不得用于队列深度、容量余额或所有权状态。</para>
/// <para>分片数在构造时固定且有严格上限，不使用 ThreadLocal，也不会在写入时分配内存。</para>
/// </remarks>
public sealed class StripedLongCounterSet
{
    public const int MaximumShardCount = 64;

    private const int LongsPerCacheLine = 16;
    private const int GuardCacheLines = 1;

    private readonly long[] _values;
    private readonly int _counterCount;
    private readonly int _shardCount;
    private readonly int _shardMask;
    private readonly int _shardStride;
    private readonly int _firstValueOffset;

    public StripedLongCounterSet(int counterCount, int shardCount = 0)
    {
        if (counterCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(counterCount));
        }

        if (shardCount < 0 || shardCount > MaximumShardCount)
        {
            throw new ArgumentOutOfRangeException(nameof(shardCount));
        }

        _counterCount = counterCount;
        _shardCount = NormalizeShardCount(shardCount == 0 ? Environment.ProcessorCount : shardCount);
        _shardMask = _shardCount - 1;
        _firstValueOffset = LongsPerCacheLine * GuardCacheLines;
        _shardStride = RoundUpToCacheLine(counterCount) + (LongsPerCacheLine * GuardCacheLines);
        _values = new long[checked(_firstValueOffset + (_shardCount * _shardStride))];
    }

    public int CounterCount => _counterCount;

    public int ShardCount => _shardCount;

    /// <summary>
    /// 将增量写入当前处理器对应的分片。该方法不分配托管内存。
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Add(int counterIndex, long value)
    {
        ValidateCounterIndex(counterIndex);
        int shardIndex = Thread.GetCurrentProcessorId() & _shardMask;
        Interlocked.Add(ref _values[_firstValueOffset + (shardIndex * _shardStride) + counterIndex], value);
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Increment(int counterIndex)
    {
        Add(counterIndex, 1);
    }

    /// <summary>
    /// 汇总调用期间逐槽读取到的值。并发写入时结果最终一致，但不是跨分片线性化快照。
    /// </summary>
    public long Read(int counterIndex)
    {
        ValidateCounterIndex(counterIndex);
        long total = 0;
        int offset = _firstValueOffset + counterIndex;
        for (int shardIndex = 0; shardIndex < _shardCount; shardIndex++)
        {
            total = unchecked(total + Interlocked.Read(ref _values[offset + (shardIndex * _shardStride)]));
        }

        return total;
    }

    /// <summary>
    /// 逐槽清零全部累计值。调用方必须保证没有并发写入，通常仅用于测试或停机后的生命周期重置。
    /// </summary>
    public void Reset()
    {
        for (int shardIndex = 0; shardIndex < _shardCount; shardIndex++)
        {
            int shardOffset = _firstValueOffset + (shardIndex * _shardStride);
            for (int counterIndex = 0; counterIndex < _counterCount; counterIndex++)
            {
                Interlocked.Exchange(ref _values[shardOffset + counterIndex], 0);
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void ValidateCounterIndex(int counterIndex)
    {
        if ((uint)counterIndex >= (uint)_counterCount)
        {
            throw new ArgumentOutOfRangeException(nameof(counterIndex));
        }
    }

    private static int NormalizeShardCount(int requested)
    {
        int bounded = Math.Clamp(requested, 1, MaximumShardCount);
        int shardCount = 1;
        while (shardCount < bounded)
        {
            shardCount <<= 1;
        }

        return shardCount;
    }

    private static int RoundUpToCacheLine(int value)
    {
        return checked((value + LongsPerCacheLine - 1) & ~(LongsPerCacheLine - 1));
    }
}
