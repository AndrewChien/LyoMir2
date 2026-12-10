using Robot.Core;

namespace Robot.GameSvrAdapter;

/// <summary>
/// GameSvr 世界/ECS 投影的只读感知快照。所有内存由宿主持有，并在单次决策期间保持稳定。
/// </summary>
public readonly record struct GameSvrRobotPerceptionSnapshot(
    long Tick,
    RobotSelfState Self,
    RobotMapSummary Map,
    ReadOnlyMemory<RobotVisibleActor> VisibleActors,
    ReadOnlyMemory<RobotVisibleItem> VisibleGroundItems,
    ReadOnlyMemory<RobotSkillSummary> Skills,
    ReadOnlyMemory<RobotInventoryItemSummary> InventoryItems,
    ReadOnlyMemory<RobotTaskSummary> Tasks,
    RobotDirective Directive = default) : IRobotPerception;

/// <summary>
/// GameSvr 的有界世界输入队列边界。实现必须把真人输入与机器人意图写入同一个队列。
/// </summary>
public interface IGameSvrRobotInputQueue
{
    bool TryEnqueue(RobotIdentity identity, in RobotCommand command);
}

/// <summary>
/// 将共享核心命令写入 GameSvr 世界输入队列，并原样传播队列背压。
/// </summary>
public sealed class GameSvrRobotCommandSink : IRobotCommandSink
{
    private readonly RobotIdentity _identity;
    private readonly IGameSvrRobotInputQueue _queue;

    public GameSvrRobotCommandSink(RobotIdentity identity, IGameSvrRobotInputQueue queue)
    {
        _identity = identity;
        _queue = queue ?? throw new ArgumentNullException(nameof(queue));
    }

    public bool TrySubmit(in RobotCommand command)
    {
        return RobotCommandSemantics.IsWellFormed(command) &&
            _queue.TryEnqueue(_identity, command);
    }
}

public readonly record struct GameSvrRobotDecisionResult(RobotCoreDecisionResult Core)
{
    public GameSvrRobotDecisionResult(
        GameSvrRobotCommand decision,
        bool hasCommand,
        RobotCommand command)
        : this(new RobotCoreDecisionResult(
            new RobotDecision(
                decision.Kind,
                decision.TargetRuntimeId,
                decision.X,
                decision.Y,
                decision.BagSlot),
            hasCommand,
            command))
    {
    }

    public GameSvrRobotCommand Decision => GameSvrRobotCommand.FromDecision(Core.Decision);

    public bool HasCommand => Core.HasCommand;

    public RobotCommand Command => Core.Command;
}
