namespace GameSvr.Simulation;

public enum MonsterAiFrequency : byte
{
    EveryTick = 0,
    HundredMilliseconds = 1,
    FiveHundredMilliseconds = 2,
    OneSecond = 3,
    EventDriven = 4
}

public readonly record struct MonsterAiScheduleHandle(int Slot, int Generation, int ObjectId)
{
    public bool IsValid => Slot >= 0 && Generation > 0 && ObjectId > 0;
}

public readonly record struct MonsterAiDispatch(MonsterAiScheduleHandle Handle, MonsterAiFrequency Frequency, long DueMilliseconds);

public sealed class MonsterAiFrequencyScheduler
{
    private struct Entry
    {
        public int ObjectId;
        public int Generation;
        public long Sequence;
        public long DueMilliseconds;
        public MonsterAiFrequency Frequency;
        public int HeapIndex;
        public bool Active;
        public bool InFlight;
        public bool WakePending;
    }

    private readonly Entry[] _entries;
    private readonly int[] _heap;
    private readonly int[] _freeSlots;
    private readonly Dictionary<int, int> _slotsByObjectId;
    private int _heapCount;
    private int _freeCount;
    private long _nextSequence;

    public MonsterAiFrequencyScheduler(int capacity)
    {
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        Capacity = capacity;
        _entries = new Entry[capacity];
        _heap = new int[capacity];
        _freeSlots = new int[capacity];
        _slotsByObjectId = new Dictionary<int, int>(capacity);
        for (var index = 0; index < capacity; index++)
        {
            _entries[index].HeapIndex = -1;
            _freeSlots[index] = capacity - index - 1;
        }
        _freeCount = capacity;
    }

    public int Capacity { get; }
    public int Count => Capacity - _freeCount;
    public int ScheduledCount => _heapCount;

    public bool TryRegister(
        int objectId,
        long nowMilliseconds,
        MonsterAiFrequency frequency,
        long initialDelayMilliseconds,
        out MonsterAiScheduleHandle handle)
    {
        handle = default;
        if (objectId <= 0 || nowMilliseconds < 0 || initialDelayMilliseconds < 0) return false;
        if (_slotsByObjectId.TryGetValue(objectId, out int existingSlot))
        {
            ref Entry existing = ref _entries[existingSlot];
            handle = CreateHandle(existingSlot, in existing);
            return existing.Active;
        }
        if (_freeCount == 0) return false;

        int slot = _freeSlots[--_freeCount];
        ref Entry entry = ref _entries[slot];
        int generation = entry.Generation == int.MaxValue ? 1 : entry.Generation + 1;
        entry = new Entry
        {
            ObjectId = objectId,
            Generation = generation,
            Sequence = ++_nextSequence,
            DueMilliseconds = checked(nowMilliseconds + initialDelayMilliseconds),
            Frequency = frequency,
            HeapIndex = -1,
            Active = true
        };
        _slotsByObjectId.Add(objectId, slot);
        if (frequency != MonsterAiFrequency.EventDriven || initialDelayMilliseconds > 0) HeapInsert(slot);
        handle = CreateHandle(slot, in entry);
        return true;
    }

    public bool TryGetHandle(int objectId, out MonsterAiScheduleHandle handle)
    {
        if (_slotsByObjectId.TryGetValue(objectId, out int slot))
        {
            ref Entry entry = ref _entries[slot];
            if (entry.Active)
            {
                handle = CreateHandle(slot, in entry);
                return true;
            }
        }
        handle = default;
        return false;
    }

    public bool Unregister(MonsterAiScheduleHandle handle)
    {
        if (!TryResolve(handle, out int slot)) return false;
        ref Entry entry = ref _entries[slot];
        if (entry.HeapIndex >= 0) HeapRemoveAt(entry.HeapIndex);
        _slotsByObjectId.Remove(entry.ObjectId);
        int generation = entry.Generation;
        entry = new Entry { Generation = generation, HeapIndex = -1 };
        _freeSlots[_freeCount++] = slot;
        return true;
    }

    public bool Wake(MonsterAiScheduleHandle handle, long nowMilliseconds)
    {
        if (nowMilliseconds < 0 || !TryResolve(handle, out int slot)) return false;
        ref Entry entry = ref _entries[slot];
        if (entry.InFlight)
        {
            entry.WakePending = true;
            return true;
        }
        if (entry.HeapIndex < 0)
        {
            entry.DueMilliseconds = nowMilliseconds;
            HeapInsert(slot);
            return true;
        }
        if (entry.DueMilliseconds <= nowMilliseconds) return true;
        entry.DueMilliseconds = nowMilliseconds;
        HeapMoveUp(entry.HeapIndex);
        return true;
    }

    public bool TryDequeueDue(long nowMilliseconds, out MonsterAiDispatch dispatch)
    {
        if (_heapCount == 0)
        {
            dispatch = default;
            return false;
        }
        int slot = _heap[0];
        ref Entry entry = ref _entries[slot];
        if (entry.DueMilliseconds > nowMilliseconds)
        {
            dispatch = default;
            return false;
        }
        HeapRemoveAt(0);
        entry.InFlight = true;
        dispatch = new MonsterAiDispatch(CreateHandle(slot, in entry), entry.Frequency, entry.DueMilliseconds);
        return true;
    }

