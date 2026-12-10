using System.Runtime.CompilerServices;

namespace GameSvr;

internal static class AIPlayObjectShardingFeature
{
    public const string EnvironmentVariable = "LYOMIR2_AI_PLAY_OBJECT_SHARDING";
    public const string ShardCountEnvironmentVariable = "LYOMIR2_AI_PLAY_OBJECT_SHARDS";

    public static bool IsEnabled => Environment.GetEnvironmentVariable(EnvironmentVariable)?.Trim().ToLowerInvariant() switch
    {
        "0" => false,
        "false" => false,
        "off" => false,
        _ => true
    };

    public static int ResolveShardCount()
    {
        if (!IsEnabled)
        {
            return 1;
        }

        int fallback = Math.Clamp(Environment.ProcessorCount, 2, 16);
        if (!int.TryParse(Environment.GetEnvironmentVariable(ShardCountEnvironmentVariable), out int requested))
        {
            return fallback;
        }

        return Math.Clamp(requested, 1, 64);
    }
}

/// <summary>
/// 活动假人注册表。每个对象按引用稳定归属一个写分片，分片写入采用独立所有权锁；
/// 查询只读取不可变发布快照，不持有写锁，也不向调用方暴露底层可变集合。
/// </summary>
internal sealed class AIPlayObjectRegistry
{
    private readonly record struct Entry(long Sequence, TPlayObject Value);

    private sealed class Shard
    {
        public readonly object WriteLock = new();
        public Entry[] PublishedEntries = Array.Empty<Entry>();
    }

    private static readonly Comparison<Entry> SequenceComparison = static (left, right) =>
        left.Sequence.CompareTo(right.Sequence);

    private readonly Shard[] _shards;
    private readonly object _snapshotRefreshLock = new();
    private IReadOnlyList<TPlayObject> _publishedSnapshot = Array.Empty<TPlayObject>();
    private long _nextSequence;
    private long _mutationVersion;
    private long _snapshotVersion = -1;
    private int _count;

    public AIPlayObjectRegistry(int shardCount)
    {
        if (shardCount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(shardCount));
        }

