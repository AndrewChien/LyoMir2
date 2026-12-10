using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyChatReceiveRefuseState(
    bool Say,
    bool Cry,
    bool Whisper,
    bool Guild);

public static class LegacyChatReceiveRules
{
    public static bool ShouldRefuse(ushort ident, LegacyChatReceiveRefuseState state) =>
        ident switch
        {
            Grobal2.SM_HEAR => state.Say,
            Grobal2.SM_CRY => state.Cry,
            Grobal2.SM_WHISPER => state.Whisper,
            Grobal2.SM_GUILDMESSAGE => state.Guild,
            _ => false
        };

    public static string ExtractUserName(string? line) =>
        ExtractLegacyUserName(line);

    public static bool IsBlockedByNameList(string? line, Func<string, bool>? isBlockedName)
    {
        if (isBlockedName == null)
            return false;

        string userName = ExtractUserName(line);
        return userName.Length > 0 && isBlockedName(userName);
    }

    private static string ExtractLegacyUserName(string? line)
    {
        if (string.IsNullOrEmpty(line))
            return string.Empty;

        _ = LegacyTextTokenRules.GetValidStr3(line, ['(', '!', '*', '/', ')'], out string rawName);
        _ = LegacyTextTokenRules.GetValidStr3(rawName, [' ', '=', ':'], out string userName);

        return userName is { Length: > 0 } && (userName[0] is '/' or '(' or ' ' or '[')
            ? string.Empty
            : userName;
    }
}