    public bool Complete(
        MonsterAiScheduleHandle handle,
        long nowMilliseconds,
        MonsterAiFrequency nextFrequency,
        long nextDelayMilliseconds)
    {
        if (nowMilliseconds < 0 || nextDelayMilliseconds < 0 || !TryResolve(handle, out int slot)) return false;
        ref Entry entry = ref _entries[slot];
        if (!entry.InFlight) return false;
        entry.InFlight = false;
        entry.Frequency = nextFrequency;
        if (entry.WakePending)
        {
            entry.WakePending = false;
            entry.DueMilliseconds = checked(nowMilliseconds + 1);
            HeapInsert(slot);
        }
        else if (nextFrequency != MonsterAiFrequency.EventDriven || nextDelayMilliseconds > 0)
        {
            entry.DueMilliseconds = checked(nowMilliseconds + nextDelayMilliseconds);
            HeapInsert(slot);
        }
        return true;
    }

    public bool Reschedule(
        MonsterAiScheduleHandle handle,
        long nowMilliseconds,
        MonsterAiFrequency frequency,
        long delayMilliseconds)
    {
        if (nowMilliseconds < 0 || delayMilliseconds < 0 || !TryResolve(handle, out int slot)) return false;
        ref Entry entry = ref _entries[slot];
        if (entry.InFlight) return false;
        if (entry.HeapIndex >= 0) HeapRemoveAt(entry.HeapIndex);
        entry.Frequency = frequency;
        entry.DueMilliseconds = checked(nowMilliseconds + delayMilliseconds);
        if (frequency != MonsterAiFrequency.EventDriven || delayMilliseconds > 0) HeapInsert(slot);
        return true;
    }

    public static int CadenceMilliseconds(MonsterAiFrequency frequency, int worldTickMilliseconds = 20)
    {
        if (worldTickMilliseconds <= 0) throw new ArgumentOutOfRangeException(nameof(worldTickMilliseconds));
        return frequency switch
        {
            MonsterAiFrequency.EveryTick => worldTickMilliseconds,
            MonsterAiFrequency.HundredMilliseconds => 100,
            MonsterAiFrequency.FiveHundredMilliseconds => 500,
            MonsterAiFrequency.OneSecond => 1000,
            MonsterAiFrequency.EventDriven => int.MaxValue,
            _ => throw new ArgumentOutOfRangeException(nameof(frequency))
        };
    }

    private bool TryResolve(MonsterAiScheduleHandle handle, out int slot)
    {
        slot = handle.Slot;
        if ((uint)slot >= (uint)_entries.Length) return false;
        ref Entry entry = ref _entries[slot];
        return entry.Active && entry.Generation == handle.Generation && entry.ObjectId == handle.ObjectId;
    }

    private static MonsterAiScheduleHandle CreateHandle(int slot, in Entry entry) =>
        new(slot, entry.Generation, entry.ObjectId);

    private void HeapInsert(int slot)
    {
        ref Entry entry = ref _entries[slot];
        if (entry.HeapIndex >= 0) throw new InvalidOperationException("Entry is already scheduled.");
        int index = _heapCount++;
        _heap[index] = slot;
        entry.HeapIndex = index;
        HeapMoveUp(index);
    }

    private void HeapRemoveAt(int index)
    {
        int removedSlot = _heap[index];
        int lastIndex = --_heapCount;
        _entries[removedSlot].HeapIndex = -1;
        if (index == lastIndex) return;
        int movedSlot = _heap[lastIndex];
        _heap[index] = movedSlot;
        _entries[movedSlot].HeapIndex = index;
        if (index > 0 && CompareSlots(movedSlot, _heap[(index - 1) / 2]) < 0)
            HeapMoveUp(index);
        else
            HeapMoveDown(index);
    }

    private void HeapMoveUp(int index)
    {
        int slot = _heap[index];
        while (index > 0)
        {
            int parent = (index - 1) / 2;
            int parentSlot = _heap[parent];
            if (CompareSlots(slot, parentSlot) >= 0) break;
            _heap[index] = parentSlot;
            _entries[parentSlot].HeapIndex = index;
            index = parent;
        }
        _heap[index] = slot;
        _entries[slot].HeapIndex = index;
    }

    private void HeapMoveDown(int index)
    {
        int slot = _heap[index];
        while (true)
        {
            int left = index * 2 + 1;
            if (left >= _heapCount) break;
            int right = left + 1;
            int child = right < _heapCount && CompareSlots(_heap[right], _heap[left]) < 0 ? right : left;
            int childSlot = _heap[child];
            if (CompareSlots(slot, childSlot) <= 0) break;
            _heap[index] = childSlot;
            _entries[childSlot].HeapIndex = index;
            index = child;
        }
        _heap[index] = slot;
        _entries[slot].HeapIndex = index;
    }

    private int CompareSlots(int leftSlot, int rightSlot)
    {
        ref Entry left = ref _entries[leftSlot];
        ref Entry right = ref _entries[rightSlot];
        int due = left.DueMilliseconds.CompareTo(right.DueMilliseconds);
        return due != 0 ? due : left.Sequence.CompareTo(right.Sequence);
    }
}
