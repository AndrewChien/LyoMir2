namespace MirClient.Core.Systems;

public readonly record struct LegacyChatInputEditCommandResult(
    string Text,
    int SelectionStart,
    int SelectionLength,
    string ClipboardText,
    bool ShouldSetClipboard,
    bool Handled)
{
    public bool TextChanged(string currentText) =>
        !string.Equals(Text, currentText ?? string.Empty, StringComparison.Ordinal);
}

public static class LegacyChatInputEditRules
{
    public const int Left = 210;
    public const int TopOffsetFromBottom = 16;
    public const int Height = 12;
    public const int MaxLengthBytes = 255;
    public const string FontName = LegacyTextRenderingRules.DefaultFontName;
    public const int FontSize = 9;
    public const int TextColor = LegacyTextRenderingRules.ClBlack;
    public const int CaretColor = LegacyTextRenderingRules.ClBlack;
    public const int SelectionTextColor = LegacyTextRenderingRules.ClWhite;
    public const int HintTextColor = 0x808080;
    public const byte MiniCaret = 2;
    public const bool RightClickEnabled = true;
    public const string InputHint = "Ctrl+↑↓浏览历史记录";
    public const int HintRightPadding = 4;
    public const int TextHeight = LegacyTextRenderingRules.TextHeightAPlainHeight;
    public const int CaretWidth = LegacyDMessageTextRules.EditCaretWidth;
    public const long CaretBlinkMs = LegacyDMessageTextRules.EditCaretBlinkMs;

    public const int ContextMenuItemCount = LegacyDMessageTextRules.EditContextMenuItemCount;

    public static readonly string[] ContextMenuCaptions =
    [
        " 剪切 (Ctrl+X) ",
        " 复制 (Ctrl+C) ",
        " 粘贴 (Ctrl+V) ",
        " 删除 (Delete) ",
        " 全选 (Ctrl+A) "
    ];

    public static int GetWidth(int screenWidth) =>
        Math.Max(0, (Math.Max(0, screenWidth) / 2 - 207) * 2);

    public static int GetTextTop(int inputTop) =>
        inputTop - MiniCaret;

    public static int GetHintLeft(int inputLeft, int inputWidth, int hintTextWidth) =>
        inputLeft + Math.Max(0, inputWidth) - Math.Max(0, hintTextWidth) - HintRightPadding;

    public static bool IsCaretVisible(long elapsedMs) =>
        (Math.Max(0, elapsedMs) / CaretBlinkMs) % 2 == 0;

    public static LegacyDMessageEditSpan GetCaretSpan(
        int inputLeft,
        int inputTop,
        int widthBeforeCaret,
        int startTextX) =>
        new(
            inputLeft + Math.Max(0, widthBeforeCaret) - Math.Max(0, startTextX),
            inputTop - MiniCaret,
            CaretWidth,
            TextHeight);

    public static bool ShouldShowContextMenu(bool numberOnly = false, bool isHotKey = false) =>
        LegacyDMessageTextRules.ShouldShowEditContextMenu(numberOnly, isHotKey);

    public static bool ShouldOpenContextMenuOnMouseUp(bool rightButton, bool numberOnly = false, bool isHotKey = false) =>
        LegacyDMessageTextRules.ShouldOpenEditContextMenuOnMouseUp(rightButton, numberOnly, isHotKey);

    public static bool TryGetContextCommand(int itemIndex, out LegacyDMessageEditContextCommand command) =>
        LegacyDMessageTextRules.TryGetEditContextCommand(itemIndex, out command);

    public static bool TryGetContextCommandControlKey(
        LegacyDMessageEditContextCommand command,
        out char controlKey) =>
        LegacyDMessageTextRules.TryGetEditContextCommandControlKey(command, out controlKey);

