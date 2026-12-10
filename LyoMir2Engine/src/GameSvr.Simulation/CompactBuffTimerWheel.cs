namespace GameSvr.Simulation;

public readonly record struct CompactBuffHandle(int Slot, int Generation, int OwnerIndex, uint OwnerGeneration, byte Kind)
{
    public bool IsValid => Slot >= 0 && Generation > 0 && OwnerIndex >= 0 && OwnerGeneration > 0;
}

public readonly record struct CompactBuffExpiration(CompactBuffHandle Handle, long DueMilliseconds);

public readonly record struct CompactBuffAdvanceResult(int Expired, int BucketsVisited, int EntriesInspected, bool OutputTruncated);

/// <summary>
/// ????????????? Buff ??????????????????????
/// ??? Buff ?? Entry?????????????
/// </summary>
public sealed class CompactBuffTimerWheel
{
    private struct Entry
    {
        public int Generation;
        public int OwnerIndex;
        public uint OwnerGeneration;
        public byte Kind;
        public long DueMilliseconds;
        public int Bucket;
        public int PreviousBucket;
        public int NextBucket;
        public int PreviousOwner;
        public int NextOwner;
        public bool Active;
    }

    private readonly Entry[] _entries;
    private readonly int[] _bucketHeads;
    private readonly int[] _ownerHeads;
    private readonly int[] _freeSlots;
    private readonly int _resolutionMilliseconds;
    private int _freeCount;
    private int _count;
    private long _currentWheelTick;
    private long _currentMilliseconds;

    public CompactBuffTimerWheel(int capacity, int maxOwners, int bucketCount = 512, int resolutionMilliseconds = 20)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (maxOwners <= 0) throw new ArgumentOutOfRangeException(nameof(maxOwners));
        if (bucketCount <= 1) throw new ArgumentOutOfRangeException(nameof(bucketCount));
        if (resolutionMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(resolutionMilliseconds));

