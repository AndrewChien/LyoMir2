using MirClient.Protocol.Text;

namespace MirClient.Core.Systems;

public enum LegacyDMessageDialogSize
{
    Small = 0,
    Normal = 1,
    Tall = 2
}

public readonly record struct LegacyDMessageTextLayout(
    int BackgroundImageIndex,
    int NominalWidth,
    int NominalHeight,
    int MessageX,
    int MessageY,
    int ButtonBaseX,
    int ButtonY);

public readonly record struct LegacyDMessageVisualLine(
    string Text,
    int X,
    int Y,
    bool DrawText);

public readonly record struct LegacyDMessageEditLayout(
    int Left,
    int Top,
    int Width,
    int Height);

public readonly record struct LegacyDMessageEditSpan(
    int Left,
    int Top,
    int Width,
    int Height);

[Flags]
public enum LegacyDMessageButtonSet
{
    None = 0,
    Ok = 1,
    Cancel = 2,
    Yes = 4,
    No = 8
}

public enum LegacyDMessageButtonKind
{
    Ok,
    Cancel,
    Yes,
    No
}

public enum LegacyDMessageEditContextCommand
{
    Cut = 0,
    Copy = 1,
    Paste = 2,
    DeleteSelection = 3,
    SelectAll = 4
}

public readonly record struct LegacyDMessageButtonLayout(
    LegacyDMessageButtonKind Kind,
    int ImageIndex,
    int X,
    int Y,
    int Width,
    int Height);

public static class LegacyDMessageTextRules
{
    public const int FontSizeDip = LegacyTextRenderingRules.DefaultFontSizeDip;
    public const int LineHeight = LegacyTextRenderingRules.DefaultLineHeight;
    public const int ShadowOffsetX = LegacyTextRenderingRules.ShadowOffsetX;
    public const int ShadowOffsetY = LegacyTextRenderingRules.ShadowOffsetY;
    public const int ForegroundRgb = LegacyTextRenderingRules.ClWhite;
    public const int ShadowRgb = LegacyTextRenderingRules.ClBlack;
    public const LegacyTextDrawMode DrawMode = LegacyTextDrawMode.BoldOutline;
    public const int DefaultMaxCharsPerLine = 120;
    public const int EditSelectionRgb = 0x0000FF;
    public const int EditSelectionAlpha = 255;
    public const char EditPasswordChar = '*';
    public const int EditSelectedTextRgb = ForegroundRgb;
    public const int EditCaretRgb = 0xFFFFFF;
    public const int EditCaretWidth = 2;
    public const int EditTextHeight = 14;
    public const int EditScrollTrailingPadding = 3;
    public const long EditCaretBlinkMs = 400;
    public const int EditSelectionBackgroundDrawOrder = 0;
    public const int EditTextDrawOrder = 1;
    public const int EditSelectedTextDrawOrder = 2;
    public const int EditCaretDrawOrder = 3;
    public const int ButtonWidth = 92;
    public const int ButtonHeight = 28;
    public const int ButtonStepX = 92;
    public const int ButtonPressedImageOffset = 1;
    public const long ButtonClickThrottleMs = 150;
    public const int OkButtonImageIndex = 361;
    public const int YesButtonImageIndex = 363;
    public const int CancelButtonImageIndex = 365;
    public const int NoButtonImageIndex = 367;
    public const int EditContextMenuWidth = 105;
    public const int EditContextMenuItemCount = 5;
    public const int EditContextMenuLineSpace = 8;
    public const int EditContextMenuFontHeight = -12;
    public const int EditContextMenuRowHeight = -EditContextMenuFontHeight + EditContextMenuLineSpace;
    public const int EditContextMenuHeight = (EditContextMenuRowHeight * EditContextMenuItemCount) + 8;
    public const int EditContextMenuTextInsetX = EditContextMenuLineSpace;
    public const int EditContextMenuSelectionInsetX = 2;
    public const int EditContextMenuSelectionOffsetY = 2;
    public const int EditContextMenuSelectionExtraHeight = 5;

