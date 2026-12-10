using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class AutoPlayPathMoveRules
{
    public static IReadOnlyList<AutoPlayPathNode> BuildLegacyPathList(IReadOnlyList<(int X, int Y)> fullPath)
    {
        ArgumentNullException.ThrowIfNull(fullPath);

        if (fullPath.Count <= 1)
            return Array.Empty<AutoPlayPathNode>();

        int edgeCount = fullPath.Count - 1;
        byte[] directions = new byte[edgeCount];
        for (int index = 0; index < edgeCount; index++)
        {
            directions[index] = GetLegacyNextDirection(
                fullPath[index].X,
                fullPath[index].Y,
                fullPath[index + 1].X,
                fullPath[index + 1].Y);
        }

        var result = new List<AutoPlayPathNode>(capacity: Math.Min(fullPath.Count, 16))
        {
            new(fullPath[^1].X, fullPath[^1].Y)
        };

        byte currentDirection = directions[^1];
        for (int edgeIndex = directions.Length - 2; edgeIndex >= 0; edgeIndex--)
        {
            if (currentDirection != directions[edgeIndex])
            {
                (int x, int y) = fullPath[edgeIndex + 2];
                result.Insert(0, new AutoPlayPathNode(x, y));
                currentDirection = directions[edgeIndex];
            }
        }

        (int firstX, int firstY) = fullPath[1];
        if (result[0].X != firstX || result[0].Y != firstY)
            result.Insert(0, new AutoPlayPathNode(firstX, firstY));

        return result;
    }

    public static AutoPlayPathMoveDecision ConsumeNextNode(
        IReadOnlyList<AutoPlayPathNode> pathList,
        int selfX,
        int selfY,
        int currentTargetX,
        int currentTargetY,
        int autoPlayStatus,
        bool autoPlayAutoMove,
        bool hasPickupTarget,
        int pickupX,
        int pickupY,
        Func<int, int, bool> canWalk,
        Func<int, int, bool> mapCanMove,
        Func<int, int, bool> crashMan)
    {
        ArgumentNullException.ThrowIfNull(pathList);
        ArgumentNullException.ThrowIfNull(canWalk);
        ArgumentNullException.ThrowIfNull(mapCanMove);
        ArgumentNullException.ThrowIfNull(crashMan);

        if (pathList.Count == 0)
            return AutoPlayPathMoveDecision.NoPath;

        if (currentTargetX != -1 && (currentTargetX != selfX || currentTargetY != selfY))
            return AutoPlayPathMoveDecision.TargetBusy;

        AutoPlayPathNode head = pathList[0];
        bool clearRemainingPath = autoPlayAutoMove && pathList.Count > 1;

        if (autoPlayStatus is < 1 or > 4)
        {
            return AutoPlayPathMoveDecision.ConsumedWithoutMove(
                head.X,
                head.Y,
                clearRemainingPath,
                "auto-play status outside 1..4");
        }

        if (Math.Abs(selfX - head.X) > 1 || Math.Abs(selfY - head.Y) > 1)
        {
            return AutoPlayPathMoveDecision.ConsumedWithoutMove(
                head.X,
                head.Y,
                clearRemainingPath,
                "path head is not adjacent");
        }

        if (!canWalk(head.X, head.Y))
        {
            return AutoPlayPathMoveDecision.ConsumedWithoutMove(
                head.X,
                head.Y,
                clearRemainingPath,
                "path head cannot walk");
        }

        if (autoPlayStatus == 2 && hasPickupTarget)
        {
            if (Math.Abs(selfX - pickupX) <= 1 && Math.Abs(selfY - pickupY) <= 1)
            {
                return AutoPlayPathMoveDecision.PickupReached(
                    head.X,
                    head.Y,
                    "pickup target is already adjacent");
            }
        }

        AutoPlayPathNode directionTarget = pathList.Count > 2 ? pathList[2] : head;
        byte direction = GetLegacyNextDirection(selfX, selfY, directionTarget.X, directionTarget.Y);
        (int runX, int runY) = StepByLegacyDirection(selfX, selfY, direction, steps: 2);

        if (mapCanMove(runX, runY) && !crashMan(runX, runY))
        {
            return AutoPlayPathMoveDecision.Move(
                AutoPlayPathMoveAction.Run,
                runX,
                runY,
                direction,
                clearRemainingPath,
                "legacy APPathList run target");
        }

        byte walkDirection = GetLegacyNextDirection(selfX, selfY, head.X, head.Y);
        return AutoPlayPathMoveDecision.Move(
            AutoPlayPathMoveAction.Walk,
            head.X,
            head.Y,
            walkDirection,
            clearRemainingPath,
            mapCanMove(runX, runY)
                ? "legacy APPathList run target blocked by actor"
                : "legacy APPathList run target blocked by map");
    }

    public static byte GetLegacyNextDirection(int selfX, int selfY, int targetX, int targetY)
    {
        int flagX = selfX < targetX ? 1 : selfX == targetX ? 0 : -1;
        if (Math.Abs(selfY - targetY) > 2 && selfX >= targetX - 1 && selfX <= targetX + 1)
            flagX = 0;

        int flagY = selfY < targetY ? 1 : selfY == targetY ? 0 : -1;
        if (Math.Abs(selfX - targetX) > 2 && selfY > targetY - 1 && selfY <= targetY + 1)
            flagY = 0;

        return (flagX, flagY) switch
        {
            (0, -1) => Grobal2.DR_UP,
            (1, -1) => Grobal2.DR_UPRIGHT,
            (1, 0) => Grobal2.DR_RIGHT,
            (1, 1) => Grobal2.DR_DOWNRIGHT,
            (0, 1) => Grobal2.DR_DOWN,
            (-1, 1) => Grobal2.DR_DOWNLEFT,
            (-1, 0) => Grobal2.DR_LEFT,
            (-1, -1) => Grobal2.DR_UPLEFT,
            _ => Grobal2.DR_DOWN
        };
    }

    public static (int X, int Y) StepByLegacyDirection(int x, int y, byte direction, int steps = 1)
    {
        for (int i = 0; i < steps; i++)
            (x, y) = MirDirection.StepByDir(x, y, direction, steps: 1);

        return (x, y);
    }

}

