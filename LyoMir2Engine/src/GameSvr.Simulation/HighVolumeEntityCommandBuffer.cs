namespace GameSvr.Simulation;

public sealed class HighVolumeEntityCommandBuffer
{
    private readonly HighVolumeStructuralCommand[] _commands;
    private int _count;

    public HighVolumeEntityCommandBuffer(int capacity)
    {
        if (capacity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(capacity));
        }

        _commands = new HighVolumeStructuralCommand[capacity];
    }

    public int Count => _count;

    public int Capacity => _commands.Length;

    public long RejectedCount { get; private set; }

    public bool TryUpsert(in HighVolumeEntityProjection projection) =>
        TryAdd(HighVolumeStructuralCommand.Upsert(projection));

    public bool TryDestroy(HighVolumeEntityKey key) =>
        TryAdd(HighVolumeStructuralCommand.Destroy(key));

    internal ReadOnlySpan<HighVolumeStructuralCommand> Commands => _commands.AsSpan(0, _count);

    internal void Clear()
    {
        _commands.AsSpan(0, _count).Clear();
        _count = 0;
    }

    private bool TryAdd(in HighVolumeStructuralCommand command)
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

internal enum HighVolumeStructuralCommandKind : byte
{
    Upsert = 1,
    Destroy = 2
}

internal readonly record struct HighVolumeStructuralCommand(
    HighVolumeStructuralCommandKind Kind,
    HighVolumeEntityProjection Projection,
    HighVolumeEntityKey Key)
{
    public static HighVolumeStructuralCommand Upsert(in HighVolumeEntityProjection projection) =>
        new(HighVolumeStructuralCommandKind.Upsert, projection, projection.Key);

    public static HighVolumeStructuralCommand Destroy(HighVolumeEntityKey key) =>
        new(HighVolumeStructuralCommandKind.Destroy, default, key);
}