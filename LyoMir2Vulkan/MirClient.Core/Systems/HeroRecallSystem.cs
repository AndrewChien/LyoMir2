using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;
using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public sealed class HeroRecallSystem
{
    private long _lastSendMs;

    public async ValueTask<bool> TrySendAsync(
        MirClientSession session,
        AutoPlayHeroRecallAction action,
        int selfRecogId,
        string selfName,
        ushort randomWord,
        long nowMs,
        CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(session);

        if (action is not (AutoPlayHeroRecallAction.Recall or AutoPlayHeroRecallAction.UnRecall))
            return false;

        if (session.Stage is not MirSessionStage.RunGate and not MirSessionStage.InGame)
            return false;

        if (nowMs - _lastSendMs <= AutoPlayHeroRecallRules.ClientCallHeroSendCooldownMs)
            return false;

        _lastSendMs = nowMs;

        ushort ident = action == AutoPlayHeroRecallAction.Recall
            ? Grobal2.CM_RECALLHERO
            : Grobal2.CM_UNRECALLHERO;
        ushort param = action == AutoPlayHeroRecallAction.Recall ? randomWord : (ushort)0;
        ushort series = action == AutoPlayHeroRecallAction.UnRecall ? randomWord : (ushort)0;

        await session.SendClientStringAsync(
            ident,
            selfRecogId,
            param,
            tag: 0,
            series,
            BuildLegacyVerificationBody(action, selfRecogId, selfName, randomWord),
            token).ConfigureAwait(false);
        return true;
    }

    public static string BuildLegacyVerificationBody(
        AutoPlayHeroRecallAction action,
        int selfRecogId,
        string selfName,
        ushort randomWord)
    {
        ushort ident = action == AutoPlayHeroRecallAction.Recall
            ? Grobal2.CM_RECALLHERO
            : Grobal2.CM_UNRECALLHERO;
        ushort param = action == AutoPlayHeroRecallAction.Recall ? randomWord : (ushort)0;
        ushort series = action == AutoPlayHeroRecallAction.UnRecall ? randomWord : (ushort)0;

        var message = CmdPack.MakeDefaultMsg(ident, selfRecogId, param, tag: 0, series);
        string encoded = EdCode.EncodeMessage(message);
        string key = action == AutoPlayHeroRecallAction.Recall
            ? selfRecogId.ToString() + "+" + selfName + (randomWord & 0xFF).ToString()
            : selfRecogId.ToString() + "-" + selfName + ((randomWord >> 8) & 0xFF).ToString();

        return XorLegacyEncodedMessageLowNibble(encoded, GbkEncoding.Instance.GetBytes(key));
    }

    private static string XorLegacyEncodedMessageLowNibble(string encoded, byte[] keyBytes)
    {
        if (encoded.Length == 0 || keyBytes.Length == 0)
            return encoded;

        char[] chars = encoded.ToCharArray();
        int keyIndex = 0;
        for (int i = 0; i < chars.Length; i++)
        {
            int low = (chars[i] & 0x0F) ^ (keyBytes[keyIndex] & 0x0F);
            chars[i] = (char)((chars[i] & 0xF0) + low);
            keyIndex++;
            if (keyIndex >= keyBytes.Length - 1)
                keyIndex = 0;
        }

        return new string(chars);
    }
}
