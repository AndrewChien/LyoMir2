using System.Text;
using MirClient.Core.LegacyUi;
using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public enum LegacyBottomChatUtilityButtonKind
{
    AutoSay,
    Command,
    HideChat
}

public readonly record struct LegacyChatAutoSayToggleResult(
    bool Enabled,
    string ChatText,
    string RecordedMessage,
    bool ClearMessage,
    int ForegroundPaletteIndex,
    int BackgroundTColor);

public readonly record struct LegacyChatCommandMenuRect(
    int Left,
    int Top,
    int Width,
    int Height)
{
    public int RightExclusive => Left + Width;
    public int BottomExclusive => Top + Height;

    public bool Contains(int x, int y) =>
        x >= Left && x < RightExclusive && y >= Top && y < BottomExclusive;
}

public readonly record struct LegacyChatCommandMenuSelectionRect(
    int Left,
    int Top,
    int Width,
    int Height,
    int FillTColor);

public readonly record struct LegacyCommandMenuFileLoadResult(
    bool FileFound,
    bool Deleted,
    string FilePath,
    IReadOnlyList<string> MenuItems);

public static class LegacyBottomChatUtilityButtonRules
{
    private static readonly UTF8Encoding Utf8NoBomStrict = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    public const string CommandLineFileName = "CmdLine.txt";

    public const int Left = LegacyChatRefuseButtonRules.Left;
    public const int Top = LegacyChatRefuseButtonRules.Top;
    public const int VerticalStep = LegacyChatRefuseButtonRules.VerticalStep;

    public const int AutoSayOrder = 4;
    public const int CommandOrder = 5;

    public const int AutoSayImageIndex = 288;
    public const int CommandImageIndex = 284;
    public const int ButtonClickInvMs = 150;
    public const MirLegacyClickSound ButtonClickSound = MirLegacyClickSound.Normal;
    public const bool HideChatDefaultVisible = false;
    public const int HideChatDfmLeft = 252;
    public const int HideChatDfmTop = 422;
    public const int HideChatDfmWidth = 18;
    public const int HideChatDfmHeight = 17;

    public const int ToggleForegroundPaletteIndex = LegacyChatRefuseButtonRules.ToggleForegroundPaletteIndex;
    public const int CommandMenuBackgroundTColor = LegacyTextRenderingRules.ClWhite;
    public const int CommandMenuSelectionTColor = 0xFF0000;
    public const int CommandMenuSelectedTextTColor = LegacyTextRenderingRules.ClWhite;
    public const int CommandMenuNormalTextTColor = LegacyTextRenderingRules.ClBlack;
    public const int CommandMenuDisabledTextTColor = LegacyTextRenderingRules.ClSilver;
    public const int CommandMenuTextBackgroundTColor = LegacyTextRenderingRules.ClBlack;
    public const int AutoSayBackgroundTColor = CommandMenuBackgroundTColor;
    public const int AutoSayIntervalMs = 30_000;

    public const int CommandMenuLeft = 176;
    public const int CommandMenuScreenBottom = 600;
    public const int CommandMenuWidth = 128;
    public const int CommandMenuRowHeight = 20;
    public const int CommandMenuVerticalPadding = 8;
    public const int CommandMenuTextOffsetX = 8;
    public const int CommandMenuTextOffsetY = 8;
    public const int CommandMenuSelectionTopBias = 6;
    public const int CommandMenuSelectionOffsetX = 2;
    public const int CommandMenuSelectionOffsetY = 2;
    public const int CommandMenuSelectionHorizontalInset = 4;
    public const int CommandMenuSelectionHeightExtra = 5;

    public static readonly string[] BuiltInCommandMenuItems =
    [
        " 黄字喊话(!) ",
        " 行会聊天(!~) ",
        " 组队聊天(!!) ",
        " 千里传音 "
    ];

    public static LegacyBottomHudButtonRect GetButtonRect(
        LegacyBottomChatUtilityButtonKind kind,
        int bottomTop,
        int width = LegacyBottomHudButtonHintRules.SmallButtonSize,
        int height = LegacyBottomHudButtonHintRules.SmallButtonSize)
    {
        if (kind == LegacyBottomChatUtilityButtonKind.HideChat)
        {
            return new(
                ToHintKind(kind),
                HideChatDfmLeft,
                HideChatDfmTop,
                HideChatDfmWidth,
                HideChatDfmHeight);
        }

        return new(ToHintKind(kind), Left, bottomTop + Top + GetOrder(kind) * VerticalStep, width, height);
    }

