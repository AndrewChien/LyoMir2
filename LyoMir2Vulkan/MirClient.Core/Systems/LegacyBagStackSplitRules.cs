using System.Globalization;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public readonly record struct LegacyBagStackSplitPrompt(string Title, string Prompt, string? InitialValue);

public readonly record struct LegacyBagStackSplitDecision(bool ShouldSend, ushort Count);

public static class LegacyBagStackSplitRules
{
    public const string MainPromptTitle = "拆分物品";
    public const string HeroPromptTitle = "英雄拆分物品";

    public static bool ShouldPrompt(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString) &&
        item.S.Overlap > 0 &&
        item.Dura > 1;

    public static LegacyBagStackSplitPrompt BuildPrompt(ClientItem item, bool heroBag)
    {
        int maxCount = GetMaxSplitCount(item);
        return heroBag
            ? new LegacyBagStackSplitPrompt(
                HeroPromptTitle,
                $"(英雄) 你拆分多少 {item.NameString} (0~{maxCount})？",
                null)
            : new LegacyBagStackSplitPrompt(
                MainPromptTitle,
                $"你想拆分多少 {item.NameString} ？",
                maxCount.ToString(CultureInfo.InvariantCulture));
    }

    public static LegacyBagStackSplitDecision ResolveCount(ClientItem item, bool confirmed, string? value)
    {
        if (!ShouldPrompt(item) || !confirmed)
            return new LegacyBagStackSplitDecision(false, 0);

        int count = ParseLegacyDialogInt(value);
        if (count >= item.Dura)
            count = GetMaxSplitCount(item);

        if (count <= 0)
            return new LegacyBagStackSplitDecision(false, 0);

        return new LegacyBagStackSplitDecision(true, unchecked((ushort)count));
    }

    public static int GetMaxSplitCount(ClientItem item) =>
        item.Dura > 1 ? item.Dura - 1 : 0;

    private static int ParseLegacyDialogInt(string? value)
    {
        string token = ExtractLegacyDialogNumberToken(value);
        return int.TryParse(token, NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : 0;
    }

    private static string ExtractLegacyDialogNumberToken(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var token = new System.Text.StringBuilder(value.Length);
        bool currentNumeric = false;
        bool hexMode = false;

        static bool IsLegacyDigit(char ch) => ch is >= '0' and <= '9';

        for (int i = 0; i < value.Length; i++)
        {
            char ch = value[i];

            if (ch == ' ')
            {
                if (token.Length > 0)
                    break;

                continue;
            }

            if (!currentNumeric)
            {
                if (i + 1 < value.Length && ch == '0' && (value[i + 1] == 'x' || value[i + 1] == 'X'))
                {
                    token.Append(ch);
                    token.Append(value[i + 1]);
                    i++;
                    currentNumeric = true;
                    hexMode = true;
                    continue;
                }

                if (ch == '-' && i + 1 < value.Length && IsLegacyDigit(value[i + 1]))
                    currentNumeric = true;
                else if (IsLegacyDigit(ch))
                    currentNumeric = true;
            }
            else if (hexMode)
            {
                if (!Uri.IsHexDigit(ch))
                    break;
            }
            else if (!IsLegacyDigit(ch) && ch != '.')
            {
                break;
            }

            token.Append(ch);
        }

        return token.ToString();
    }
}
