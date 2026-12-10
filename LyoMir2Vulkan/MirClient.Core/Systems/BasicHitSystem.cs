using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public sealed class BasicHitSystem
{
    private readonly CommandThrottleSystem _throttle;
    private readonly AutoMoveSystem _autoMoveSystem;
    private readonly ActSendSystem _actSendSystem;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    public BasicHitSystem(
        CommandThrottleSystem throttle,
        AutoMoveSystem autoMoveSystem,
        ActSendSystem actSendSystem,
        MirWorldState world,
        Action<string>? log = null)
    {
        _throttle = throttle ?? throw new ArgumentNullException(nameof(throttle));
        _autoMoveSystem = autoMoveSystem ?? throw new ArgumentNullException(nameof(autoMoveSystem));
        _actSendSystem = actSendSystem ?? throw new ArgumentNullException(nameof(actSendSystem));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool TrySend(int myX, int myY, byte dir, int targetId, CancellationToken token)
    {
        if (!_throttle.TryCombatSend())
            return false;

        _autoMoveSystem.Cancel();

        ushort hitIdent = SelectHitIdent(myX, myY, dir);
        _ = _actSendSystem.SendAsync(hitIdent, myX, myY, dir, token);
        _log?.Invoke($"[hit] {hitIdent} x={myX} y={myY} dir={dir} target={targetId}");
        return true;
    }

    private ushort SelectHitIdent(int myX, int myY, byte dir)
    {
        // A lot of "attack skills" (e.g. 攻杀/刺杀/烈火) are driven by server "+TAG" messages (PWR/LNG/FIR...).
        // If we always send CM_HIT, server-side skill effects and proficiency won't trigger.
        (int frontX, int frontY) = MirDirection.StepByDir(myX, myY, dir, 1);
        (int longX, int longY) = MirDirection.StepByDir(myX, myY, dir, 2);

        bool hasFrontTarget = LegacyActorTargetRules.HasLiveTargetAt(_world.Actors, frontX, frontY);
        bool hasLongTarget = LegacyActorTargetRules.HasLiveTargetAt(_world.Actors, longX, longY);
        int mp = Math.Max(0, _world.MyMp);

        if (hasFrontTarget)
        {
            if (_world.MyNextSmiteHit && mp >= 7 && _world.ConsumeMyNextSmiteHit())
                return Grobal2.CM_SMITEHIT;

            if (_world.MyNextSmiteLongHit && mp >= 7 && _world.ConsumeMyNextSmiteLongHit())
                return Grobal2.CM_SMITELONGHIT;

            if (_world.MyNextSmiteWideHit && mp >= 7 && _world.ConsumeMyNextSmiteWideHit())
                return Grobal2.CM_SMITEWIDEHIT;

            if (_world.MyNextSmiteLongHit2 && mp >= 7 && _world.ConsumeMyNextSmiteLongHit2())
                return Grobal2.CM_SMITELONGHIT2;

            if (_world.MyNextSmiteWideHit2 && mp >= 1 && _world.ConsumeMyNextSmiteWideHit2())
                return Grobal2.CM_SMITEWIDEHIT2;

            if (_world.MyNextSmiteLongHit3 && mp >= 1 && _world.ConsumeMyNextSmiteLongHit3())
                return Grobal2.CM_SMITELONGHIT3;

            if (_world.MyNextTwinHit && mp >= 10 && _world.ConsumeMyNextTwinHit())
                return Grobal2.CM_TWNHIT;

            if (_world.MyNextPursueHit && mp >= 7 && _world.ConsumeMyNextPursueHit())
                return Grobal2.CM_PURSUEHIT;

            if (_world.MyNextFireHit && mp >= 7 && _world.ConsumeMyNextFireHit())
                return Grobal2.CM_FIREHIT;

            if (_world.MyCanSLonHit && mp >= 7 && _world.ConsumeMyCanSLonHit())
                return Grobal2.CM_HERO_LONGHIT2;

            if (_world.MyNextPowerHit && _world.ConsumeMyNextPowerHit())
                return Grobal2.CM_POWERHIT;

            if (_world.MyCanSquHit && mp >= 3 && _world.MySquHitPoint > 0)
                return Grobal2.CM_SQUHIT;

            if (_world.MyCanWideHit && mp >= 3)
                return Grobal2.CM_WIDEHIT;

            if (_world.MyCanCrsHit && mp >= 6)
                return Grobal2.CM_CRSHIT;
        }

        if (hasLongTarget)
        {
            if (_world.MyNextSmiteLongHit3 && mp >= 1 && _world.ConsumeMyNextSmiteLongHit3())
                return Grobal2.CM_SMITELONGHIT3;

            if (_world.MyNextSmiteLongHit && mp >= 7 && _world.ConsumeMyNextSmiteLongHit())
                return Grobal2.CM_SMITELONGHIT;

            if (_world.MyNextSmiteLongHit2 && mp >= 7 && _world.ConsumeMyNextSmiteLongHit2())
                return Grobal2.CM_SMITELONGHIT2;

            if (_world.MyNextPursueHit && mp >= 7 && _world.ConsumeMyNextPursueHit())
                return Grobal2.CM_PURSUEHIT;

            if (_world.MyCanSLonHit && mp >= 7 && _world.ConsumeMyCanSLonHit())
                return Grobal2.CM_HERO_LONGHIT2;

            // 刺杀：两格前方有目标才发送 LONGHIT（避免空挥浪费动作/标志位）。
            if (_world.MyCanLongHit)
                return Grobal2.CM_LONGHIT;
        }

        return Grobal2.CM_HIT;
    }

    public bool TrySendBasicHit(
        TargetingSystem targeting,
        int? mouseMapX,
        int? mouseMapY,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(targeting);

        if (!_world.MapCenterSet)
            return false;

        int myX = _world.MapCenterX;
        int myY = _world.MapCenterY;

        int aimX = myX;
        int aimY = myY;
        int aimId = 0;

        if (targeting.TryGetSelectedTarget(_world, out int targetId, out ActorMarker target))
        {
            aimId = targetId;
            aimX = target.X;
            aimY = target.Y;
        }
        else if (mouseMapX is int mx && mouseMapY is int my)
        {
            aimX = mx;
            aimY = my;
        }

        byte dir;
        if (aimX != myX || aimY != myY)
        {
            dir = MirDirection.GetFlyDirection(myX, myY, aimX, aimY);
        }
        else if (_world.TryGetMyself(out ActorMarker myself))
        {
            dir = (byte)(myself.Dir & 7);
        }
        else
        {
            return false;
        }

        return TrySend(myX, myY, dir, aimId, token);
    }
}
