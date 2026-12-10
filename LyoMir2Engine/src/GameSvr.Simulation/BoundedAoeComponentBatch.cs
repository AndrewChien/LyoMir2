namespace GameSvr.Simulation;

[Flags]
public enum AoeComponentFlags : byte
{
    None = 0,
    Dead = 1 << 0,
    Ghost = 1 << 1,
    StickMode = 1 << 2
}

public readonly record struct AoeComponentSnapshot(
    EntityId Entity,
    int ExternalObjectId,
    int X,
    int Y,
    int CurrentHealth,
    int MaximumHealth,
    int PhysicalDefense,
    int MagicDefense,
    byte Race,
    byte LifeAttribute,
    AoeComponentFlags Flags);

/// <summary>
/// Fixed-capacity structure-of-arrays batch used by area effects. Spatial candidates are copied once,
/// then hot position, health, defense and classification components are traversed contiguously.
/// </summary>
public sealed class BoundedAoeComponentBatch
{
    private readonly EntityId[] _entities;
    private readonly int[] _externalObjectIds;
    private readonly int[] _x;
    private readonly int[] _y;
    private readonly int[] _currentHealth;
    private readonly int[] _maximumHealth;
    private readonly int[] _physicalDefense;
    private readonly int[] _magicDefense;
    private readonly byte[] _race;
    private readonly byte[] _lifeAttribute;
    private readonly AoeComponentFlags[] _flags;
    private readonly int[] _computedPower;

    public BoundedAoeComponentBatch(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _entities = new EntityId[capacity];
        _externalObjectIds = new int[capacity];
        _x = new int[capacity];
        _y = new int[capacity];
        _currentHealth = new int[capacity];
        _maximumHealth = new int[capacity];
        _physicalDefense = new int[capacity];
        _magicDefense = new int[capacity];
        _race = new byte[capacity];
        _lifeAttribute = new byte[capacity];
        _flags = new AoeComponentFlags[capacity];
        _computedPower = new int[capacity];
    }

    public int Capacity => _entities.Length;
    public int Count { get; private set; }
    public ReadOnlySpan<EntityId> Entities => _entities.AsSpan(0, Count);
    public ReadOnlySpan<int> ExternalObjectIds => _externalObjectIds.AsSpan(0, Count);
    public ReadOnlySpan<int> X => _x.AsSpan(0, Count);
    public ReadOnlySpan<int> Y => _y.AsSpan(0, Count);
    public ReadOnlySpan<int> CurrentHealth => _currentHealth.AsSpan(0, Count);
    public ReadOnlySpan<int> MaximumHealth => _maximumHealth.AsSpan(0, Count);
    public ReadOnlySpan<int> PhysicalDefense => _physicalDefense.AsSpan(0, Count);
    public ReadOnlySpan<int> MagicDefense => _magicDefense.AsSpan(0, Count);
    public ReadOnlySpan<byte> Race => _race.AsSpan(0, Count);
    public ReadOnlySpan<byte> LifeAttribute => _lifeAttribute.AsSpan(0, Count);
    public ReadOnlySpan<AoeComponentFlags> Flags => _flags.AsSpan(0, Count);
    public ReadOnlySpan<int> ComputedPower => _computedPower.AsSpan(0, Count);

    public bool TryAdd(in AoeComponentSnapshot snapshot)
    {
        int index = Count;
        if ((uint)index >= (uint)_entities.Length)
        {
            return false;
        }
        _entities[index] = snapshot.Entity;
        _externalObjectIds[index] = snapshot.ExternalObjectId;
        _x[index] = snapshot.X;
        _y[index] = snapshot.Y;
        _currentHealth[index] = snapshot.CurrentHealth;
        _maximumHealth[index] = snapshot.MaximumHealth;
        _physicalDefense[index] = snapshot.PhysicalDefense;
        _magicDefense[index] = snapshot.MagicDefense;
        _race[index] = snapshot.Race;
        _lifeAttribute[index] = snapshot.LifeAttribute;
        _flags[index] = snapshot.Flags;
        _computedPower[index] = 0;
        Count = index + 1;
        return true;
    }

    public void PrepareUniformPower(int power)
    {
        _computedPower.AsSpan(0, Count).Fill(Math.Max(0, power));
    }

    public void PrepareUndeadScaledPower(int power, byte undeadLifeAttribute, int livingDivisor)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(livingDivisor);
        int safePower = Math.Max(0, power);
        for (int i = 0; i < Count; i++)
        {
            _computedPower[i] = _lifeAttribute[i] == undeadLifeAttribute
                ? safePower
                : safePower / livingDivisor;
        }
    }

    public void Clear()
    {
        _entities.AsSpan(0, Count).Clear();
        Count = 0;
    }
}
