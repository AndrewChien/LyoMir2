namespace Robot.Core;

public struct RobotBlackboard
{
    public RobotBlackboard(uint randomState)
    {
        RandomState = randomState == 0 ? 0x9E3779B9u : randomState;
    }

    public int TargetActorId { get; set; }

    public bool HasUsedHealthItem { get; set; }

    public long LastHealthItemTick { get; set; }

    public long LastWanderTick { get; set; }

    public int WanderX { get; set; }

    public int WanderY { get; set; }

    public uint RandomState { get; set; }

    public RobotBehaviorState CurrentState { get; set; }

    public RobotBehaviorState PreviousState { get; set; }

    public long StateEnteredTick { get; set; }

    public long StateTransitionCount { get; set; }

    public long DecisionSequence { get; set; }

    internal uint NextRandom(IRobotRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        uint state = RandomState;
        uint value = random.NextUInt32(ref state);
        RandomState = state;
        return value;
    }
}