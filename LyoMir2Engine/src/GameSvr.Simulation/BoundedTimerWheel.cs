namespace GameSvr.Simulation;

public readonly record struct TimerWheelHandle(int Slot, int Generation, int OwnerIndex, uint OwnerGeneration, byte Kind)
{
    public bool IsValid => Slot >= 0 && Generation > 0 && OwnerIndex >= 0 && OwnerGeneration > 0;
}

public readonly record struct TimerWheelExpiration(TimerWheelHandle Handle, long DueMilliseconds);

public readonly record struct TimerWheelAdvanceResult(int Expired, int BucketsVisited, int EntriesInspected);

/// <summary>
/// Fixed-capacity hashed timing wheel. Buckets and entries are intrusive arrays, so steady-state
/// schedule, reschedule, cancellation, and expiration do not allocate managed objects.
/// </summary>
public sealed class BoundedTimerWheel
{
    private struct Entry
    {
        public int Generation;
        public int OwnerIndex;
        public uint OwnerGeneration;
        public byte Kind;
        public long DueMilliseconds;
        public int Bucket;
        public int Previous;
        public int Next;
        public bool Active;
    }

    private readonly Entry[] _entries;
    private readonly int[] _bucketHeads;
    private readonly int[] _freeSlots;
    private readonly int _resolutionMilliseconds;
    private int _freeCount;
    private int _count;
    private long _currentWheelTick;
    private long _currentMilliseconds;

    public BoundedTimerWheel(int capacity, int bucketCount = 512, int resolutionMilliseconds = 20)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (bucketCount <= 1) throw new ArgumentOutOfRangeException(nameof(bucketCount));
        if (resolutionMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(resolutionMilliseconds));