    public static int GetImageIndex(LegacyBottomChatUtilityButtonKind kind, bool autoSayEnabled = false, bool downed = false) =>
        kind switch
        {
            LegacyBottomChatUtilityButtonKind.AutoSay => AutoSayImageIndex + (autoSayEnabled ? 0 : 1),
            LegacyBottomChatUtilityButtonKind.Command => CommandImageIndex + (downed ? 1 : 0),
            LegacyBottomChatUtilityButtonKind.HideChat => 0,
            _ => 0
        };

    public static string GetHintText(LegacyBottomChatUtilityButtonKind kind) =>
        kind switch
        {
            LegacyBottomChatUtilityButtonKind.AutoSay => "自动喊话开关",
            LegacyBottomChatUtilityButtonKind.Command => "游戏命令",
            LegacyBottomChatUtilityButtonKind.HideChat => "隐藏",
            _ => string.Empty
        };

    public static LegacyChatAutoSayToggleResult ToggleAutoSay(
        bool currentEnabled,
        bool chatInputVisible,
        string? chatInputText)
    {
        bool nextEnabled = !currentEnabled;
        if (!nextEnabled)
        {
            return new LegacyChatAutoSayToggleResult(
                Enabled: false,
                ChatText: "自动喊话已关闭",
                RecordedMessage: string.Empty,
                ClearMessage: true,
                ToggleForegroundPaletteIndex,
                AutoSayBackgroundTColor);
        }

        string recorded = chatInputVisible && !string.IsNullOrEmpty(chatInputText)
            ? chatInputText
            : string.Empty;

        return new LegacyChatAutoSayToggleResult(
            Enabled: true,
            ChatText: "启用了自动喊话功能，聊天框中的内容已记录为喊话内容",
            RecordedMessage: recorded,
            ClearMessage: false,
            ToggleForegroundPaletteIndex,
            AutoSayBackgroundTColor);
    }

    public static bool ShouldSendAutoSay(
        bool serverAutoSayEnabled,
        bool localAutoSayEnabled,
        string? message,
        long nowMs,
        long lastSendTickMs) =>
        serverAutoSayEnabled &&
        localAutoSayEnabled &&
        !string.IsNullOrEmpty(message) &&
        nowMs - lastSendTickMs > AutoSayIntervalMs;

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldTriggerCapturedButton(bool stillPressed, bool releaseInside) =>
        stillPressed && releaseInside;

    public static bool ToggleChatVisible(bool currentVisible) => !currentVisible;

    public static IReadOnlyList<string> BuildCommandMenuItems(IEnumerable<string>? customCommands)
    {
        var items = new List<string>();
        if (customCommands != null)
        {
            foreach (string command in customCommands)
            {
                string trimmed = command.Trim();
                if (trimmed.Length > 0)
                    items.Add($" {trimmed} ");
            }
        }

        items.AddRange(BuiltInCommandMenuItems);
        return items;
    }

    public static IReadOnlyList<string> BuildCommandMenuItemsFromText(string? text) =>
        BuildCommandMenuItems(EnumerateLines(text));

    public static LegacyCommandMenuFileLoadResult LoadCommandMenuFile(string? filePath, bool deleteAfterLoad = true)
    {
        if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
        {
            return new LegacyCommandMenuFileLoadResult(
                FileFound: false,
                Deleted: false,
                FilePath: filePath ?? string.Empty,
                MenuItems: BuildCommandMenuItems(customCommands: null));
        }

        string text = ReadLegacyCommandMenuText(filePath);
        bool deleted = false;
        if (deleteAfterLoad)
        {
            File.Delete(filePath);
            deleted = !File.Exists(filePath);
        }

        return new LegacyCommandMenuFileLoadResult(
            FileFound: true,
            Deleted: deleted,
            FilePath: filePath,
            MenuItems: BuildCommandMenuItemsFromText(text));
    }

    public static LegacyChatCommandMenuRect GetCommandMenuRect(int itemCount)
    {
        int safeCount = Math.Max(0, itemCount);
        int height = CommandMenuRowHeight * safeCount + CommandMenuVerticalPadding;
        return new LegacyChatCommandMenuRect(
            CommandMenuLeft,
            CommandMenuScreenBottom - height,
            CommandMenuWidth,
            height);
    }

    public static bool TryGetCommandMenuIndex(
        LegacyChatCommandMenuRect rect,
        int itemCount,
        int x,
        int y,
        out int selectedIndex)
    {
        selectedIndex = -1;
        if (itemCount <= 0 || !rect.Contains(x, y))
            return false;

        int row = (y - rect.Top - CommandMenuSelectionTopBias) / CommandMenuRowHeight;
        if ((uint)row >= (uint)itemCount)
            return false;

        selectedIndex = row;
        return true;
    }

