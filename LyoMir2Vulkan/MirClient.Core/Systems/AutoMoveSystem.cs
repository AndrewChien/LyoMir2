using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class AutoMoveSystem
{
    private const long PendingTimeoutMs = 1500;
    private const long ReplanCooldownMs = 250;
    private const long BlockedReplanCooldownMs = 1000;
    private const int MaxReplanAttempts = 8;
    private const int DefaultMaxVisitedNodes = 120_000;
    private const int ResolveTargetMaxRadius = 4;

    private List<(int X, int Y)>? _path;
    private int _pathIndex;
    private int _pendingIndex = -1;
    private long _pendingSinceMs;
    private bool _wantsRun;
    private int _requestedX;
    private int _requestedY;
    private int _mapWidth;
    private int _mapHeight;
    private int _maxVisitedNodes = DefaultMaxVisitedNodes;
    private int _replanAttempts;
    private long _lastReplanMs;
    private bool _legacyMouseStep;
    private bool _legacyAutoPlayPathStep;

    public bool Active => _path is { Count: > 1 };

    public bool TryGetPathSnapshot(out IReadOnlyList<(int X, int Y)> path, out int pathIndex)
    {
        if (_path is not { Count: > 1 } p)
        {
            path = Array.Empty<(int X, int Y)>();
            pathIndex = 0;
            return false;
        }

        path = p;
        pathIndex = _pathIndex;
        return true;
    }

    public void Reset() => Cancel();

    public void Cancel()
    {
        _path = null;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _wantsRun = false;
        _requestedX = 0;
        _requestedY = 0;
        _mapWidth = 0;
        _mapHeight = 0;
        _maxVisitedNodes = DefaultMaxVisitedNodes;
        _replanAttempts = 0;
        _lastReplanMs = 0;
        _legacyMouseStep = false;
        _legacyAutoPlayPathStep = false;
    }

    public AutoMoveStartResult TryStart(
        int startX,
        int startY,
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        bool wantsRun,
        int maxVisitedNodes = DefaultMaxVisitedNodes)
    {
        Cancel();

        if (!TryResolveWalkableMoveTarget(
                requestedX,
                requestedY,
                mapWidth,
                mapHeight,
                isWalkable,
                out int targetX,
                out int targetY))
        {
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);
        }

        if (startX == targetX && startY == targetY)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);

        if (!MirPathFinder.TryFindPath(
                startX,
                startY,
                targetX,
                targetY,
                mapWidth,
                mapHeight,
                isWalkable,
                maxVisitedNodes,
                out List<(int X, int Y)> path))
        {
            return new AutoMoveStartResult(AutoMoveStartStatus.PathNotFound, targetX, targetY, Steps: 0);
        }

        if (path.Count <= 1)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);

        _path = path;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _wantsRun = wantsRun;
        _requestedX = requestedX;
        _requestedY = requestedY;
        _mapWidth = mapWidth;
        _mapHeight = mapHeight;
        _maxVisitedNodes = maxVisitedNodes;
        _replanAttempts = 0;
        _lastReplanMs = 0;
        _legacyMouseStep = false;
        _legacyAutoPlayPathStep = false;

        return new AutoMoveStartResult(AutoMoveStartStatus.Started, targetX, targetY, Steps: path.Count - 1);
    }

    public AutoMoveStartResult TryStartLegacyMouseStep(
        int startX,
        int startY,
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        bool wantsRun,
        Func<int, int, bool>? canRunThrough = null,
        int maxVisitedNodes = DefaultMaxVisitedNodes)
    {
        Cancel();
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (mapWidth <= 0 || mapHeight <= 0)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);

        if ((uint)requestedX >= (uint)mapWidth || (uint)requestedY >= (uint)mapHeight)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);

        if (startX == requestedX && startY == requestedY)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, requestedX, requestedY, Steps: 0);

        byte dir = AutoPlayPathMoveRules.GetLegacyNextDirection(startX, startY, requestedX, requestedY);
        (int walkX, int walkY) = MirDirection.StepByDir(startX, startY, dir, steps: 1);
        (int runX, int runY) = MirDirection.StepByDir(startX, startY, dir, steps: 2);

        var stepPath = new List<(int X, int Y)>(capacity: 3)
        {
            (startX, startY)
        };

        bool stepWantsRun = false;
        int distance = Math.Max(Math.Abs(requestedX - startX), Math.Abs(requestedY - startY));
        bool runWalkable = canRunThrough == null
            ? isWalkable(walkX, walkY) && isWalkable(runX, runY)
            : canRunThrough(walkX, walkY) && canRunThrough(runX, runY);

        if (wantsRun && distance >= 2 && runWalkable)
        {
            stepPath.Add((walkX, walkY));
            stepPath.Add((runX, runY));
            stepWantsRun = true;
        }
        else if (isWalkable(walkX, walkY))
        {
            stepPath.Add((walkX, walkY));
        }
        else
        {
            return new AutoMoveStartResult(AutoMoveStartStatus.PathNotFound, walkX, walkY, Steps: 0);
        }

        _path = stepPath;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _wantsRun = stepWantsRun;
        _requestedX = requestedX;
        _requestedY = requestedY;
        _mapWidth = mapWidth;
        _mapHeight = mapHeight;
        _maxVisitedNodes = maxVisitedNodes;
        _replanAttempts = 0;
        _lastReplanMs = 0;
        _legacyMouseStep = true;
        _legacyAutoPlayPathStep = false;

        return new AutoMoveStartResult(AutoMoveStartStatus.Started, stepPath[^1].X, stepPath[^1].Y, Steps: stepPath.Count - 1);
    }

    public AutoMoveStartResult TryStartLegacyAutoPlayPathStep(
        int startX,
        int startY,
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        int autoPlayStatus,
        bool autoPlayAutoMove,
        bool hasPickupTarget,
        int pickupX,
        int pickupY,
        int currentTargetX = -1,
        int currentTargetY = -1,
        Func<int, int, bool>? canWalk = null,
        Func<int, int, bool>? mapCanMove = null,
        Func<int, int, bool>? crashMan = null,
        int maxVisitedNodes = DefaultMaxVisitedNodes,
        bool canNextAction = true,
        bool serverAcceptNextAction = true)
    {
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (currentTargetX != -1 && (currentTargetX != startX || currentTargetY != startY))
            return new AutoMoveStartResult(AutoMoveStartStatus.TargetBusy, currentTargetX, currentTargetY, Steps: 0);

        Cancel();

        if (!TryResolveWalkableMoveTarget(
                requestedX,
                requestedY,
                mapWidth,
                mapHeight,
                isWalkable,
                out int targetX,
                out int targetY))
        {
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);
        }

        if (startX == targetX && startY == targetY)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);

        if (!MirPathFinder.TryFindPath(
                startX,
                startY,
                targetX,
                targetY,
                mapWidth,
                mapHeight,
                isWalkable,
                maxVisitedNodes,
                out List<(int X, int Y)> fullPath))
        {
            return new AutoMoveStartResult(AutoMoveStartStatus.PathNotFound, targetX, targetY, Steps: 0);
        }

        if (fullPath.Count <= 1)
            return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);

        IReadOnlyList<AutoPlayPathNode> pathList = AutoPlayPathMoveRules.BuildLegacyPathList(fullPath);
        AutoPlayPathMoveDecision decision = AutoPlayPathMoveRules.ConsumeNextNode(
            pathList,
            startX,
            startY,
            currentTargetX,
            currentTargetY,
            autoPlayStatus,
            autoPlayAutoMove,
            hasPickupTarget,
            pickupX,
            pickupY,
            canWalk ?? isWalkable,
            mapCanMove ?? isWalkable,
            crashMan ?? ((_, _) => false));

        if (decision.Status != AutoPlayPathMoveStatus.Move)
        {
            AutoMoveStartStatus status = decision.Status switch
            {
                AutoPlayPathMoveStatus.TargetBusy => AutoMoveStartStatus.TargetBusy,
                AutoPlayPathMoveStatus.ConsumedWithoutMove => AutoMoveStartStatus.PathConsumed,
                AutoPlayPathMoveStatus.PickupReached => AutoMoveStartStatus.PickupReached,
                _ => AutoMoveStartStatus.NotStarted
            };

            return new AutoMoveStartResult(
                status,
                status == AutoMoveStartStatus.NotStarted ? targetX : decision.TargetX,
                status == AutoMoveStartStatus.NotStarted ? targetY : decision.TargetY,
                Steps: 0);
        }

        if (!canNextAction || !serverAcceptNextAction)
        {
            return new AutoMoveStartResult(
                AutoMoveStartStatus.ActionBlocked,
                decision.TargetX,
                decision.TargetY,
                Steps: 0);
        }

        var stepPath = new List<(int X, int Y)>(capacity: decision.Action == AutoPlayPathMoveAction.Run ? 3 : 2)
        {
            (startX, startY)
        };

        if (decision.Action == AutoPlayPathMoveAction.Run)
        {
            (int midX, int midY) = AutoPlayPathMoveRules.StepByLegacyDirection(startX, startY, decision.Direction);
            if (!isWalkable(midX, midY) || !isWalkable(decision.TargetX, decision.TargetY))
                return new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);

            stepPath.Add((midX, midY));
        }

        stepPath.Add((decision.TargetX, decision.TargetY));

        _path = stepPath;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _wantsRun = decision.Action == AutoPlayPathMoveAction.Run;
        _requestedX = requestedX;
        _requestedY = requestedY;
        _mapWidth = mapWidth;
        _mapHeight = mapHeight;
        _maxVisitedNodes = maxVisitedNodes;
        _replanAttempts = 0;
        _lastReplanMs = 0;
        _legacyMouseStep = false;
        _legacyAutoPlayPathStep = true;

        return new AutoMoveStartResult(AutoMoveStartStatus.Started, decision.TargetX, decision.TargetY, Steps: stepPath.Count - 1);
    }

    public bool TryGetSendCandidate(
        MirSessionStage stage,
        int curX,
        int curY,
        long nowMs,
        Func<int, int, bool> isWalkable,
        out AutoMoveSendCandidate candidate)
    {
        candidate = default;

        if (_path is not { Count: > 1 })
            return false;

        if (stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
        {
            Cancel();
            return false;
        }

        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (_path is not { Count: > 1 } path)
                return false;

            if ((uint)_pathIndex >= (uint)path.Count)
            {
                Cancel();
                return false;
            }

            if (_pendingIndex >= 0)
            {
                if ((uint)_pendingIndex < (uint)path.Count &&
                    path[_pendingIndex].X == curX &&
                    path[_pendingIndex].Y == curY)
                {
                    _pathIndex = _pendingIndex;
                    _pendingIndex = -1;
                    _pendingSinceMs = 0;
                }
                else
                {
                    if (_pendingSinceMs > 0 && nowMs - _pendingSinceMs > PendingTimeoutMs)
                    {
                        if (_legacyAutoPlayPathStep)
                        {
                            _pendingIndex = -1;
                            _pendingSinceMs = 0;
                            continue;
                        }

                        if (_legacyMouseStep)
                        {
                            Cancel();
                            return false;
                        }

                        if (!TryReplan(curX, curY, nowMs, isWalkable))
                        {
                            if (CanRecoverNormalPath())
                                return false;

                            Cancel();
                            return false;
                        }
                        continue;
                    }

                    return false;
                }
            }

            if (path[_pathIndex].X != curX || path[_pathIndex].Y != curY)
            {
                if (!TryReplan(curX, curY, nowMs, isWalkable))
                {
                    if (CanRecoverNormalPath())
                        return false;

                    Cancel();
                    return false;
                }
                continue;
            }

            if (_pathIndex >= path.Count - 1)
            {
                Cancel();
                return false;
            }

            int nextIndex = _pathIndex + 1;
            (int nextX, int nextY) = path[nextIndex];
            if (!MirDirection.TryGetDirForStep(curX, curY, nextX, nextY, out byte dir))
            {
                if (!TryReplan(curX, curY, nowMs, isWalkable))
                {
                    if (CanRecoverNormalPath())
                        return false;

                    Cancel();
                    return false;
                }
                continue;
            }

            ushort act = Grobal2.CM_WALK;
            int destX = nextX;
            int destY = nextY;
            int pendingIndex = nextIndex;

            if (_wantsRun && nextIndex + 1 < path.Count)
            {
                (int runX, int runY) = path[nextIndex + 1];
                if (MirDirection.TryGetDirForStep(nextX, nextY, runX, runY, out byte runDir) && runDir == dir)
                {
                    act = Grobal2.CM_RUN;
                    destX = runX;
                    destY = runY;
                    pendingIndex = nextIndex + 1;
                }
            }

            if (act == Grobal2.CM_RUN)
            {
                if (!isWalkable(nextX, nextY) || !isWalkable(destX, destY))
                {
                    if (!TryReplan(curX, curY, nowMs, isWalkable))
                    {
                        if (CanRecoverNormalPath())
                            return false;

                        Cancel();
                        return false;
                    }
                    continue;
                }
            }
            else if (!isWalkable(destX, destY))
            {
                if (!TryReplan(curX, curY, nowMs, isWalkable))
                {
                    if (CanRecoverNormalPath())
                        return false;

                    Cancel();
                    return false;
                }
                continue;
            }

            candidate = new AutoMoveSendCandidate(act, destX, destY, dir, pendingIndex);
            return true;
        }

        Cancel();
        return false;
    }

    public void CommitSend(int pendingIndex, long nowMs)
    {
        if (_path == null)
            return;

        _pendingIndex = pendingIndex;
        _pendingSinceMs = nowMs;
    }

    public bool TryRecalculateAfterMoveFail(
        int startX,
        int startY,
        Func<int, int, bool> isWalkable,
        out AutoMoveStartResult result)
    {
        ArgumentNullException.ThrowIfNull(isWalkable);
        result = new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);

        if (_path is not { Count: > 1 })
            return false;

        if (_legacyMouseStep || _legacyAutoPlayPathStep)
        {
            Cancel();
            return false;
        }

        int requestedX = _requestedX;
        int requestedY = _requestedY;
        int mapWidth = _mapWidth;
        int mapHeight = _mapHeight;
        bool wantsRun = _wantsRun;
        int maxVisitedNodes = _maxVisitedNodes;

        if (requestedX <= 0 || requestedY <= 0 || mapWidth <= 0 || mapHeight <= 0)
        {
            Cancel();
            return false;
        }

        if (!TryResolveWalkableMoveTarget(
                requestedX,
                requestedY,
                mapWidth,
                mapHeight,
                isWalkable,
                out int targetX,
                out int targetY))
        {
            MarkWaitingForReplanRetry();
            result = new AutoMoveStartResult(AutoMoveStartStatus.PathNotFound, requestedX, requestedY, Steps: 0);
            return false;
        }

        if (startX == targetX && startY == targetY)
        {
            Cancel();
            result = new AutoMoveStartResult(AutoMoveStartStatus.NotStarted, targetX, targetY, Steps: 0);
            return false;
        }

        if (!MirPathFinder.TryFindPath(
                startX,
                startY,
                targetX,
                targetY,
                mapWidth,
                mapHeight,
                isWalkable,
                maxVisitedNodes,
                out List<(int X, int Y)> path) ||
            path.Count <= 1)
        {
            MarkWaitingForReplanRetry();
            result = new AutoMoveStartResult(AutoMoveStartStatus.PathNotFound, targetX, targetY, Steps: 0);
            return false;
        }

        _path = path;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _wantsRun = wantsRun;
        _requestedX = requestedX;
        _requestedY = requestedY;
        _mapWidth = mapWidth;
        _mapHeight = mapHeight;
        _maxVisitedNodes = maxVisitedNodes;
        _replanAttempts = 0;
        _lastReplanMs = 0;
        _legacyMouseStep = false;
        _legacyAutoPlayPathStep = false;

        result = new AutoMoveStartResult(AutoMoveStartStatus.Started, targetX, targetY, Steps: path.Count - 1);
        return true;
    }

    private bool CanRecoverNormalPath() =>
        !_legacyMouseStep &&
        !_legacyAutoPlayPathStep &&
        _path is { Count: > 1 } &&
        _requestedX > 0 &&
        _requestedY > 0 &&
        _mapWidth > 0 &&
        _mapHeight > 0;

    private void MarkWaitingForReplanRetry()
    {
        if (!CanRecoverNormalPath())
            return;

        _pendingIndex = -1;
        _pendingSinceMs = 0;
    }

    private bool TryReplan(int curX, int curY, long nowMs, Func<int, int, bool> isWalkable)
    {
        if (_legacyMouseStep || _legacyAutoPlayPathStep)
            return false;

        if (_mapWidth <= 0 || _mapHeight <= 0)
            return false;

        if (_lastReplanMs > 0 && nowMs - _lastReplanMs < ReplanCooldownMs)
            return false;

        if (_replanAttempts >= MaxReplanAttempts)
        {
            if (_lastReplanMs > 0 && nowMs - _lastReplanMs < BlockedReplanCooldownMs)
                return false;

            _replanAttempts = 0;
        }

        _lastReplanMs = nowMs;
        _replanAttempts++;

        if (!TryResolveWalkableMoveTarget(
                _requestedX,
                _requestedY,
                _mapWidth,
                _mapHeight,
                isWalkable,
                out int targetX,
                out int targetY))
        {
            return false;
        }

        if (!MirPathFinder.TryFindPath(
                curX,
                curY,
                targetX,
                targetY,
                _mapWidth,
                _mapHeight,
                isWalkable,
                _maxVisitedNodes,
                out List<(int X, int Y)> path))
        {
            return false;
        }

        if (path.Count <= 1)
            return false;

        _path = path;
        _pathIndex = 0;
        _pendingIndex = -1;
        _pendingSinceMs = 0;
        _replanAttempts = 0;
        return true;
    }

    private static bool TryResolveWalkableMoveTarget(
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        out int targetX,
        out int targetY)
    {
        targetX = requestedX;
        targetY = requestedY;

        if (mapWidth <= 0 || mapHeight <= 0)
            return false;

        if ((uint)requestedX >= (uint)mapWidth || (uint)requestedY >= (uint)mapHeight)
            return false;

        if (isWalkable(requestedX, requestedY))
            return true;

        for (int r = 1; r <= ResolveTargetMaxRadius; r++)
        {
            int x0 = Math.Max(0, requestedX - r);
            int x1 = Math.Min(mapWidth - 1, requestedX + r);
            int y0 = Math.Max(0, requestedY - r);
            int y1 = Math.Min(mapHeight - 1, requestedY + r);

            for (int y = y0; y <= y1; y++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    if (Math.Abs(x - requestedX) != r && Math.Abs(y - requestedY) != r)
                        continue;

                    if (!isWalkable(x, y))
                        continue;

                    targetX = x;
                    targetY = y;
                    return true;
                }
            }
        }

        return false;
    }

    public enum AutoMoveStartStatus
    {
        NotStarted,
        Started,
        PathNotFound,
        TargetBusy,
        PathConsumed,
        PickupReached,
        ActionBlocked
    }

    public readonly record struct AutoMoveStartResult(AutoMoveStartStatus Status, int TargetX, int TargetY, int Steps);

    public readonly record struct AutoMoveSendCandidate(ushort Act, int X, int Y, byte Dir, int PendingIndex);
}
