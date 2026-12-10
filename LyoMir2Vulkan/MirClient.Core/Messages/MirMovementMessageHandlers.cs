using System.Diagnostics;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Messages;

public static class MirMovementMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Func<long>? getTimestamp = null,
        Func<long>? getTickCount64 = null,
        Action<string>? playSoundFile = null,
        Action<int, int, int>? playSfxById = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_POSTIONMOVE, packet =>
        {
            if (world.MapMoving)
                return ValueTask.CompletedTask;

            if (!EdCode.TryDecodeBuffer(packet.BodyEncoded, out PositionMoveMessage msg))
            {
                log?.Invoke($"[move] SM_POSTIONMOVE decode failed (len={packet.BodyEncoded.Length}).");
                return ValueTask.CompletedTask;
            }

             long ts = getTimestamp?.Invoke() ?? Stopwatch.GetTimestamp();
             long nowMs = getTickCount64?.Invoke() ?? Environment.TickCount64;

             bool hadPrevious = world.TryGetActor(packet.Header.Recog, out ActorMarker previous);
             int prevX = hadPrevious ? previous.X : 0;
             int prevY = hadPrevious ? previous.Y : 0;

             world.TryApplyActorPositionMove(
                 packet.Header.Recog,
                 packet.Header.Param,
                 packet.Header.Tag,
                 packet.Header.Series,
                 msg,
                 ts,
                 nowMs);

             const int TeleportSfxId = 10392; // `Wav\\M39-2.wav`

             int x = packet.Header.Param;
             int y = packet.Header.Tag;

             if (hadPrevious && (prevX != x || prevY != y))
                 playSfxById?.Invoke(TeleportSfxId, prevX, prevY);

             playSfxById?.Invoke(TeleportSfxId, x, y);

             playSoundFile?.Invoke(@"Wav\cyclone.wav");

             return ValueTask.CompletedTask;
         });
    }
}