        Capacity = capacity;
        BucketCount = bucketCount;
        _resolutionMilliseconds = resolutionMilliseconds;
        _entries = new Entry[capacity];
        _bucketHeads = new int[bucketCount];
        _freeSlots = new int[capacity];
        Array.Fill(_bucketHeads, -1);
        for (var index = 0; index < capacity; index++)
        {
            _entries[index].Bucket = -1;
            _entries[index].Previous = -1;
            _entries[index].Next = -1;
            _freeSlots[index] = capacity - index - 1;
        }
        _freeCount = capacity;
    }

    public int Capacity { get; }
    public int BucketCount { get; }
    public int ResolutionMilliseconds => _resolutionMilliseconds;
    public int Count => _count;
    public long CurrentMilliseconds => _currentMilliseconds;

    public bool TrySchedule(
        int ownerIndex,
        uint ownerGeneration,
        byte kind,
        long nowMilliseconds,
        int delayMilliseconds,
        out TimerWheelHandle handle)
    {
        handle = default;
        if (ownerIndex < 0 || ownerGeneration == 0 || nowMilliseconds < 0 || delayMilliseconds <= 0 ||
            nowMilliseconds < _currentMilliseconds || _freeCount == 0)
        {
            return false;
        }

        int slot = _freeSlots[--_freeCount];
        ref Entry entry = ref _entries[slot];
        int generation = entry.Generation == int.MaxValue ? 1 : entry.Generation + 1;
        long due = checked(nowMilliseconds + delayMilliseconds);
        entry = new Entry
        {
            Generation = generation,
            OwnerIndex = ownerIndex,
            OwnerGeneration = ownerGeneration,
            Kind = kind,
            DueMilliseconds = due,
            Bucket = -1,
            Previous = -1,
            Next = -1,
            Active = true
        };
        Insert(slot, BucketFor(due));
        _count++;
        handle = CreateHandle(slot, in entry);
        return true;
    }

    public bool TryReschedule(TimerWheelHandle handle, long nowMilliseconds, int delayMilliseconds)
    {
        if (nowMilliseconds < _currentMilliseconds || delayMilliseconds <= 0 || !TryResolve(handle, out int slot))
            return false;
        long due = checked(nowMilliseconds + delayMilliseconds);
        ref Entry entry = ref _entries[slot];
        if (entry.DueMilliseconds == due) return true;
        Remove(slot);
        entry.DueMilliseconds = due;
        Insert(slot, BucketFor(due));
        return true;
    }

    public bool Cancel(TimerWheelHandle handle)
    {
        if (!TryResolve(handle, out int slot)) return false;
        Release(slot);
        return true;
    }

    public bool TryGetDueMilliseconds(TimerWheelHandle handle, out long dueMilliseconds)
    {
        if (TryResolve(handle, out int slot))
        {
            dueMilliseconds = _entries[slot].DueMilliseconds;
            return true;
        }
        dueMilliseconds = 0;
        return false;
    }

    public bool TryGetRemainingMilliseconds(TimerWheelHandle handle, long nowMilliseconds, out int remainingMilliseconds)
    {
        if (nowMilliseconds < 0 || !TryResolve(handle, out int slot))
        {
            remainingMilliseconds = 0;
            return false;
        }
        long remaining = _entries[slot].DueMilliseconds - nowMilliseconds;
        remainingMilliseconds = remaining <= 0 ? 0 : (int)Math.Min(int.MaxValue, remaining);
        return true;
    }

    public TimerWheelAdvanceResult Advance(long nowMilliseconds, Span<TimerWheelExpiration> expirations)
    {
        if (nowMilliseconds < _currentMilliseconds) throw new ArgumentOutOfRangeException(nameof(nowMilliseconds));
        if (expirations.Length < _count) throw new ArgumentException("Expiration buffer must cover the wheel capacity in use.", nameof(expirations));

        long targetTick = nowMilliseconds / _resolutionMilliseconds;
        int expired = 0;
        int bucketsVisited = 0;
        int entriesInspected = 0;
        long elapsedTicks = targetTick - _currentWheelTick;
        if (elapsedTicks >= BucketCount)
        {
            for (var bucket = 0; bucket < BucketCount; bucket++)
            {
                ProcessBucket(bucket, nowMilliseconds, expirations, ref expired, ref entriesInspected);
                bucketsVisited++;
            }
        }
        else
        {
            ProcessBucket((int)(_currentWheelTick % BucketCount), nowMilliseconds, expirations, ref expired, ref entriesInspected);
            bucketsVisited++;
            for (long tick = _currentWheelTick + 1; tick <= targetTick; tick++)
            {
                ProcessBucket((int)(tick % BucketCount), nowMilliseconds, expirations, ref expired, ref entriesInspected);
                bucketsVisited++;
            }
        }

        _currentWheelTick = targetTick;
        _currentMilliseconds = nowMilliseconds;
        return new TimerWheelAdvanceResult(expired, bucketsVisited, entriesInspected);
    }

    private void ProcessBucket(
        int bucket,
        long nowMilliseconds,
        Span<TimerWheelExpiration> expirations,
        ref int expired,
        ref int entriesInspected)
    {
        int slot = _bucketHeads[bucket];
        while (slot >= 0)
        {
            int next = _entries[slot].Next;
            entriesInspected++;
            ref Entry entry = ref _entries[slot];
            if (entry.DueMilliseconds <= nowMilliseconds)
            {
                TimerWheelHandle handle = CreateHandle(slot, in entry);
                long due = entry.DueMilliseconds;
                Release(slot);
                expirations[expired++] = new TimerWheelExpiration(handle, due);
            }
            slot = next;
        }
    }

    private int BucketFor(long dueMilliseconds)
    {
        long wheelTick = dueMilliseconds / _resolutionMilliseconds;
        return (int)(wheelTick % BucketCount);
    }

    private void Insert(int slot, int bucket)
    {
        ref Entry entry = ref _entries[slot];
        int head = _bucketHeads[bucket];
        entry.Bucket = bucket;
        entry.Previous = -1;
        entry.Next = head;
        if (head >= 0) _entries[head].Previous = slot;
        _bucketHeads[bucket] = slot;
    }

    private void Remove(int slot)
    {
        ref Entry entry = ref _entries[slot];
        if (entry.Previous >= 0)
            _entries[entry.Previous].Next = entry.Next;
        else
            _bucketHeads[entry.Bucket] = entry.Next;
        if (entry.Next >= 0) _entries[entry.Next].Previous = entry.Previous;
        entry.Bucket = -1;
        entry.Previous = -1;
        entry.Next = -1;
    }

    private void Release(int slot)
    {
        ref Entry entry = ref _entries[slot];
        Remove(slot);
        int generation = entry.Generation;
        entry = new Entry { Generation = generation, Bucket = -1, Previous = -1, Next = -1 };
        _freeSlots[_freeCount++] = slot;
        _count--;
    }

    private bool TryResolve(TimerWheelHandle handle, out int slot)
    {
        slot = handle.Slot;
        if ((uint)slot >= (uint)_entries.Length) return false;
        ref Entry entry = ref _entries[slot];
        return entry.Active && entry.Generation == handle.Generation && entry.OwnerIndex == handle.OwnerIndex &&
               entry.OwnerGeneration == handle.OwnerGeneration && entry.Kind == handle.Kind;
    }

    private static TimerWheelHandle CreateHandle(int slot, in Entry entry) =>
        new(slot, entry.Generation, entry.OwnerIndex, entry.OwnerGeneration, entry.Kind);
}
