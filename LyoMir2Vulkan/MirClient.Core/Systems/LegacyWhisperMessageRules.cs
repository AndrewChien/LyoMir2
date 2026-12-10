namespace MirClient.Core.Systems;

public static class LegacyWhisperMessageRules
{
    public const byte FriendForegroundColorIndex = 255;
    public const byte FriendBackgroundColorIndex = 253;
    public const ushort FriendColorParam =
        (ushort)((FriendBackgroundColorIndex << 8) | FriendForegroundColorIndex);
    public const int MaxChatRecordLines = 5000;

    public static string ExtractSenderName(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        _ = LegacyTextTokenRules.GetValidStr3(text, [' ', '=', '>'], out string senderName);
        return senderName;
    }

    public static bool IsFriendWhisper(string? text, Func<string, bool>? isFriendName)
    {
        if (isFriendName == null)
            return false;

        string senderName = ExtractSenderName(text);
        return senderName.Length > 0 && isFriendName(senderName);
    }

    public static ushort ResolveColorParam(ushort serverColorParam, bool isFriendWhisper) =>
        isFriendWhisper ? FriendColorParam : serverColorParam;

    public static string BuildRecordLine(string? text, DateTime timestamp)
    {
        string message = text ?? string.Empty;
        string timeText = timestamp.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        return $"[{timeText}] {message}";
    }

    public static void AppendRecord(IList<string> records, string? text, DateTime timestamp)
    {
        ArgumentNullException.ThrowIfNull(records);

        records.Add(BuildRecordLine(text, timestamp));
        if (records.Count > MaxChatRecordLines)
            records.RemoveAt(0);
    }
}