    public static bool TryGetControlShortcutCommand(char controlKey, out LegacyDMessageEditContextCommand command)
    {
        command = controlKey switch
        {
            (char)1 => LegacyDMessageEditContextCommand.SelectAll,
            (char)3 => LegacyDMessageEditContextCommand.Copy,
            (char)8 => LegacyDMessageEditContextCommand.DeleteSelection,
            (char)22 => LegacyDMessageEditContextCommand.Paste,
            (char)24 => LegacyDMessageEditContextCommand.Cut,
            _ => default
        };

        return controlKey is (char)1 or (char)3 or (char)8 or (char)22 or (char)24;
    }

    public static bool IsContextCommandEnabled(
        LegacyDMessageEditContextCommand command,
        bool hasSelection,
        bool hasText,
        bool hasClipboardText,
        bool password = false)
    {
        if (password && command is LegacyDMessageEditContextCommand.Cut or LegacyDMessageEditContextCommand.Copy)
            return false;

        return LegacyDMessageTextRules.IsEditContextCommandEnabled(command, hasSelection, hasText, hasClipboardText);
    }

    public static string ClampInsertionToMaxBytes(
        string? currentText,
        string? insertion,
        int selectionStartChar,
        int selectionEndChar,
        int maxLengthBytes = MaxLengthBytes) =>
        LegacyDMessageTextRules.ClampEditInsertionToLegacyMaxBytes(
            currentText,
            insertion,
            selectionStartChar,
            selectionEndChar,
            maxLengthBytes);

    public static LegacyChatInputEditCommandResult ApplyContextCommand(
        string? text,
        int selectionStartChar,
        int selectionLengthChar,
        LegacyDMessageEditContextCommand command,
        string? clipboardText,
        bool password,
        int maxLengthBytes = MaxLengthBytes)
    {
        string current = text ?? string.Empty;
        int start = Math.Clamp(selectionStartChar, 0, current.Length);
        int length = Math.Clamp(selectionLengthChar, 0, current.Length - start);
        int end = start + length;

        LegacyChatInputEditCommandResult NoChange() =>
            new(current, start, length, string.Empty, ShouldSetClipboard: false, Handled: true);

        switch (command)
        {
            case LegacyDMessageEditContextCommand.Cut:
                if (password || length <= 0 || current.Length == 0)
                    return NoChange();

                return new(
                    current.Remove(start, length),
                    start,
                    SelectionLength: 0,
                    current.Substring(start, length),
                    ShouldSetClipboard: true,
                    Handled: true);

            case LegacyDMessageEditContextCommand.Copy:
                if (password || length <= 0 || current.Length == 0)
                    return NoChange();

                return new(
                    current,
                    start,
                    length,
                    current.Substring(start, length),
                    ShouldSetClipboard: true,
                    Handled: true);

            case LegacyDMessageEditContextCommand.Paste:
            {
                string insertion = ClampInsertionToMaxBytes(current, clipboardText, start, end, maxLengthBytes);
                if (insertion.Length == 0)
                    return NoChange();

                return new(
                    current[..start] + insertion + current[end..],
                    start + insertion.Length,
                    SelectionLength: 0,
                    ClipboardText: string.Empty,
                    ShouldSetClipboard: false,
                    Handled: true);
            }

            case LegacyDMessageEditContextCommand.DeleteSelection:
                if (length <= 0)
                    return NoChange();

                return new(
                    current.Remove(start, length),
                    start,
                    SelectionLength: 0,
                    ClipboardText: string.Empty,
                    ShouldSetClipboard: false,
                    Handled: true);

            case LegacyDMessageEditContextCommand.SelectAll:
                return current.Length == 0
                    ? NoChange()
                    : new(
                        current,
                        SelectionStart: 0,
                        current.Length,
                        ClipboardText: string.Empty,
                        ShouldSetClipboard: false,
                        Handled: true);

            default:
                return new(current, start, length, string.Empty, ShouldSetClipboard: false, Handled: false);
        }
    }
}