    public static bool TryGetDialogLayout(LegacyDMessageDialogSize dialogSize, out LegacyDMessageTextLayout layout)
    {
        layout = dialogSize switch
        {
            LegacyDMessageDialogSize.Small => new LegacyDMessageTextLayout(
                BackgroundImageIndex: 381,
                NominalWidth: 188,
                NominalHeight: 105,
                MessageX: 39,
                MessageY: 38,
                ButtonBaseX: 90,
                ButtonY: 36),
            LegacyDMessageDialogSize.Normal => new LegacyDMessageTextLayout(
                BackgroundImageIndex: 360,
                NominalWidth: 452,
                NominalHeight: 179,
                MessageX: 39,
                MessageY: 38,
                ButtonBaseX: 330,
                ButtonY: 126),
            LegacyDMessageDialogSize.Tall => new LegacyDMessageTextLayout(
                BackgroundImageIndex: 380,
                NominalWidth: 256,
                NominalHeight: 359,
                MessageX: 23,
                MessageY: 20,
                ButtonBaseX: 90,
                ButtonY: 305),
            _ => default
        };

        return layout.NominalWidth > 0 && layout.NominalHeight > 0;
    }

    public static int GetMaxMessageLinesBeforeButtons(LegacyDMessageTextLayout layout) =>
        Math.Max(1, (layout.ButtonY - layout.MessageY) / LineHeight);

    public static IReadOnlyList<LegacyDMessageButtonLayout> BuildButtonLayouts(
        LegacyDMessageButtonSet buttons,
        int dialogLeft,
        int dialogTop,
        int buttonBaseX,
        int buttonY)
    {
        Span<LegacyDMessageButtonKind> ordered = stackalloc LegacyDMessageButtonKind[4];
        int count = 0;

        if ((buttons & LegacyDMessageButtonSet.Cancel) != 0)
            ordered[count++] = LegacyDMessageButtonKind.Cancel;
        if ((buttons & LegacyDMessageButtonSet.No) != 0)
            ordered[count++] = LegacyDMessageButtonKind.No;
        if ((buttons & LegacyDMessageButtonSet.Yes) != 0)
            ordered[count++] = LegacyDMessageButtonKind.Yes;
        if ((buttons & LegacyDMessageButtonSet.Ok) != 0 || count == 0)
            ordered[count++] = LegacyDMessageButtonKind.Ok;

        var result = new List<LegacyDMessageButtonLayout>(count);
        int lx = buttonBaseX;
        for (int i = 0; i < count; i++)
        {
            LegacyDMessageButtonKind kind = ordered[i];
            result.Add(new LegacyDMessageButtonLayout(
                kind,
                GetButtonImageIndex(kind),
                dialogLeft + lx,
                dialogTop + buttonY,
                ButtonWidth,
                ButtonHeight));
            lx -= ButtonStepX;
        }

        result.Sort((left, right) => GetButtonPriority(left.Kind).CompareTo(GetButtonPriority(right.Kind)));
        return result;
    }

    public static int GetButtonImageIndex(LegacyDMessageButtonKind kind) =>
        kind switch
        {
            LegacyDMessageButtonKind.Ok => OkButtonImageIndex,
            LegacyDMessageButtonKind.Yes => YesButtonImageIndex,
            LegacyDMessageButtonKind.Cancel => CancelButtonImageIndex,
            LegacyDMessageButtonKind.No => NoButtonImageIndex,
            _ => OkButtonImageIndex
        };

    public static int GetButtonDrawImageIndex(LegacyDMessageButtonKind kind, bool down) =>
        GetButtonImageIndex(kind) + (down ? ButtonPressedImageOffset : 0);

    public static bool ShouldKeepButtonDownOnMouseMove(
        bool leftButtonDown,
        bool mouseCaptured,
        bool startedOnButton,
        bool stillInsideButton) =>
        leftButtonDown && mouseCaptured && startedOnButton && stillInsideButton;

