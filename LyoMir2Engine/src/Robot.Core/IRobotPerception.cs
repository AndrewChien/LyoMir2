namespace Robot.Core;

[Flags]
public enum RobotMapCapabilities
{
    None = 0,
    AllowsCombat = 1 << 0,
    AllowsItemUse = 1 << 1,
    AllowsTownReturn = 1 << 2,
    IsSafeZone = 1 << 3
}

public readonly record struct RobotMapSummary(
    int MapId,
    int InstanceId,
    int Width,
    int Height,
    RobotMapCapabilities Capabilities);

[Flags]
public enum RobotSkillCapabilities
{
    None = 0,
    Attack = 1 << 0,
    Heal = 1 << 1,
    Buff = 1 << 2,
    Movement = 1 << 3,
    Area = 1 << 4
}

public readonly record struct RobotSkillSummary(
    int SkillId,
    int Level,
    int Range,
    int ManaCost,
    long ReadyAtTick,
    RobotSkillCapabilities Capabilities);

[Flags]
public enum RobotItemCapabilities
{
    None = 0,
    Usable = 1 << 0,
    Equipable = 1 << 1,
    Consumable = 1 << 2,
    Quest = 1 << 3,
    TownReturn = 1 << 4
}

public readonly record struct RobotInventoryItemSummary(
    int RuntimeId,
    int TemplateId,
    int Slot,
    int Count,
    RobotItemCapabilities Capabilities);

public enum RobotTaskState
{
    Unknown = 0,
    Available = 1,
    Active = 2,
    ReadyToTurnIn = 3,
    Completed = 4,
    Failed = 5
}

public readonly record struct RobotTaskSummary(
    int TaskId,
    RobotTaskState State,
    int Progress,
    int Goal,
    int TargetEntityId);

/// <summary>
/// Synchronous, host-independent view of everything the behavior core may perceive.
/// Implementations own the backing memory and must keep it stable for the duration of a decision call.
/// </summary>
public interface IRobotPerception
{
    long Tick { get; }

    RobotSelfState Self { get; }

    RobotMapSummary Map { get; }

    ReadOnlyMemory<RobotVisibleActor> VisibleActors { get; }

    ReadOnlyMemory<RobotVisibleItem> VisibleGroundItems { get; }

    ReadOnlyMemory<RobotSkillSummary> Skills { get; }

    ReadOnlyMemory<RobotInventoryItemSummary> InventoryItems { get; }

    RobotDirective Directive => default;

    ReadOnlyMemory<RobotTaskSummary> Tasks { get; }
}

public readonly record struct RobotPerceptionSnapshot(
    long Tick,
    RobotSelfState Self,
    RobotMapSummary Map,
    ReadOnlyMemory<RobotVisibleActor> VisibleActors,
    ReadOnlyMemory<RobotVisibleItem> VisibleGroundItems,
    ReadOnlyMemory<RobotSkillSummary> Skills,
    ReadOnlyMemory<RobotInventoryItemSummary> InventoryItems,
    ReadOnlyMemory<RobotTaskSummary> Tasks,
    RobotDirective Directive = default) : IRobotPerception
{
    public RobotObservation ToBehaviorObservation()
    {
        return new RobotObservation(Tick, Self, VisibleActors, VisibleGroundItems, Directive);
    }

    public static RobotPerceptionSnapshot Capture(IRobotPerception perception)
    {
        ArgumentNullException.ThrowIfNull(perception);
        return new RobotPerceptionSnapshot(
            perception.Tick,
            perception.Self,
            perception.Map,
            Copy(perception.VisibleActors),
            Copy(perception.VisibleGroundItems),
            Copy(perception.Skills),
            Copy(perception.InventoryItems),
            Copy(perception.Tasks),
            perception.Directive);
    }

    private static ReadOnlyMemory<T> Copy<T>(ReadOnlyMemory<T> source)
    {
        return source.IsEmpty ? ReadOnlyMemory<T>.Empty : source.ToArray();
    }
}

public static class RobotPerceptionExtensions
{
    public static RobotObservation ToBehaviorObservation(this IRobotPerception perception)
    {
        ArgumentNullException.ThrowIfNull(perception);
        return new RobotObservation(
            perception.Tick,
            perception.Self,
            perception.VisibleActors,
            perception.VisibleGroundItems,
            perception.Directive);
    }
}
