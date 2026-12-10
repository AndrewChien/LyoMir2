using MirClient.Core.Systems;
using MirClient.Core.World;
using MirClient.Core.Util;
using MirClient.Protocol;
using MirClient.Protocol.Codec;

namespace MirClient.Core.Messages;

public static class MirChatGroupGuildMessageHandlers
{
    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Action<string, MirColor4>? addChatLine = null,
        Action<string, ushort>? addChatBoardLine = null,
        Action<int, string>? onHear = null,
        Func<string, bool>? isWhisperSenderFriend = null,
        Action<string>? addWhisperRecord = null,
        Func<bool>? isSayRefused = null,
        Func<bool>? isCryRefused = null,
        Func<bool>? isWhisperRefused = null,
        Func<bool>? isGuildMessageRefused = null,
        Func<string, bool>? isBlockedChatSender = null,
        Action<string, ushort, ushort>? addCenter = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_HEAR, packet =>
        {
            if (TrySkipByRefuse(packet.Header.Ident, isSayRefused, isCryRefused, isWhisperRefused, isGuildMessageRefused, log))
                return ValueTask.CompletedTask;

            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (TryAddCenter(packet, text, addCenter, log))
                return ValueTask.CompletedTask;

            if (TrySkipByBlockList(text, isBlockedChatSender, log))
                return ValueTask.CompletedTask;

            onHear?.Invoke(packet.Header.Recog, text);
            AddLegacyChatBoardLine(text, packet.Header.Param, addChatBoardLine, addChatLine, new MirColor4(0f, 0f, 0f, 1f));
            log?.Invoke($"[chat] {packet.Header.Recog}: {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_CRY, packet =>
        {
            if (TrySkipByRefuse(packet.Header.Ident, isSayRefused, isCryRefused, isWhisperRefused, isGuildMessageRefused, log))
                return ValueTask.CompletedTask;

            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (TryAddCenter(packet, text, addCenter, log))
                return ValueTask.CompletedTask;

            if (TrySkipByBlockList(text, isBlockedChatSender, log))
                return ValueTask.CompletedTask;

            AddLegacyChatBoardLine(text, packet.Header.Param, addChatBoardLine, addChatLine, new MirColor4(1.0f, 0.75f, 0.25f, 1f));
            log?.Invoke($"[cry] Ident={packet.Header.Ident} Recog={packet.Header.Recog} {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_WHISPER, packet =>
        {
            if (TrySkipByRefuse(packet.Header.Ident, isSayRefused, isCryRefused, isWhisperRefused, isGuildMessageRefused, log))
                return ValueTask.CompletedTask;

            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (TryAddCenter(packet, text, addCenter, log))
                return ValueTask.CompletedTask;

            if (TrySkipByBlockList(text, isBlockedChatSender, log))
                return ValueTask.CompletedTask;

            bool friendWhisper = LegacyWhisperMessageRules.IsFriendWhisper(text, isWhisperSenderFriend);
            ushort colorParam = LegacyWhisperMessageRules.ResolveColorParam(packet.Header.Param, friendWhisper);
            AddLegacyChatBoardLine(text, colorParam, addChatBoardLine, addChatLine, new MirColor4(0.9f, 0.7f, 1.0f, 1f));
            addWhisperRecord?.Invoke(text);
            log?.Invoke($"[whisper] Ident={packet.Header.Ident} Recog={packet.Header.Recog} {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_GROUPMESSAGE, packet =>
        {
            if (TrySkipByRefuse(packet.Header.Ident, isSayRefused, isCryRefused, isWhisperRefused, isGuildMessageRefused, log))
                return ValueTask.CompletedTask;

            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (TryAddCenter(packet, text, addCenter, log))
                return ValueTask.CompletedTask;

            if (TrySkipByBlockList(text, isBlockedChatSender, log))
                return ValueTask.CompletedTask;

            AddLegacyChatBoardLine(text, packet.Header.Param, addChatBoardLine, addChatLine, new MirColor4(0.55f, 0.95f, 0.55f, 1f));
            log?.Invoke($"[group] Ident={packet.Header.Ident} Recog={packet.Header.Recog} {text}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_GUILDMESSAGE, packet =>
        {
            if (TrySkipByRefuse(packet.Header.Ident, isSayRefused, isCryRefused, isWhisperRefused, isGuildMessageRefused, log))
                return ValueTask.CompletedTask;

            string text = EdCode.DecodeString(packet.BodyEncoded);
            if (TryAddCenter(packet, text, addCenter, log))
                return ValueTask.CompletedTask;

            if (TrySkipByBlockList(text, isBlockedChatSender, log))
                return ValueTask.CompletedTask;

            world.AddGuildChat(text);
            AddLegacyChatBoardLine(text, packet.Header.Param, addChatBoardLine, addChatLine, new MirColor4(0.6f, 0.88f, 1.0f, 1f));
            log?.Invoke($"[guild] Ident={packet.Header.Ident} Recog={packet.Header.Recog} {text}");
            return ValueTask.CompletedTask;
        });
    }

    private static bool TrySkipByRefuse(
        ushort ident,
        Func<bool>? isSayRefused,
        Func<bool>? isCryRefused,
        Func<bool>? isWhisperRefused,
        Func<bool>? isGuildMessageRefused,
        Action<string>? log)
    {
        var state = new LegacyChatReceiveRefuseState(
            Say: isSayRefused?.Invoke() == true,
            Cry: isCryRefused?.Invoke() == true,
            Whisper: isWhisperRefused?.Invoke() == true,
            Guild: isGuildMessageRefused?.Invoke() == true);
        if (!LegacyChatReceiveRules.ShouldRefuse(ident, state))
            return false;

        log?.Invoke($"[chat] ignored by legacy refuse toggle ident={ident}");
        return true;
    }

    private static bool TrySkipByBlockList(
        string text,
        Func<string, bool>? isBlockedChatSender,
        Action<string>? log)
    {
        string userName = LegacyChatReceiveRules.ExtractUserName(text);
        if (userName.Length == 0 || isBlockedChatSender?.Invoke(userName) != true)
            return false;

        log?.Invoke($"[chat] ignored by legacy block list user='{userName}'");
        return true;
    }

    private static bool TryAddCenter(
        MirServerPacket packet,
        string text,
        Action<string, ushort, ushort>? addCenter,
        Action<string>? log)
    {
        if (packet.Header.Tag == 0)
            return false;

        ushort colorParam = LegacySystemMessageVisualRules.NormalizeCenterColorParam(packet.Header.Param);
        addCenter?.Invoke(text, colorParam, packet.Header.Tag);
        log?.Invoke($"[chat-center] Ident={packet.Header.Ident} Recog={packet.Header.Recog} seconds={packet.Header.Tag} {text}");
        return true;
    }

    private static void AddLegacyChatBoardLine(
        string text,
        ushort colorParam,
        Action<string, ushort>? addChatBoardLine,
        Action<string, MirColor4>? addChatLine,
        MirColor4 fallbackColor)
    {
        if (addChatBoardLine != null)
            addChatBoardLine.Invoke(text, colorParam);
        else
            addChatLine?.Invoke(text, fallbackColor);
    }
}
