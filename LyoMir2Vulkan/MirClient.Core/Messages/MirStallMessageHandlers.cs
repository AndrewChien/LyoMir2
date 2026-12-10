using MirClient.Core.Util;
using MirClient.Core.World;
using MirClient.Core.Systems;
using MirClient.Protocol;
using MirClient.Protocol.Codec;

namespace MirClient.Core.Messages;

public static class MirStallMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Action<int, int, string>? onUserStall = null,
        Action<int, StallActorMarker>? onOpenStall = null,
        Action<int, string?>? onOpenStallFailure = null,
        Action<int, string?>? onUpdateStallItem = null,
        Action<int, string?>? onBuyStallItem = null,
        Action<string>? showLegacyMessage = null,
        Action<string, MirColor4>? addChatLine = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        static MirColor4 FailureColor() => new(1.0f, 0.35f, 0.35f, 1f);

        void ShowFailure(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return;

            if (showLegacyMessage != null)
                showLegacyMessage(text);
            else
                addChatLine?.Invoke(text, FailureColor());
        }

        dispatcher.Register(Grobal2.SM_USERSTALL, packet =>
        {
            int actorId = packet.Header.Recog;
            if (world.TryApplyUserStall(actorId, packet.BodyEncoded, out int itemCount, out string stallName))
            {
                onUserStall?.Invoke(actorId, itemCount, stallName);
                log?.Invoke($"[stall] SM_USERSTALL actor={actorId} items={itemCount} name='{stallName}'");
            }
            else
            {
                log?.Invoke($"[stall] SM_USERSTALL decode failed actor={actorId} bodyLen={packet.BodyEncoded.Length}");
            }

            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_OPENSTALL, packet =>
        {
            int codeOrActorId = packet.Header.Recog;
            if (codeOrActorId < 0)
            {
                int code = codeOrActorId;
                string decoded = packet.BodyEncoded.Length > 0 ? EdCode.DecodeString(packet.BodyEncoded).Trim() : string.Empty;
                string? text = LegacyStallServerMessageRules.ResolveOpenStallFailure(code, decoded);
                ShowFailure(text);

                log?.Invoke(string.IsNullOrWhiteSpace(text)
                    ? (string.IsNullOrWhiteSpace(decoded)
                        ? $"[stall] SM_OPENSTALL error={code}"
                        : $"[stall] SM_OPENSTALL error={code} extra='{decoded}'")
                    : $"[stall] SM_OPENSTALL error={code} '{text}'");
                onOpenStallFailure?.Invoke(code, text);
                return ValueTask.CompletedTask;
            }

            ushort dir = packet.Header.Series;
            ushort x = packet.Header.Param;
            ushort y = packet.Header.Tag;

            if (world.TryApplyOpenStall(codeOrActorId, dir, x, y, packet.BodyEncoded, out StallActorMarker stall))
            {
                onOpenStall?.Invoke(codeOrActorId, stall);
                log?.Invoke($"[stall] SM_OPENSTALL actor={codeOrActorId} open={stall.Open} looks={stall.Looks} name='{stall.Name}'");
            }
            else
            {
                log?.Invoke($"[stall] SM_OPENSTALL decode failed actor={codeOrActorId} bodyLen={packet.BodyEncoded.Length}");
            }

            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_BUYSTALLITEM, packet =>
        {
            int code = packet.Header.Recog;
            string decoded = packet.BodyEncoded.Length > 0 ? EdCode.DecodeString(packet.BodyEncoded).Trim() : string.Empty;
            string? text = LegacyStallServerMessageRules.ResolveBuyStallItemFailure(code, decoded);
            ShowFailure(text);

            onBuyStallItem?.Invoke(code, string.IsNullOrWhiteSpace(text) ? decoded : text);
            log?.Invoke($"[stall] SM_BUYSTALLITEM code={code} bodyLen={packet.BodyEncoded.Length}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_UPDATESTALLITEM, packet =>
        {
            int code = packet.Header.Recog;
            string decoded = packet.BodyEncoded.Length > 0 ? EdCode.DecodeString(packet.BodyEncoded).Trim() : string.Empty;
            string? text = LegacyStallServerMessageRules.ResolveUpdateStallItemFailure(code, decoded);
            ShowFailure(text);

            onUpdateStallItem?.Invoke(code, string.IsNullOrWhiteSpace(text) ? decoded : text);
            log?.Invoke($"[stall] SM_UPDATESTALLITEM code={code} bodyLen={packet.BodyEncoded.Length}");
            return ValueTask.CompletedTask;
        });
    }
}
