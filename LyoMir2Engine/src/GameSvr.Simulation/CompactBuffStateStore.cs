namespace GameSvr.Simulation;

public sealed class CompactBuffStateStore
{
    public const int StatusKindCount = 12;
    public const int AbilityKindCount = 6;

    private readonly int[] _externalObjectIds;
    private readonly uint[] _generations;
    private readonly bool[] _active;
    private readonly ushort[] _statusTimes;
    private readonly int[] _statusTicks;
    private readonly ushort[] _abilityValues;
    private readonly int[] _abilityTimeoutTicks;
    private readonly int[] _poisoningTicks;
    private readonly byte[] _greenPoisoningPoints;

    public CompactBuffStateStore(int maxOwners)
    {
        if (maxOwners <= 0) throw new ArgumentOutOfRangeException(nameof(maxOwners));
        _externalObjectIds = new int[maxOwners];
        _generations = new uint[maxOwners];
        _active = new bool[maxOwners];
        _statusTimes = new ushort[checked(maxOwners * StatusKindCount)];
        _statusTicks = new int[checked(maxOwners * StatusKindCount)];
        _abilityValues = new ushort[checked(maxOwners * AbilityKindCount)];
        _abilityTimeoutTicks = new int[checked(maxOwners * AbilityKindCount)];
        _poisoningTicks = new int[maxOwners];
        _greenPoisoningPoints = new byte[maxOwners];
    }

    public int Capacity => _active.Length;

    public int AliveCount { get; private set; }

    public bool IsAlive(EntityId owner, int externalObjectId) =>
        owner.IsValid && externalObjectId > 0 &&
        (uint)owner.Index < (uint)_active.Length &&
        _active[owner.Index] && _generations[owner.Index] == owner.Generation &&
        _externalObjectIds[owner.Index] == externalObjectId;

    public bool TryCommit(
        EntityId owner,
        int externalObjectId,
        ReadOnlySpan<ushort> statusTimes,
        ReadOnlySpan<int> statusTicks,
        ReadOnlySpan<ushort> abilityValues,
        ReadOnlySpan<int> abilityTimeoutTicks,
        int poisoningTick,
        byte greenPoisoningPoint)
    {
        if (!CanAccess(owner, externalObjectId, statusTimes.Length, statusTicks.Length,
                abilityValues.Length, abilityTimeoutTicks.Length))
        {
            return false;
        }

        int index = owner.Index;
        if (_active[index] && (_generations[index] != owner.Generation ||
                              _externalObjectIds[index] != externalObjectId))
        {
            return false;
        }

        if (!_active[index])
        {
            _active[index] = true;
            _generations[index] = owner.Generation;
            _externalObjectIds[index] = externalObjectId;
            AliveCount++;
        }

        statusTimes.CopyTo(_statusTimes.AsSpan(StatusOffset(index), StatusKindCount));
        statusTicks.CopyTo(_statusTicks.AsSpan(StatusOffset(index), StatusKindCount));
        abilityValues.CopyTo(_abilityValues.AsSpan(AbilityOffset(index), AbilityKindCount));
        abilityTimeoutTicks.CopyTo(_abilityTimeoutTicks.AsSpan(AbilityOffset(index), AbilityKindCount));
        _poisoningTicks[index] = poisoningTick;
        _greenPoisoningPoints[index] = greenPoisoningPoint;
        return true;
    }

    public bool TryHydrate(
        EntityId owner,
        int externalObjectId,
        Span<ushort> statusTimes,
        Span<int> statusTicks,
        Span<ushort> abilityValues,
        Span<int> abilityTimeoutTicks,
        out int poisoningTick,
        out byte greenPoisoningPoint)
    {
        if (!IsAlive(owner, externalObjectId) ||
            statusTimes.Length != StatusKindCount || statusTicks.Length != StatusKindCount ||
            abilityValues.Length != AbilityKindCount || abilityTimeoutTicks.Length != AbilityKindCount)
        {
            poisoningTick = 0;
            greenPoisoningPoint = 0;
            return false;
        }

        int index = owner.Index;
        _statusTimes.AsSpan(StatusOffset(index), StatusKindCount).CopyTo(statusTimes);
        _statusTicks.AsSpan(StatusOffset(index), StatusKindCount).CopyTo(statusTicks);
        _abilityValues.AsSpan(AbilityOffset(index), AbilityKindCount).CopyTo(abilityValues);
        _abilityTimeoutTicks.AsSpan(AbilityOffset(index), AbilityKindCount).CopyTo(abilityTimeoutTicks);
        poisoningTick = _poisoningTicks[index];
        greenPoisoningPoint = _greenPoisoningPoints[index];
        return true;
    }

    public bool TryRemove(EntityId owner, int externalObjectId)
    {
        if (!IsAlive(owner, externalObjectId)) return false;
        int index = owner.Index;
        _active[index] = false;
        _externalObjectIds[index] = 0;
        _generations[index] = 0;
        _statusTimes.AsSpan(StatusOffset(index), StatusKindCount).Clear();
        _statusTicks.AsSpan(StatusOffset(index), StatusKindCount).Clear();
        _abilityValues.AsSpan(AbilityOffset(index), AbilityKindCount).Clear();
        _abilityTimeoutTicks.AsSpan(AbilityOffset(index), AbilityKindCount).Clear();
        _poisoningTicks[index] = 0;
        _greenPoisoningPoints[index] = 0;
        AliveCount--;
        return true;
    }

    public ulong ComputeStateHash()
    {
        var hash = 14695981039346656037UL;
        for (var index = 0; index < _active.Length; index++)
        {
            if (!_active[index]) continue;
            Add(ref hash, index);
            Add(ref hash, _generations[index]);
            Add(ref hash, _externalObjectIds[index]);
            int statusOffset = StatusOffset(index);
            for (var kind = 0; kind < StatusKindCount; kind++)
            {
                Add(ref hash, _statusTimes[statusOffset + kind]);
                Add(ref hash, _statusTicks[statusOffset + kind]);
            }
            int abilityOffset = AbilityOffset(index);
            for (var kind = 0; kind < AbilityKindCount; kind++)
            {
                Add(ref hash, _abilityValues[abilityOffset + kind]);
                Add(ref hash, _abilityTimeoutTicks[abilityOffset + kind]);
            }
            Add(ref hash, _poisoningTicks[index]);
            Add(ref hash, _greenPoisoningPoints[index]);
        }
        return hash;
    }

    private bool CanAccess(
        EntityId owner,
        int externalObjectId,
        int statusTimeCount,
        int statusTickCount,
        int abilityValueCount,
        int abilityTimeoutCount) =>
        owner.IsValid && externalObjectId > 0 && (uint)owner.Index < (uint)_active.Length &&
        statusTimeCount == StatusKindCount && statusTickCount == StatusKindCount &&
        abilityValueCount == AbilityKindCount && abilityTimeoutCount == AbilityKindCount;

    private static int StatusOffset(int ownerIndex) => ownerIndex * StatusKindCount;

    private static int AbilityOffset(int ownerIndex) => ownerIndex * AbilityKindCount;

    private static void Add(ref ulong hash, int value) => Add(ref hash, unchecked((uint)value));

    private static void Add(ref ulong hash, uint value)
    {
        hash ^= value;
        hash *= 1099511628211UL;
    }
}
