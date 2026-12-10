namespace MirClient.Core.Systems;

public static class LegacyChatInputOpenRules
{
    public const string GuildChatPrefix = "!~";

    public static string BuildSpaceOrEnterInput(bool guildChatVisible) =>
        guildChatVisible ? GuildChatPrefix : string.Empty;

    public static bool TryBuildCommandKeyInput(char keyChar, string? whisperName, out string input)
    {
        switch (keyChar)
        {
            case '@':
                input = "@";
                return true;
            case '!':
                input = "!";
                return true;
            case '/':
                input = LegacyChatInputWhisperRules.BuildSlashChatInput(whisperName);
                return true;
            default:
                input = string.Empty;
                return false;
        }
    }
}
