using System.Globalization;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public readonly record struct LegacyBagStackDropPrompt(string Title, string Prompt, string InitialValue);

public readonly record struct LegacyBagStackDropDecision(bool ShouldSend, ushort Count, bool DropsEntireStack);

public static class LegacyBagStackDropRules
{
    public const string MainPromptTitle = "丢弃物品";
    public const string HeroPromptTitle = "英雄丢弃物品";

    public static bool ShouldPrompt(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString) &&
        item.S.Overlap > 0 &&
        item.Dura > 1;

    public static LegacyBagStackDropPrompt BuildPrompt(ClientItem item, bool heroBag) =>
        heroBag
            ? new LegacyBagStackDropPrompt(
                HeroPromptTitle,
                $"(英雄) 你想扔下多少 {item.NameString} ？",
                BuildInitialText(item))
            : new LegacyBagStackDropPrompt(
                MainPromptTitle,
                $"你想扔下多少 {item.NameString} ？",
                BuildInitialText(item));

    public static string BuildInitialText(ClientItem item) =>
        Math.Max(0, (int)item.Dura).ToString(CultureInfo.InvariantCulture);

    public static LegacyBagStackDropDecision ResolveCount(ClientItem item, bool confirmed, string? value)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return new LegacyBagStackDropDecision(false, 0, false);

        if (item.S.Overlap <= 0)
            return new LegacyBagStackDropDecision(true, 0, true);

        if (item.Dura <= 0 || !confirmed)
            return new LegacyBagStackDropDecision(false, 0, false);

        int count = item.Dura == 1 ? 1 : ParseLegacyDialogInt(value);
        if (count <= 0)
            return new LegacyBagStackDropDecision(false, 0, false);

        if (count > item.Dura)
            count = item.Dura;

        return new LegacyBagStackDropDecision(true, unchecked((ushort)count), count == item.Dura);
    }

    public static ushort NormalizeSendCount(ClientItem item, ushort? count)
    {
        if (item.S.Overlap <= 0)
            return 0;

        int max = Math.Max(0, (int)item.Dura);
        int value = count ?? max;
        value = Math.Clamp(value, 0, max);
        return unchecked((ushort)value);
    }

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
