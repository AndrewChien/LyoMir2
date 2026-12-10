namespace MirClient.Core.Systems;

public static class LegacyChatInputWhisperRules
{
    public static string BuildSlashChatInput(string? whisperName)
    {
        if (string.IsNullOrWhiteSpace(whisperName))
            return "/";

        string trimmed = whisperName.Trim();
        return trimmed.Length > 2 ? $"/{trimmed} " : "/";
    }

    public static string ExtractWhisperName(string? text)
    {
        if (string.IsNullOrEmpty(text) || text[0] != '/')
            return string.Empty;

        string rest = text.Length > 1 ? text[1..].TrimStart() : string.Empty;
        if (rest.Length == 0)
            return string.Empty;

        int split = rest.IndexOf(' ');
        string name = split >= 0 ? rest[..split] : rest;
        return name.Trim();
    }
}
