using System.Diagnostics;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Messages;

public static class MirButchMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Func<long>? getTimestamp = null,
        Func<long>? getTickMs = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        Func<long> nowTimestamp = getTimestamp ?? Stopwatch.GetTimestamp;
        Func<long> nowMs = getTickMs ?? (() => Environment.TickCount64);

        ValueTask HandleRemoteSitDown(MirServerPacket packet)
        {
            int recogId = packet.Header.Recog;
            if (recogId == 0)
                return ValueTask.CompletedTask;

            if (world.MapMoving)
                return ValueTask.CompletedTask;

            if (world.MyselfRecogIdSet && recogId == world.MyselfRecogId)
                return ValueTask.CompletedTask;

            if (!world.TryGetActor(recogId, out ActorMarker existing))
                return ValueTask.CompletedTask;

            _ = world.TryApplyActorAction(
                Grobal2.SM_SITDOWN,
                recogId,
                packet.Header.Param,
                packet.Header.Tag,
                packet.Header.Series,
                existing.Feature,
                existing.Status,
                userName: null,
                descUserName: null,
                nameColor: null,
                nameOffset: null,
                nowTimestamp(),
                nowMs(),
                out _,
                out _);

            return ValueTask.CompletedTask;
        }

        dispatcher.Register(Grobal2.SM_BUTCH, HandleRemoteSitDown);
        dispatcher.Register(Grobal2.SM_SITDOWN, HandleRemoteSitDown);
    }
}