    public static bool TryBuildCommandMenuSelectionRect(
        LegacyChatCommandMenuRect rect,
        int itemCount,
        int selectedIndex,
        out LegacyChatCommandMenuSelectionRect selection)
    {
        if (itemCount <= 0 || (uint)selectedIndex >= (uint)itemCount)
        {
            selection = default;
            return false;
        }

        int width = rect.Width - CommandMenuSelectionHorizontalInset;
        int height = CommandMenuRowHeight + CommandMenuSelectionHeightExtra;
        if (width <= 0 || height <= 0)
        {
            selection = default;
            return false;
        }

        selection = new LegacyChatCommandMenuSelectionRect(
            rect.Left + CommandMenuSelectionOffsetX,
            rect.Top + selectedIndex * CommandMenuRowHeight + CommandMenuSelectionOffsetY,
            width,
            height,
            CommandMenuSelectionTColor);
        return true;
    }

    public static int GetCommandMenuTextTColor(int itemIndex, int selectedIndex, bool disabled = false)
    {
        if (disabled)
            return CommandMenuDisabledTextTColor;

        return itemIndex == selectedIndex
            ? CommandMenuSelectedTextTColor
            : CommandMenuNormalTextTColor;
    }

    public static bool TryResolveCommandInput(IReadOnlyList<string> items, int selectedIndex, out string input)
    {
        input = string.Empty;
        int count = items.Count;
        if ((uint)selectedIndex >= (uint)count)
            return false;

        if (selectedIndex == count - 1)
            input = "@传 ";
        else if (selectedIndex == count - 2)
            input = "!!";
        else if (selectedIndex == count - 3)
            input = "!~";
        else if (selectedIndex == count - 4)
            input = "!";
        else
            input = items[selectedIndex].Trim();

        return input.Length > 0;
    }

    public static LegacyBottomHudButtonHintKind ToHintKind(LegacyBottomChatUtilityButtonKind kind) =>
        kind switch
        {
            LegacyBottomChatUtilityButtonKind.AutoSay => LegacyBottomHudButtonHintKind.AutoSay,
            LegacyBottomChatUtilityButtonKind.Command => LegacyBottomHudButtonHintKind.Command,
            LegacyBottomChatUtilityButtonKind.HideChat => LegacyBottomHudButtonHintKind.HideChat,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };

    public static bool TryFromHintKind(LegacyBottomHudButtonHintKind hintKind, out LegacyBottomChatUtilityButtonKind kind)
    {
        switch (hintKind)
        {
            case LegacyBottomHudButtonHintKind.AutoSay:
                kind = LegacyBottomChatUtilityButtonKind.AutoSay;
                return true;
            case LegacyBottomHudButtonHintKind.Command:
                kind = LegacyBottomChatUtilityButtonKind.Command;
                return true;
            case LegacyBottomHudButtonHintKind.HideChat:
                kind = LegacyBottomChatUtilityButtonKind.HideChat;
                return true;
            default:
                kind = default;
                return false;
        }
    }

    public static bool HintDrawsLeft(LegacyBottomChatUtilityButtonKind kind) =>
        kind is LegacyBottomChatUtilityButtonKind.AutoSay or LegacyBottomChatUtilityButtonKind.Command;

    private static int GetOrder(LegacyBottomChatUtilityButtonKind kind) =>
        kind switch
        {
            LegacyBottomChatUtilityButtonKind.AutoSay => AutoSayOrder,
            LegacyBottomChatUtilityButtonKind.Command => CommandOrder,
            LegacyBottomChatUtilityButtonKind.HideChat => CommandOrder,
            _ => 0
        };

    private static string ReadLegacyCommandMenuText(string filePath)
    {
        byte[] bytes = File.ReadAllBytes(filePath);
        if (bytes.Length == 0)
            return string.Empty;

        try
        {
            return StripBom(Utf8NoBomStrict.GetString(bytes));
        }
        catch (DecoderFallbackException)
        {
            return StripBom(GbkEncoding.Instance.GetString(bytes));
        }
    }

    private static string StripBom(string text) =>
        text.Length > 0 && text[0] == '\uFEFF' ? text[1..] : text;

    private static IEnumerable<string> EnumerateLines(string? text)
    {
        if (string.IsNullOrEmpty(text))
            yield break;

        using var reader = new StringReader(text);
        string? line;
        while ((line = reader.ReadLine()) != null)
            yield return line;
    }
}
