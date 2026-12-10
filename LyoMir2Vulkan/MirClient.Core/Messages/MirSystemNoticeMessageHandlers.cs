using MirClient.Core.Systems;
using MirClient.Core.Util;
using MirClient.Protocol;
using MirClient.Protocol.Codec;

namespace MirClient.Core.Messages;

public static class MirSystemNoticeMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        Action<string, MirColor4>? addChatLine = null,
        Action<string, ushort>? addChatBoardLine = null,
        Action<string, ushort>? addMarquee = null,
        Action<string>? addBottomRight = null,
        Action<string, ushort, ushort>? addCenter = null,
        Func<string, bool>? isBlockedChatSender = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);

        dispatcher.Register(Grobal2.SM_SYSMESSAGE2, packet =>
        {
            string text = EdCode.DecodeString(packet.BodyEncoded);
            addMarquee?.Invoke(text, packet.Header.Param);
            log?.Invoke($"[sys2] {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_SYSMESSAGE4, packet =>
        {
            string text = EdCode.DecodeString(packet.BodyEncoded);
            addBottomRight?.Invoke(text);
            log?.Invoke($"[sys4] {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_SYSMESSAGE, packet =>
        {
            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (packet.Header.Tag > 0)
            {
                ushort colorParam = LegacySystemMessageVisualRules.NormalizeCenterColorParam(packet.Header.Param);
                addCenter?.Invoke(text, colorParam, packet.Header.Tag);
                log?.Invoke($"[sys-center] seconds={packet.Header.Tag} {text}");
                return ValueTask.CompletedTask;
            }

            string userName = LegacyChatReceiveRules.ExtractUserName(text);
            if (userName.Length > 0 && isBlockedChatSender?.Invoke(userName) == true)
            {
                log?.Invoke($"[sys] ignored by legacy block list user='{userName}'");
                return ValueTask.CompletedTask;
            }

            if (addChatBoardLine != null)
                addChatBoardLine.Invoke(text, packet.Header.Param);
            else
                addChatLine?.Invoke($"[sys] {text}", new MirColor4(1.0f, 0.55f, 0.35f, 1f));
            log?.Invoke($"[sys] {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_SENDNOTICE, packet =>
        {
            string text = EdCode.DecodeString(packet.BodyEncoded);
            addChatLine?.Invoke($"[notice] {text}", new MirColor4(0.98f, 0.92f, 0.75f, 1f));
            log?.Invoke($"[notice] {text}");
            return ValueTask.CompletedTask;
        });
    }
}
