using Robot.Core;

namespace RobotSvr.Host;

public sealed record RobotReplayFrame(
    long Tick,
    RobotSelfState Self,
    RobotVisibleActor[]? Actors,
    RobotVisibleItem[]? Items)
{
    public RobotObservation ToObservation() =>
        new(Tick, Self, Actors ?? [], Items ?? []);
}

public readonly record struct RobotCommandFrame(
    long Tick,
    RobotDecisionKind Kind,
    int TargetObjectId,
    int DestinationX,
    int DestinationY,
    int InventorySlot);

public readonly record struct RobotReplaySummary(
    long FrameCount,
    long DecisionCount,
    string Sha256);