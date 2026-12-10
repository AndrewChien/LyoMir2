namespace MirClient.Core.Systems;

public enum LegacyChatImeProxySyncReason
{
    TextChanged = 0,
    SelectionChanged = 1,
    CompositionCommitted = 2,
    CompositionCanceled = 3,
    FocusLost = 4
}

public readonly record struct LegacyChatImeProxySyncState(
    string Text,
    int SelectionStartChar,
    int SelectionLengthChar,
    int CaretBytePosition,
    int SelectionStartByte,
    int SelectionLengthByte)
{
    public bool HasSelection => SelectionLengthByte > 0;
}

public static class LegacyChatImeProxySyncRules
{
    public static bool ShouldAcceptProxyFlush(
        bool chatInputActive,
        bool proxyEnabled,
        bool syncing,
        bool disposed) =>
        chatInputActive && proxyEnabled && !syncing && !disposed;

    public static bool ShouldRefocusLegacyEditAfterFlush(LegacyChatImeProxySyncReason reason) =>
        reason != LegacyChatImeProxySyncReason.FocusLost;

    public static bool ShouldLetProxyHandleCompositionCommand(
        bool proxyFocused,
        bool compositionActive,
        bool ctrl,
        bool alt) =>
        proxyFocused && compositionActive && !ctrl && !alt;

    public static LegacyChatImeProxySyncState ResolveProxyState(
        string? proxyText,
        int selectionStartChar,
        int selectionLengthChar)
    {
        string text = proxyText ?? string.Empty;
        int startChar = Math.Clamp(selectionStartChar, 0, text.Length);
        int endChar = Math.Clamp(startChar + Math.Max(0, selectionLengthChar), startChar, text.Length);
        int selectionStartByte = LegacyDMessageTextRules.GetEditByteIndexFromCharIndex(text, startChar);
        int selectionEndByte = LegacyDMessageTextRules.GetEditByteIndexFromCharIndex(text, endChar);

        return new LegacyChatImeProxySyncState(
            text,
            startChar,
            endChar - startChar,
            selectionEndByte,
            selectionStartByte,
            Math.Max(0, selectionEndByte - selectionStartByte));
    }
}
