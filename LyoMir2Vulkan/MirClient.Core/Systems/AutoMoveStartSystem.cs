using MirClient.Core.World;

namespace MirClient.Core.Systems;

public sealed class AutoMoveStartSystem
{
    private readonly AutoMoveSystem _autoMove;
    private readonly AutoMoveSendSystem _autoMoveSend;
    private readonly Action<string>? _log;

    public AutoMoveStartSystem(AutoMoveSystem autoMove, AutoMoveSendSystem autoMoveSend, Action<string>? log = null)
    {
        _autoMove = autoMove ?? throw new ArgumentNullException(nameof(autoMove));
        _autoMoveSend = autoMoveSend ?? throw new ArgumentNullException(nameof(autoMoveSend));
        _log = log;
    }

    public bool TryStartAutoMove(
        MirSessionStage stage,
        bool mapLoaded,
        MirWorldState world,
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        bool wantsRun,
        long nowMs,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return false;

        if (!mapLoaded || !world.MapCenterSet)
            return false;

        int startX = world.MapCenterX;
        int startY = world.MapCenterY;

        AutoMoveSystem.AutoMoveStartResult result = _autoMove.TryStart(
            startX,
            startY,
            requestedX: requestedX,
            requestedY: requestedY,
            mapWidth: mapWidth,
            mapHeight: mapHeight,
            isWalkable: isWalkable,
            wantsRun: wantsRun);

        if (result.Status == AutoMoveSystem.AutoMoveStartStatus.PathNotFound)
        {
            _log?.Invoke($"[move] path not found ({startX},{startY} -> {result.TargetX},{result.TargetY})");
            return false;
        }

        if (result.Status != AutoMoveSystem.AutoMoveStartStatus.Started)
            return false;

        _log?.Invoke($"[move] {(wantsRun ? "run" : "walk")} to ({result.TargetX},{result.TargetY}) steps={result.Steps}");

        return true;
    }

    public bool TryStartLegacyMouseMoveStep(
        MirSessionStage stage,
        bool mapLoaded,
        MirWorldState world,
        int requestedX,
        int requestedY,
        int mapWidth,
        int mapHeight,
        Func<int, int, bool> isWalkable,
        bool wantsRun,
        Func<int, int, bool>? canRunThrough,
        long nowMs,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return false;

        if (!mapLoaded || !world.MapCenterSet)
            return false;

        int startX = world.MapCenterX;
        int startY = world.MapCenterY;

        AutoMoveSystem.AutoMoveStartResult result = _autoMove.TryStartLegacyMouseStep(
            startX,
            startY,
            requestedX: requestedX,
            requestedY: requestedY,
            mapWidth: mapWidth,
            mapHeight: mapHeight,
            isWalkable: isWalkable,
            wantsRun: wantsRun,
            canRunThrough: canRunThrough);

        if (result.Status == AutoMoveSystem.AutoMoveStartStatus.PathNotFound)
        {
            _log?.Invoke($"[move] legacy mouse step blocked ({startX},{startY} -> {result.TargetX},{result.TargetY})");
            return false;
        }

        if (result.Status != AutoMoveSystem.AutoMoveStartStatus.Started)
            return false;

        string act = wantsRun && result.Steps >= 2 ? "run" : "walk";
        _log?.Invoke($"[move] legacy mouse {act} step to ({result.TargetX},{result.TargetY}) steps={result.Steps}");

        return true;
    }

    public AutoMoveSystem.AutoMoveStartResult TryStartLegacyAutoPlayPathMove(
        MirSessionStage stage,
        bool mapLoaded,
        MirWorldState world,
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
        CancellationToken token,
        int currentTargetX = -1,
        int currentTargetY = -1,
        Func<int, int, bool>? canWalk = null,
        Func<int, int, bool>? mapCanMove = null,
        Func<int, int, bool>? crashMan = null,
        bool canNextAction = true,
        bool serverAcceptNextAction = true)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return new AutoMoveSystem.AutoMoveStartResult(AutoMoveSystem.AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);

        if (!mapLoaded || !world.MapCenterSet)
            return new AutoMoveSystem.AutoMoveStartResult(AutoMoveSystem.AutoMoveStartStatus.NotStarted, TargetX: 0, TargetY: 0, Steps: 0);

        int startX = world.MapCenterX;
        int startY = world.MapCenterY;

        AutoMoveSystem.AutoMoveStartResult result = _autoMove.TryStartLegacyAutoPlayPathStep(
            startX,
            startY,
            requestedX,
            requestedY,
            mapWidth,
            mapHeight,
            isWalkable,
            autoPlayStatus,
            autoPlayAutoMove,
            hasPickupTarget,
            pickupX,
            pickupY,
            currentTargetX,
            currentTargetY,
            canWalk,
            mapCanMove,
            crashMan,
            canNextAction: canNextAction,
            serverAcceptNextAction: serverAcceptNextAction);

        if (result.Status == AutoMoveSystem.AutoMoveStartStatus.PathNotFound)
        {
            _log?.Invoke($"[move] legacy auto-play path not found ({startX},{startY} -> {result.TargetX},{result.TargetY})");
            return result;
        }

        if (result.Status == AutoMoveSystem.AutoMoveStartStatus.ActionBlocked)
        {
            _log?.Invoke($"[move] legacy auto-play action gate blocked ({startX},{startY} -> {result.TargetX},{result.TargetY})");
            return result;
        }

        if (result.Status != AutoMoveSystem.AutoMoveStartStatus.Started)
            return result;

        _log?.Invoke($"[move] legacy auto-play step to ({result.TargetX},{result.TargetY}) steps={result.Steps}");

        return result;
    }
}