    public static int GetButtonPriority(LegacyDMessageButtonKind kind) =>
        kind switch
        {
            LegacyDMessageButtonKind.Cancel => 0,
            LegacyDMessageButtonKind.No => 1,
            LegacyDMessageButtonKind.Yes => 2,
            LegacyDMessageButtonKind.Ok => 3,
            _ => 4
        };

    public static bool IsEditNumberOnlyAcceptedChar(char value) =>
        value is >= '0' and <= '9';

    public static bool ShouldApplyEditControlShortcut(bool numberOnly, char controlKey) =>
        !numberOnly && controlKey is >= (char)1 and <= (char)27;

    public static bool ShouldShowEditContextMenu(bool numberOnly, bool isHotKey = false) =>
        !numberOnly && !isHotKey;

    public static bool ShouldOpenEditContextMenuOnMouseUp(bool rightButton, bool numberOnly, bool isHotKey = false) =>
        rightButton && ShouldShowEditContextMenu(numberOnly, isHotKey);

    public static bool TryGetEditContextCommand(int itemIndex, out LegacyDMessageEditContextCommand command)
    {
        if ((uint)itemIndex >= EditContextMenuItemCount)
        {
            command = default;
            return false;
        }

        command = (LegacyDMessageEditContextCommand)itemIndex;
        return true;
    }

    public static bool TryGetEditContextCommandControlKey(
        LegacyDMessageEditContextCommand command,
        out char controlKey)
    {
        controlKey = command switch
        {
            LegacyDMessageEditContextCommand.Cut => (char)24,
            LegacyDMessageEditContextCommand.Copy => (char)3,
            LegacyDMessageEditContextCommand.Paste => (char)22,
            LegacyDMessageEditContextCommand.DeleteSelection => (char)8,
            _ => '\0'
        };

        return controlKey != '\0';
    }

    public static bool IsEditContextCommandEnabled(
        LegacyDMessageEditContextCommand command,
        bool hasSelection,
        bool hasText,
        bool hasClipboardText) =>
        command switch
        {
            LegacyDMessageEditContextCommand.Cut => hasText && hasSelection,
            LegacyDMessageEditContextCommand.Copy => hasText && hasSelection,
            LegacyDMessageEditContextCommand.Paste => hasClipboardText,
            LegacyDMessageEditContextCommand.DeleteSelection => hasText && hasSelection,
            LegacyDMessageEditContextCommand.SelectAll => hasText,
            _ => false
        };

    public static int GetEditContextMenuItemIndex(int menuTop, int y)
    {
        if (y < menuTop || y >= menuTop + EditContextMenuHeight)
            return -1;

        int itemIndex = (y - menuTop - EditContextMenuLineSpace + 2) / EditContextMenuRowHeight;
        return itemIndex >= 0 && itemIndex < EditContextMenuItemCount ? itemIndex : -1;
    }

    public static bool ShouldHideTextEditDuringDialog(bool textEditVisible) =>
        textEditVisible;

    public static bool ShouldConsumeTabInLegacyEdit(bool multiline) =>
        !multiline;

    public static bool ShouldUpdateEditSelectionOnMouseMove(
        bool leftButtonDown,
        bool shiftKeyDown,
        bool controlKeyDown,
        bool altKeyDown) =>
        leftButtonDown && !shiftKeyDown && !controlKeyDown && !altKeyDown;

    public static bool ShouldRestoreChatFocusAfterClose(bool chatEditVisible) =>
        chatEditVisible;

    public static bool TryResolveKeyDownButton(
        LegacyDMessageButtonSet buttons,
        bool enter,
        bool escape,
        out LegacyDMessageButtonKind kind)
    {
        LegacyDMessageButtonSet visibleButtons = buttons == LegacyDMessageButtonSet.None
            ? LegacyDMessageButtonSet.Ok
            : buttons;

        LegacyDMessageButtonKind? result = null;
        if (enter)
        {
            if ((visibleButtons & LegacyDMessageButtonSet.Ok) != 0)
                result = LegacyDMessageButtonKind.Ok;
            if ((visibleButtons & LegacyDMessageButtonSet.Yes) != 0)
                result = LegacyDMessageButtonKind.Yes;
        }
        else if (escape)
        {
            if ((visibleButtons & LegacyDMessageButtonSet.Cancel) != 0)
                result = LegacyDMessageButtonKind.Cancel;
            if ((visibleButtons & LegacyDMessageButtonSet.No) != 0)
                result = LegacyDMessageButtonKind.No;
        }

        if (result is { } resolved)
        {
            kind = resolved;
            return true;
        }

        kind = default;
        return false;
    }

