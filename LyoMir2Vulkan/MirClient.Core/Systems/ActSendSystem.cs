using System.Diagnostics;
using MirClient.Core.Diagnostics;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class ActSendSystem
{
    private static readonly bool EnableVerboseMoveDebugLog =
        Environment.GetEnvironmentVariable("MIRCLIENT_MOVE_DEBUG") == "1";

    private readonly MirClientSession _session;
    private readonly MirWorldState? _world;
    private readonly Action<string>? _log;

    public ActSendSystem(MirClientSession session, MirWorldState? world = null, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world;
        _log = log;
    }

    public Task SendAsync(ushort ident, int x, int y, byte dir, CancellationToken token)
    {
        TryApplyLocalPrediction(ident, x, y, dir);

        int recog = (y << 16) | (x & 0xFFFF);
        if (IsMoveIdent(ident))
            LogMoveDebug($"[move-debug] send {DescribeIdent(ident)} dest=({x},{y}) dir={dir} recog={recog} stage={_session.Stage}");
        Task sendTask = _session.SendClientMessageAsync(ident, recog, 0, dir, 0, token);
        if (IsLegacyServerActionLockIdent(ident))
            _world?.LockServerAction(Environment.TickCount64);

        return sendTask
            .ContinueWith(
                t => _log?.Invoke($"[net] {ident} send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);
    }

    private void TryApplyLocalPrediction(ushort ident, int x, int y, byte dir)
    {
        if (_world == null)
            return;

        if (_world.MapMoving)
            return;

        if (_session.Stage != MirSessionStage.InGame)
            return;

        if (!_world.MyselfRecogIdSet || _world.MyselfRecogId == 0)
            return;

        ushort smIdent = ident switch
        {
            Grobal2.CM_TURN => Grobal2.SM_TURN,
            Grobal2.CM_WALK => Grobal2.SM_WALK,
            Grobal2.CM_RUN => Grobal2.SM_RUN,
            Grobal2.CM_HORSERUN => Grobal2.SM_HORSERUN,
            Grobal2.CM_PURSUEHIT => Grobal2.SM_PURSUEHIT,
            Grobal2.CM_SQUHIT => Grobal2.SM_SQUHIT,
            Grobal2.CM_SMITEHIT => Grobal2.SM_SMITEHIT,
            Grobal2.CM_SITDOWN => Grobal2.SM_SITDOWN,
            Grobal2.CM_HIT => Grobal2.SM_HIT,
            Grobal2.CM_HEAVYHIT => Grobal2.SM_HEAVYHIT,
            Grobal2.CM_BIGHIT => Grobal2.SM_BIGHIT,
            Grobal2.CM_POWERHIT => Grobal2.SM_POWERHIT,
            Grobal2.CM_LONGHIT => Grobal2.SM_LONGHIT,
            Grobal2.CM_WIDEHIT => Grobal2.SM_WIDEHIT,
            Grobal2.CM_FIREHIT => Grobal2.SM_FIREHIT,
            Grobal2.CM_HERO_LONGHIT2 => Grobal2.SM_HERO_LONGHIT2,
            Grobal2.CM_CRSHIT => Grobal2.SM_CRSHIT,
            Grobal2.CM_TWNHIT => Grobal2.SM_TWNHIT,
            Grobal2.CM_SMITELONGHIT => Grobal2.SM_SMITELONGHIT,
            Grobal2.CM_SMITEWIDEHIT => Grobal2.SM_SMITEWIDEHIT,
            Grobal2.CM_SMITELONGHIT2 => Grobal2.SM_SMITELONGHIT2,
            Grobal2.CM_SMITEWIDEHIT2 => Grobal2.SM_SMITEWIDEHIT2,
            Grobal2.CM_SMITELONGHIT3 => Grobal2.SM_SMITELONGHIT3,
            _ => 0
        };

        if (smIdent == 0)
            return;

        long now = Stopwatch.GetTimestamp();
        long nowMs = Environment.TickCount64;
        if (_world.TryApplyActorSimpleAction(smIdent, _world.MyselfRecogId, x, y, dir, now, nowMs, out _, out _))
            LogMoveDebug($"[move-debug] predicted {DescribeIdent(smIdent)} self={_world.MyselfRecogId} dest=({x},{y}) dir={dir}");
    }

    private void LogMoveDebug(string message)
    {
        if (!EnableVerboseMoveDebugLog)
            return;

        _log?.Invoke(message);
        MirErrorLog.Write(message);
    }

    private static bool IsMoveIdent(ushort ident) =>
        ident is Grobal2.CM_TURN or Grobal2.CM_WALK or Grobal2.CM_RUN or Grobal2.CM_HORSERUN;

    private static string DescribeIdent(ushort ident) => ident switch
    {
        Grobal2.CM_TURN => "CM_TURN",
        Grobal2.CM_WALK => "CM_WALK",
        Grobal2.CM_RUN => "CM_RUN",
        Grobal2.CM_HORSERUN => "CM_HORSERUN",
        Grobal2.SM_TURN => "SM_TURN",
        Grobal2.SM_WALK => "SM_WALK",
        Grobal2.SM_RUN => "SM_RUN",
        Grobal2.SM_HORSERUN => "SM_HORSERUN",
        _ => ident.ToString()
    };

    private static bool IsLegacyServerActionLockIdent(ushort ident) =>
        ident is Grobal2.CM_TURN
            or Grobal2.CM_WALK
            or Grobal2.CM_RUN
            or Grobal2.CM_HORSERUN
            or Grobal2.CM_SITDOWN
            or Grobal2.CM_PURSUEHIT
            or Grobal2.CM_SQUHIT
            or Grobal2.CM_SMITEHIT
            or Grobal2.CM_HIT
            or Grobal2.CM_HEAVYHIT
            or Grobal2.CM_BIGHIT
            or Grobal2.CM_POWERHIT
            or Grobal2.CM_LONGHIT
            or Grobal2.CM_WIDEHIT
            or Grobal2.CM_FIREHIT
            or Grobal2.CM_HERO_LONGHIT2
            or Grobal2.CM_CRSHIT
            or Grobal2.CM_TWNHIT
            or Grobal2.CM_SMITELONGHIT
            or Grobal2.CM_SMITEWIDEHIT
            or Grobal2.CM_SMITELONGHIT2
            or Grobal2.CM_SMITEWIDEHIT2
            or Grobal2.CM_SMITELONGHIT3;
}
