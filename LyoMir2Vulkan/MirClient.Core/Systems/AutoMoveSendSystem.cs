using MirClient.Core.Diagnostics;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class AutoMoveSendSystem
{
    private static readonly bool EnableVerboseMoveDebugLog =
        Environment.GetEnvironmentVariable("MIRCLIENT_MOVE_DEBUG") == "1";

    private readonly AutoMoveSystem _autoMove;
    private readonly CommandThrottleSystem _throttle;
    private readonly ActSendSystem _actSendSystem;
    private readonly Action<string>? _log;

    public AutoMoveSendSystem(AutoMoveSystem autoMove, CommandThrottleSystem throttle, ActSendSystem actSendSystem, Action<string>? log = null)
    {
        _autoMove = autoMove ?? throw new ArgumentNullException(nameof(autoMove));
        _throttle = throttle ?? throw new ArgumentNullException(nameof(throttle));
        _actSendSystem = actSendSystem ?? throw new ArgumentNullException(nameof(actSendSystem));
        _log = log;
    }

    public bool Pump(
        MirSessionStage stage,
        bool mapLoaded,
        bool mapCenterSet,
        int curX,
        int curY,
        long nowMs,
        Func<int, int, bool> isWalkable,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(isWalkable);

        if (!_autoMove.Active)
            return false;

        if (!mapLoaded || !mapCenterSet)
        {
            _autoMove.Cancel();
            return false;
        }

        if (!_autoMove.TryGetSendCandidate(
                stage: stage,
                curX: curX,
                curY: curY,
                nowMs: nowMs,
                isWalkable: isWalkable,
                out AutoMoveSystem.AutoMoveSendCandidate candidate))
        {
            return false;
        }

        if (!_throttle.TryMoveSend())
            return false;

        LogMoveDebug($"[move-debug] candidate act={DescribeAct(candidate.Act)} dest=({candidate.X},{candidate.Y}) dir={candidate.Dir} cur=({curX},{curY}) pendingIndex={candidate.PendingIndex} stage={stage}");
        _autoMove.CommitSend(candidate.PendingIndex, nowMs);
        _ = _actSendSystem.SendAsync(candidate.Act, candidate.X, candidate.Y, candidate.Dir, token);
        return true;
    }

    private void LogMoveDebug(string message)
    {
        if (!EnableVerboseMoveDebugLog)
            return;

        _log?.Invoke(message);
        MirErrorLog.Write(message);
    }

    private static string DescribeAct(ushort act) => act switch
    {
        Grobal2.CM_WALK => "CM_WALK",
        Grobal2.CM_RUN => "CM_RUN",
        Grobal2.CM_HORSERUN => "CM_HORSERUN",
        Grobal2.CM_TURN => "CM_TURN",
        _ => act.ToString()
    };
}