        Capacity = capacity;
        MaxOwners = maxOwners;
        BucketCount = bucketCount;
        _resolutionMilliseconds = resolutionMilliseconds;
        _entries = new Entry[capacity];
        _bucketHeads = new int[bucketCount];
        _ownerHeads = new int[maxOwners];
        _freeSlots = new int[capacity];
        Array.Fill(_bucketHeads, -1);
        Array.Fill(_ownerHeads, -1);
        for (var index = 0; index < capacity; index++)
        {
            _entries[index].Bucket = -1;
            _entries[index].PreviousBucket = -1;
            _entries[index].NextBucket = -1;
            _entries[index].PreviousOwner = -1;
            _entries[index].NextOwner = -1;
            _freeSlots[index] = capacity - index - 1;
        }
        _freeCount = capacity;
    }

    public int Capacity { get; }
    public int MaxOwners { get; }
    public int BucketCount { get; }
    public int ResolutionMilliseconds => _resolutionMilliseconds;
    public int Count => _count;
    public long CurrentMilliseconds => _currentMilliseconds;

    public bool TryUpsert(
        int ownerIndex,
        uint ownerGeneration,
        byte kind,
        long nowMilliseconds,
        int delayMilliseconds,
        out CompactBuffHandle handle)
    {
        handle = default;
        if ((uint)ownerIndex >= (uint)_ownerHeads.Length || ownerGeneration == 0 ||
            nowMilliseconds < 0 || nowMilliseconds < _currentMilliseconds || delayMilliseconds <= 0)
        {
            return false;
        }

        int existing = Find(ownerIndex, ownerGeneration, kind);
        if (existing >= 0)
        {
            ref Entry current = ref _entries[existing];
            long due = checked(nowMilliseconds + delayMilliseconds);
            if (current.DueMilliseconds != due)
            {
                RemoveFromBucket(existing);
                current.DueMilliseconds = due;
                InsertIntoBucket(existing, BucketFor(due));
            }
            handle = CreateHandle(existing, in current);
            return true;
        }

        if (_freeCount == 0) return false;
        int slot = _freeSlots[--_freeCount];
        ref Entry entry = ref _entries[slot];
        int generation = entry.Generation == int.MaxValue ? 1 : entry.Generation + 1;
        entry = new Entry
        {
            Generation = generation,
            OwnerIndex = ownerIndex,
            OwnerGeneration = ownerGeneration,
            Kind = kind,
            DueMilliseconds = checked(nowMilliseconds + delayMilliseconds),
            Bucket = -1,
            PreviousBucket = -1,
            NextBucket = -1,
            PreviousOwner = -1,
            NextOwner = -1,
            Active = true
        };
        InsertIntoOwner(slot, ownerIndex);
        InsertIntoBucket(slot, BucketFor(entry.DueMilliseconds));
        _count++;
        handle = CreateHandle(slot, in entry);
        return true;
    }

    public bool Cancel(int ownerIndex, uint ownerGeneration, byte kind)
    {
        int slot = Find(ownerIndex, ownerGeneration, kind);
        if (slot < 0) return false;
        Release(slot);
        return true;
    }

    public int CancelOwner(int ownerIndex, uint ownerGeneration)
    {
        if ((uint)ownerIndex >= (uint)_ownerHeads.Length || ownerGeneration == 0) return 0;
        int cancelled = 0;
        int slot = _ownerHeads[ownerIndex];
        while (slot >= 0)
        {
            int next = _entries[slot].NextOwner;
            if (_entries[slot].Active && _entries[slot].OwnerGeneration == ownerGeneration)
            {
                Release(slot);
                cancelled++;
            }
            slot = next;
        }
        return cancelled;
    }

    public bool Contains(int ownerIndex, uint ownerGeneration, byte kind) =>
        Find(ownerIndex, ownerGeneration, kind) >= 0;

    public int CountOwner(int ownerIndex, uint ownerGeneration)
    {
        if ((uint)ownerIndex >= (uint)_ownerHeads.Length || ownerGeneration == 0) return 0;
        int count = 0;
        for (int slot = _ownerHeads[ownerIndex]; slot >= 0; slot = _entries[slot].NextOwner)
        {
            if (_entries[slot].Active && _entries[slot].OwnerGeneration == ownerGeneration) count++;
        }
        return count;
    }

    public CompactBuffAdvanceResult Advance(long nowMilliseconds, Span<CompactBuffExpiration> expirations)
    {
        if (nowMilliseconds < _currentMilliseconds) throw new ArgumentOutOfRangeException(nameof(nowMilliseconds));
        long targetWheelTick = nowMilliseconds / _resolutionMilliseconds;
        int expired = 0;
        int bucketsVisited = 0;
        int entriesInspected = 0;
        bool truncated = false;
        long elapsedTicks = targetWheelTick - _currentWheelTick;

        if (elapsedTicks >= BucketCount)
        {
            for (var bucket = 0; bucket < BucketCount && !truncated; bucket++)
            {
                ProcessBucket(bucket, nowMilliseconds, expirations, ref expired, ref entriesInspected, ref truncated);
                bucketsVisited++;
            }
        }
        else
        {
            ProcessBucket((int)(_currentWheelTick % BucketCount), nowMilliseconds, expirations, ref expired, ref entriesInspected, ref truncated);
            bucketsVisited++;
            for (long tick = _currentWheelTick + 1; tick <= targetWheelTick && !truncated; tick++)
            {
                ProcessBucket((int)(tick % BucketCount), nowMilliseconds, expirations, ref expired, ref entriesInspected, ref truncated);
                bucketsVisited++;
            }
        }

        _currentWheelTick = targetWheelTick;
        _currentMilliseconds = nowMilliseconds;
        return new CompactBuffAdvanceResult(expired, bucketsVisited, entriesInspected, truncated);
    }

    private void ProcessBucket(
        int bucket,
        long nowMilliseconds,
        Span<CompactBuffExpiration> expirations,
        ref int expired,
        ref int entriesInspected,
        ref bool truncated)
    {
        int slot = _bucketHeads[bucket];
        while (slot >= 0)
        {
            int next = _entries[slot].NextBucket;
            entriesInspected++;
            ref Entry entry = ref _entries[slot];
            if (entry.Active && entry.DueMilliseconds <= nowMilliseconds)
            {
                if (expired >= expirations.Length)
                {
                    truncated = true;
                    return;
                }
                CompactBuffHandle handle = CreateHandle(slot, in entry);
                long due = entry.DueMilliseconds;
                Release(slot);
                expirations[expired++] = new CompactBuffExpiration(handle, due);
            }
            slot = next;
        }
    }

    private int Find(int ownerIndex, uint ownerGeneration, byte kind)
    {
        if ((uint)ownerIndex >= (uint)_ownerHeads.Length || ownerGeneration == 0) return -1;
        for (int slot = _ownerHeads[ownerIndex]; slot >= 0; slot = _entries[slot].NextOwner)
        {
            ref Entry entry = ref _entries[slot];
            if (entry.Active && entry.OwnerGeneration == ownerGeneration && entry.Kind == kind) return slot;
        }
        return -1;
    }

    private int BucketFor(long dueMilliseconds) =>
        (int)((dueMilliseconds / _resolutionMilliseconds) % _bucketHeads.Length);

    private void InsertIntoBucket(int slot, int bucket)
    {
        int head = _bucketHeads[bucket];
        ref Entry entry = ref _entries[slot];
        entry.Bucket = bucket;
        entry.PreviousBucket = -1;
        entry.NextBucket = head;
        if (head >= 0) _entries[head].PreviousBucket = slot;
        _bucketHeads[bucket] = slot;
    }

    private void RemoveFromBucket(int slot)
    {
        ref Entry entry = ref _entries[slot];
        if (entry.Bucket < 0) return;
        if (entry.PreviousBucket >= 0) _entries[entry.PreviousBucket].NextBucket = entry.NextBucket;
        else _bucketHeads[entry.Bucket] = entry.NextBucket;
        if (entry.NextBucket >= 0) _entries[entry.NextBucket].PreviousBucket = entry.PreviousBucket;
        entry.Bucket = -1;
        entry.PreviousBucket = -1;
        entry.NextBucket = -1;
    }

    private void InsertIntoOwner(int slot, int ownerIndex)
    {
        int head = _ownerHeads[ownerIndex];
        ref Entry entry = ref _entries[slot];
        entry.PreviousOwner = -1;
        entry.NextOwner = head;
        if (head >= 0) _entries[head].PreviousOwner = slot;
        _ownerHeads[ownerIndex] = slot;
    }

    private void RemoveFromOwner(int slot)
    {
        ref Entry entry = ref _entries[slot];
        if (entry.PreviousOwner >= 0) _entries[entry.PreviousOwner].NextOwner = entry.NextOwner;
        else if ((uint)entry.OwnerIndex < (uint)_ownerHeads.Length) _ownerHeads[entry.OwnerIndex] = entry.NextOwner;
        if (entry.NextOwner >= 0) _entries[entry.NextOwner].PreviousOwner = entry.PreviousOwner;
        entry.PreviousOwner = -1;
        entry.NextOwner = -1;
    }

    private void Release(int slot)
    {
        ref Entry entry = ref _entries[slot];
        RemoveFromBucket(slot);
        RemoveFromOwner(slot);
        entry.Active = false;
        entry.OwnerIndex = -1;
        entry.OwnerGeneration = 0;
        entry.Kind = 0;
        entry.DueMilliseconds = 0;
        _freeSlots[_freeCount++] = slot;
        _count--;
    }

    private static CompactBuffHandle CreateHandle(int slot, in Entry entry) =>
        new(slot, entry.Generation, entry.OwnerIndex, entry.OwnerGeneration, entry.Kind);
}
