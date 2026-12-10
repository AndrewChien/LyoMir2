namespace MirClient.Core.LegacyUi;

public static class MirLegacyChatWheelScroll
{
    public const int DefaultViewChatLine = 9;

    public static int ApplyWheelDelta(
        int chatBoardTop,
        int chatLineCount,
        int viewChatLine,
        int wheelDelta,
        MirLegacyShiftState shift,
        bool chatPanelVisible)
    {
        if (chatLineCount <= 0)
            return 0;

        int maxTop = chatLineCount - 1;
        int top = Math.Clamp(chatBoardTop, 0, maxTop);
        if (wheelDelta == 0)
            return top;

        int pageStep = Math.Max(1, viewChatLine);
        if (wheelDelta > 0)
        {
            if (shift.HasFlag(MirLegacyShiftState.Ctrl))
                return top > pageStep ? top - pageStep : 0;

            return chatPanelVisible ? Math.Max(0, top - 3) : Math.Max(0, top - 1);
        }

        if (shift.HasFlag(MirLegacyShiftState.Ctrl))
            return top + pageStep < maxTop ? top + pageStep : maxTop;

        return chatPanelVisible ? top + Math.Min(3, maxTop - top) : Math.Min(maxTop, top + 1);
    }
}