public readonly record struct AutoPlayPathNode(int X, int Y);

public readonly record struct AutoPlayPathMoveDecision(
    AutoPlayPathMoveStatus Status,
    AutoPlayPathMoveAction Action,
    int TargetX,
    int TargetY,
    byte Direction,
    bool ConsumedFirstNode,
    bool ShouldClearRemainingPath,
    bool ShouldExitTimer,
    string Message)
{
    public static AutoPlayPathMoveDecision NoPath => new(
        AutoPlayPathMoveStatus.NoPath,
        AutoPlayPathMoveAction.None,
        TargetX: 0,
        TargetY: 0,
        Direction: 0,
        ConsumedFirstNode: false,
        ShouldClearRemainingPath: false,
        ShouldExitTimer: false,
        Message: "path list is empty");

    public static AutoPlayPathMoveDecision TargetBusy => new(
        AutoPlayPathMoveStatus.TargetBusy,
        AutoPlayPathMoveAction.None,
        TargetX: 0,
        TargetY: 0,
        Direction: 0,
        ConsumedFirstNode: false,
        ShouldClearRemainingPath: false,
        ShouldExitTimer: false,
        Message: "legacy target is still pending");

    public static AutoPlayPathMoveDecision ConsumedWithoutMove(
        int targetX,
        int targetY,
        bool shouldClearRemainingPath,
        string message) => new(
            AutoPlayPathMoveStatus.ConsumedWithoutMove,
            AutoPlayPathMoveAction.None,
            targetX,
            targetY,
            Direction: 0,
            ConsumedFirstNode: true,
            shouldClearRemainingPath,
            ShouldExitTimer: false,
            message);

    public static AutoPlayPathMoveDecision PickupReached(int targetX, int targetY, string message) => new(
        AutoPlayPathMoveStatus.PickupReached,
        AutoPlayPathMoveAction.None,
        targetX,
        targetY,
        Direction: 0,
        ConsumedFirstNode: true,
        ShouldClearRemainingPath: false,
        ShouldExitTimer: true,
        message);

    public static AutoPlayPathMoveDecision Move(
        AutoPlayPathMoveAction action,
        int targetX,
        int targetY,
        byte direction,
        bool shouldClearRemainingPath,
        string message) => new(
            AutoPlayPathMoveStatus.Move,
            action,
            targetX,
            targetY,
            direction,
            ConsumedFirstNode: true,
            shouldClearRemainingPath,
            ShouldExitTimer: false,
            message);
}

public enum AutoPlayPathMoveStatus
{
    NoPath = 0,
    TargetBusy = 1,
    ConsumedWithoutMove = 2,
    PickupReached = 3,
    Move = 4
}

public enum AutoPlayPathMoveAction
{
    None = 0,
    Walk = 1,
    Run = 2
}