    public static bool TryGetEditLayout(LegacyDMessageDialogSize dialogSize, out LegacyDMessageEditLayout layout)
    {
        layout = dialogSize == LegacyDMessageDialogSize.Normal
            ? new LegacyDMessageEditLayout(Left: 40, Top: 80, Width: 375, Height: 18)
            : default;

        return layout.Width > 0 && layout.Height > 0;
    }

    public static int UpdateEditStartTextX(int inputWidth, int widthBeforeCaret, int currentStartTextX)
    {
        int safeWidth = Math.Max(1, inputWidth);
        int safeWidthBeforeCaret = Math.Max(0, widthBeforeCaret);
        int startTextX = Math.Max(0, currentStartTextX);

        if (safeWidthBeforeCaret + EditScrollTrailingPadding - startTextX > safeWidth)
            startTextX = safeWidthBeforeCaret + EditScrollTrailingPadding - safeWidth;

        if (safeWidthBeforeCaret - startTextX < 0)
            startTextX += safeWidthBeforeCaret - startTextX;

        return Math.Max(0, startTextX);
    }

    public static int GetEditTextDrawLeft(int inputLeft, int startTextX) =>
        inputLeft - Math.Max(0, startTextX);

    public static int GetEditLegacyAnsiByteLength(string? text) =>
        string.IsNullOrEmpty(text) ? 0 : GbkEncoding.Instance.GetByteCount(text);

    public static string GetEditDisplayText(string? text, bool password, char passwordChar = EditPasswordChar)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        if (!password || passwordChar == '\0')
            return text;

