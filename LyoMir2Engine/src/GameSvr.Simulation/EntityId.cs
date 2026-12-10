namespace GameSvr.Simulation;

/// <summary>
/// Stable ECS handle. Index locates the slot and Generation rejects stale handles after slot reuse.
/// Generation zero is reserved so the default value is always invalid.
/// </summary>
public readonly record struct EntityId(int Index, uint Generation)
{
    public static EntityId Invalid => default;

    public bool IsValid => Index >= 0 && Generation != 0;

    public ulong Packed => ((ulong)Generation << 32) | unchecked((uint)Index);

    public override string ToString() => IsValid ? $"{Index}:{Generation}" : "Invalid";
}