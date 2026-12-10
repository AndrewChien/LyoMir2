namespace Robot.Core;

public interface IRobotBehavior
{
    RobotDecision Decide(in RobotObservation observation, ref RobotBlackboard blackboard);
}