        int byteCount = GetEditLegacyAnsiByteLength(text);
        return byteCount == 0 ? string.Empty : new string(passwordChar, byteCount);
    }

    public static int GetEditByteIndexFromCharIndex(string? text, int charIndex)
    {
        if (string.IsNullOrEmpty(text) || charIndex <= 0)
            return 0;

        int count = Math.Clamp(charIndex, 0, text.Length);
        return GetEditLegacyAnsiByteLength(text[..count]);
    }

    public static int GetEditCharIndexFromByteIndex(string? text, int byteIndex)
    {
        if (string.IsNullOrEmpty(text) || byteIndex <= 0)
            return 0;

        return GetEditCaretCharIndexFromByteIndex(text, Math.Clamp(byteIndex, 0, GetEditLegacyAnsiByteLength(text)));
    }

    public static int MeasureEditPrefixWidth(string? text, int charCount)
    {
        if (string.IsNullOrEmpty(text) || charCount <= 0)
            return 0;

        return GetEditByteIndexFromCharIndex(text, charCount) * LegacyTextRenderingRules.TextWidthAPlainCharWidth;
    }

    public static int MeasureEditDisplayPrefixWidth(string? sourceText, int sourceCharIndex, bool password)
    {
        if (string.IsNullOrEmpty(sourceText) || sourceCharIndex <= 0)
            return 0;

        if (password)
            return GetEditByteIndexFromCharIndex(sourceText, sourceCharIndex) * LegacyTextRenderingRules.TextWidthAPlainCharWidth;

        return MeasureEditPrefixWidth(sourceText, sourceCharIndex);
    }

    public static int GetEditCaretCharIndexFromClickX(string? text, int clickX)
    {
        if (string.IsNullOrEmpty(text))
            return 0;

        byte[] bytes = GbkEncoding.Instance.GetBytes(text);
        if (bytes.Length == 0)
            return 0;

        int clampedX = Math.Clamp(clickX, 0, bytes.Length * LegacyTextRenderingRules.TextWidthAPlainCharWidth);
        int bytePos = clampedX / LegacyTextRenderingRules.TextWidthAPlainCharWidth;
        if (bytePos >= bytes.Length)
            return text.Length;

        int byteIndex = GetLegacyEditByteType(bytes, bytePos) switch
        {
            LegacyEditByteType.Trail when bytePos % 2 == 0 =>
                clampedX % LegacyTextRenderingRules.TextWidthAPlainCharWidth >= 3 ? bytePos + 1 : bytePos - 1,
            LegacyEditByteType.Trail =>
                clampedX % (LegacyTextRenderingRules.TextWidthAPlainCharWidth * 2) >= LegacyTextRenderingRules.TextWidthAPlainCharWidth ? bytePos + 1 : bytePos - 1,
            _ => bytePos
        };

        return GetEditCaretCharIndexFromByteIndex(text, Math.Clamp(byteIndex, 0, bytes.Length));
    }

    public static int GetEditCaretByteIndexFromClickX(string? text, int clickX)
    {
        int charIndex = GetEditCaretCharIndexFromClickX(text, clickX);
        return GetEditByteIndexFromCharIndex(text, charIndex);
    }

    public static int MoveEditCaretCharIndexByLegacyByte(string? text, int caretCharIndex, int direction)
    {
        if (string.IsNullOrEmpty(text))
            return 0;
        if (direction == 0)
            return Math.Clamp(caretCharIndex, 0, text.Length);

        byte[] bytes = GbkEncoding.Instance.GetBytes(text);
        int totalBytes = bytes.Length;
        int currentByteIndex = Math.Clamp(GetEditByteIndexFromCharIndex(text, caretCharIndex), 0, totalBytes);
        if (direction > 0)
        {
            if (currentByteIndex >= totalBytes)
                return text.Length;

            int step = GetLegacyEditByteType(bytes, currentByteIndex) == LegacyEditByteType.Single ? 1 : 2;
            return GetEditCaretCharIndexFromByteIndex(text, Math.Min(totalBytes, currentByteIndex + step));
        }

        if (currentByteIndex <= 0)
            return 0;

        int previousByteIndex = currentByteIndex - 1;
        int previousStep = GetLegacyEditByteType(bytes, previousByteIndex) == LegacyEditByteType.Single ? 1 : 2;
        return GetEditCaretCharIndexFromByteIndex(text, Math.Max(0, currentByteIndex - previousStep));
    }

    public static string ClampEditInsertionToLegacyMaxBytes(
        string? currentText,
        string? insertion,
        int selectionStartChar,
        int selectionEndChar,
        int maxGbkBytes)
    {
        if (string.IsNullOrEmpty(insertion) || maxGbkBytes <= 0)
            return insertion ?? string.Empty;

        string current = currentText ?? string.Empty;
        int start = Math.Clamp(Math.Min(selectionStartChar, selectionEndChar), 0, current.Length);
        int end = Math.Clamp(Math.Max(selectionStartChar, selectionEndChar), 0, current.Length);
        int selectedBytes = start < end ? GetEditLegacyAnsiByteLength(current[start..end]) : 0;
        int availableBytes = maxGbkBytes - GetEditLegacyAnsiByteLength(current) + selectedBytes;
        if (availableBytes <= 0)
            return string.Empty;

        return TruncateEditTextToLegacyBytes(insertion, availableBytes);
    }

    public static string TruncateEditTextToLegacyBytes(string? text, int maxGbkBytes)
    {
        if (string.IsNullOrEmpty(text) || maxGbkBytes <= 0)
            return string.Empty;

        int total = 0;
        for (int i = 0; i < text.Length; i++)
        {
            int next = total + GbkEncoding.Instance.GetByteCount(text.AsSpan(i, 1).ToString());
            if (next > maxGbkBytes)
                return text[..i];

            total = next;
        }

        return text;
    }

    public static LegacyDMessageEditSpan GetEditTextClipSpan(
        int inputLeft,
        int inputTop,
        int inputWidth,
        int inputHeight) =>
        new(
            Left: inputLeft,
            Top: inputTop,
            Width: Math.Max(0, inputWidth),
            Height: Math.Max(0, inputHeight));

    public static bool TryGetEditSelectionSpan(
        int inputLeft,
        int inputTop,
        int inputWidth,
        int selectionStartWidth,
        int selectionEndWidth,
        int startTextX,
        out LegacyDMessageEditSpan span)
    {
        int startWidth = Math.Min(selectionStartWidth, selectionEndWidth);
        int endWidth = Math.Max(selectionStartWidth, selectionEndWidth);
        if (endWidth <= startWidth || inputWidth <= 0)
        {
            span = default;
            return false;
        }

        int left = Math.Max(inputLeft - 1, inputLeft + startWidth - 1 - startTextX);
        int right = Math.Min(inputLeft + inputWidth - 1, inputLeft + endWidth + 1 - startTextX);
        if (right <= left)
        {
            span = default;
            return false;
        }

        span = new LegacyDMessageEditSpan(left, inputTop - 1, right - left, EditTextHeight);
        return true;
    }

    public static LegacyDMessageEditSpan GetEditCaretSpan(
        int inputLeft,
        int inputTop,
        int widthBeforeCaret,
        int startTextX) =>
        new(
            Left: inputLeft + Math.Max(0, widthBeforeCaret) - Math.Max(0, startTextX),
            Top: inputTop - 1,
            Width: EditCaretWidth,
            Height: EditTextHeight);

    public static IReadOnlyList<LegacyDMessageVisualLine> BuildVisualLines(
        string? message,
        int originX,
        int originY,
        int maxLines,
        int maxCharsPerLine = DefaultMaxCharsPerLine)
    {
        if (string.IsNullOrEmpty(message) || maxLines <= 0)
            return Array.Empty<LegacyDMessageVisualLine>();

        int safeMaxChars = Math.Max(1, maxCharsPerLine);
        string normalized = NormalizeLineBreaks(message);
        var lines = new List<LegacyDMessageVisualLine>(Math.Min(maxLines, 8));
        string rest = normalized;

        while (rest.Length > 0 && lines.Count < maxLines)
        {
            int delimiter = rest.IndexOf('\\');
            string segment;
            if (delimiter >= 0)
            {
                segment = rest[..delimiter];
                rest = rest[(delimiter + 1)..];
            }
            else
            {
                segment = rest;
                rest = string.Empty;
            }

            if (segment.Length > safeMaxChars)
                segment = segment[..safeMaxChars] + "...";

            int lineY = originY + (lines.Count * LineHeight);
            lines.Add(new LegacyDMessageVisualLine(segment, originX, lineY, segment.Length > 0));
        }

        return lines;
    }

    private static string NormalizeLineBreaks(string message) =>
        message.Replace("\r\n", "\\").Replace('\r', '\\').Replace('\n', '\\');

    private enum LegacyEditByteType
    {
        Single,
        Lead,
        Trail
    }

    private static LegacyEditByteType GetLegacyEditByteType(byte[] bytes, int byteIndex)
    {
        if ((uint)byteIndex >= (uint)bytes.Length)
            return LegacyEditByteType.Single;

        for (int i = 0; i < bytes.Length; i++)
        {
            if (IsLegacyAnsiLeadByte(bytes[i]) && i + 1 < bytes.Length)
            {
                if (byteIndex == i)
                    return LegacyEditByteType.Lead;
                if (byteIndex == i + 1)
                    return LegacyEditByteType.Trail;

                i++;
                continue;
            }

            if (byteIndex == i)
                return LegacyEditByteType.Single;
        }

        return LegacyEditByteType.Single;
    }

    private static bool IsLegacyAnsiLeadByte(byte value) => value >= 0x80;

    private static int GetEditCaretCharIndexFromByteIndex(string text, int byteIndex)
    {
        int total = 0;
        for (int i = 0; i < text.Length; i++)
        {
            int next = total + GbkEncoding.Instance.GetByteCount(text.AsSpan(i, 1).ToString());
            if (byteIndex < next)
                return i;
            if (byteIndex == next)
                return i + 1;

            total = next;
        }

        return text.Length;
    }
}
