namespace GameSvr.Simulation;

public enum HighVolumeEntityKind : byte
{
    GroundItem = 1,
    MagicEffect = 2
}

public readonly record struct HighVolumeEntityKey(HighVolumeEntityKind Kind, int ExternalObjectId);

public struct HighVolumeIdentityComponent
{
    public EntityId Entity;
    public HighVolumeEntityKind Kind;
    public int ExternalObjectId;
}

public struct GroundItemComponent
{
    public ushort Looks;
    public byte AnimationCount;
    public byte Flags;
    public int Reserved;
    public int Count;
    public int CanPickUpTick;
    public int PickupMode;
    public int PickupReleaseTick;
    public int OwnerObjectId;
}

public struct MagicEffectComponent
{
    public int EventType;
    public int EventParameter;
    public int Damage;
    public int OpenStartTick;
    public int ContinueTime;
    public int CloseTick;
    public int RunStartTick;
    public int RunInterval;
    public int OwnerObjectId;
    public uint Flags;
}

public readonly struct ActiveHighVolumeEntityTag;

public readonly record struct HighVolumeEntityProjection(
    HighVolumeEntityKey Key,
    TransformComponent Transform,
    GroundItemComponent GroundItem,
    MagicEffectComponent MagicEffect)
{
    public SpatialLayer SpatialLayer => Key.Kind switch
    {
        HighVolumeEntityKind.GroundItem => SpatialLayer.GroundItem,
        HighVolumeEntityKind.MagicEffect => SpatialLayer.MagicEffect,
        _ => SpatialLayer.None
    };
}

public readonly record struct HighVolumeEntitySnapshot(
    HighVolumeIdentityComponent Identity,
    TransformComponent Transform,
    GroundItemComponent GroundItem,
    MagicEffectComponent MagicEffect);