        _shards = new Shard[shardCount];
        for (int index = 0; index < _shards.Length; index++)
        {
            _shards[index] = new Shard();
        }
    }

    public static AIPlayObjectRegistry CreateFromEnvironment() =>
        new(AIPlayObjectShardingFeature.ResolveShardCount());

    public int Count => Volatile.Read(ref _count);

    public int ShardCount => _shards.Length;

    public bool TryAdd(TPlayObject playObject)
    {
        ArgumentNullException.ThrowIfNull(playObject);

        Shard shard = _shards[GetOwnerShardIndex(playObject)];
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(shard.WriteLock, 72, "GameSvr/UsrSystem/AIPlayObjectRegistry.cs :: shard.WriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Entry[] current = Volatile.Read(ref shard.PublishedEntries);
                for (int index = 0; index < current.Length; index++)
                {
                    if (ReferenceEquals(current[index].Value, playObject))
                    {
                        return false;
                    }
                }

                var next = new Entry[current.Length + 1];
                Array.Copy(current, next, current.Length);
                next[^1] = new Entry(Interlocked.Increment(ref _nextSequence), playObject);
                Volatile.Write(ref shard.PublishedEntries, next);
            }
        }

        Interlocked.Increment(ref _count);
        Interlocked.Increment(ref _mutationVersion);
        return true;
    }

    public bool TryRemove(TPlayObject playObject)
    {
        if (playObject == null)
        {
            return false;
        }

        Shard shard = _shards[GetOwnerShardIndex(playObject)];
        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(shard.WriteLock, 72, "GameSvr/UsrSystem/AIPlayObjectRegistry.cs :: shard.WriteLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                Entry[] current = Volatile.Read(ref shard.PublishedEntries);
                int removeIndex = -1;
                for (int index = 0; index < current.Length; index++)
                {
                    if (ReferenceEquals(current[index].Value, playObject))
                    {
                        removeIndex = index;
                        break;
                    }
                }

                if (removeIndex < 0)
                {
                    return false;
                }

                var next = new Entry[current.Length - 1];
                if (removeIndex > 0)
                {
                    Array.Copy(current, 0, next, 0, removeIndex);
                }

                if (removeIndex < current.Length - 1)
                {
                    Array.Copy(current, removeIndex + 1, next, removeIndex, current.Length - removeIndex - 1);
                }

                Volatile.Write(ref shard.PublishedEntries, next);
            }
        }

        Interlocked.Decrement(ref _count);
        Interlocked.Increment(ref _mutationVersion);
        return true;
    }

    public bool Contains(TPlayObject playObject)
    {
        if (playObject == null)
        {
            return false;
        }

        Entry[] entries = Volatile.Read(ref _shards[GetOwnerShardIndex(playObject)].PublishedEntries);
        for (int index = 0; index < entries.Length; index++)
        {
            if (ReferenceEquals(entries[index].Value, playObject))
            {
                return true;
            }
        }

        return false;
    }

    public IReadOnlyList<TPlayObject> Snapshot()
    {
        long version = Volatile.Read(ref _mutationVersion);
        if (Volatile.Read(ref _snapshotVersion) == version)
        {
            return Volatile.Read(ref _publishedSnapshot);
        }

        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(_snapshotRefreshLock, 71, "GameSvr/UsrSystem/AIPlayObjectRegistry.cs :: _snapshotRefreshLock"))
        {
            lock (__lyoLockScope.Target)
            {
                __lyoLockScope.MarkAcquired();
                version = Volatile.Read(ref _mutationVersion);
                if (Volatile.Read(ref _snapshotVersion) == version)
                {
                    return Volatile.Read(ref _publishedSnapshot);
                }

                while (true)
                {
                    long before = Volatile.Read(ref _mutationVersion);
                    Entry[][] shardSnapshots = new Entry[_shards.Length][];
                    int total = 0;
                    for (int index = 0; index < _shards.Length; index++)
                    {
                        Entry[] shardSnapshot = Volatile.Read(ref _shards[index].PublishedEntries);
                        shardSnapshots[index] = shardSnapshot;
                        total += shardSnapshot.Length;
                    }

                    var merged = new Entry[total];
                    int offset = 0;
                    for (int index = 0; index < shardSnapshots.Length; index++)
                    {
                        Entry[] shardSnapshot = shardSnapshots[index];
                        Array.Copy(shardSnapshot, 0, merged, offset, shardSnapshot.Length);
                        offset += shardSnapshot.Length;
                    }

                    long after = Volatile.Read(ref _mutationVersion);
                    if (before != after)
                    {
                        continue;
                    }

                    Array.Sort(merged, SequenceComparison);
                    var values = new TPlayObject[merged.Length];
                    for (int index = 0; index < merged.Length; index++)
                    {
                        values[index] = merged[index].Value;
                    }

                    IReadOnlyList<TPlayObject> published = Array.AsReadOnly(values);
                    Volatile.Write(ref _publishedSnapshot, published);
                    Volatile.Write(ref _snapshotVersion, after);
                    return published;
                }
            }
        }
    }

    public (int ActiveCount, int GhostCount) SnapshotCounts()
    {
        IReadOnlyList<TPlayObject> snapshot = Snapshot();
        int ghostCount = 0;
        for (int index = 0; index < snapshot.Count; index++)
        {
            if (snapshot[index]?.m_boGhost == true)
            {
                ghostCount++;
            }
        }

        return (snapshot.Count, ghostCount);
    }

    public int GetOwnerShardIndex(TPlayObject playObject)
    {
        ArgumentNullException.ThrowIfNull(playObject);
        return (RuntimeHelpers.GetHashCode(playObject) & int.MaxValue) % _shards.Length;
    }
}