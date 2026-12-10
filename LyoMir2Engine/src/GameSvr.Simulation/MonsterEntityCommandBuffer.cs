namespace GameSvr.Simulation;

public sealed class MonsterEntityCommandBuffer
{
    private readonly MonsterStructuralCommand[] _commands;
    private int _count;

    public MonsterEntityCommandBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _commands = new MonsterStructuralCommand[capacity];
    }

    public int Count => _count;

    public int Capacity => _commands.Length;

    public long RejectedCount { get; private set; }

    public bool TrySpawn(in MonsterSpawn spawn) => TryAdd(MonsterStructuralCommand.Spawn(spawn));

    public bool TryDestroy(EntityId entity) => TryAdd(MonsterStructuralCommand.Destroy(entity));

    internal ReadOnlySpan<MonsterStructuralCommand> Commands => _commands.AsSpan(0, _count);

    internal void Clear()
    {
        _commands.AsSpan(0, _count).Clear();
        _count = 0;
    }

    private bool TryAdd(in MonsterStructuralCommand command)
    {
        if (_count >= _commands.Length)
        {
            RejectedCount++;
            return false;
        }

        _commands[_count++] = command;
        return true;
    }
}

internal enum MonsterStructuralCommandKind : byte
{
    Spawn = 1,
    Destroy = 2
}

internal readonly record struct MonsterStructuralCommand(
    MonsterStructuralCommandKind Kind,
    MonsterSpawn SpawnData,
    EntityId Entity)
{
    public static MonsterStructuralCommand Spawn(in MonsterSpawn spawn) =>
        new(MonsterStructuralCommandKind.Spawn, spawn, EntityId.Invalid);

    public static MonsterStructuralCommand Destroy(EntityId entity) =>
        new(MonsterStructuralCommandKind.Destroy, default, entity);
}

public readonly record struct StructuralPlaybackResult(int Applied, int Rejected);
