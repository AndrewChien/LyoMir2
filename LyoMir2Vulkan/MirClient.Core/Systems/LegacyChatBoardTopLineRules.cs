using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public static class LegacyChatBoardTopLineRules
{
    public static int Clamp(int requestedTopLine, int lineCount)
    {
        if (lineCount <= 0)
            return 0;

        return Math.Clamp(requestedTopLine, 0, lineCount - 1);
    }

    public static int ApplyDelta(int currentTopLine, int lineCount, int deltaLines) =>
        Clamp(currentTopLine + deltaLines, lineCount);

    public static int ApplyWheel(
        int currentTopLine,
        int lineCount,
        int viewChatLine,
        int wheelDelta,
        MirLegacyShiftState shift,
        bool chatPanelVisible) =>
        MirLegacyChatWheelScroll.ApplyWheelDelta(
            currentTopLine,
            lineCount,
            viewChatLine,
            wheelDelta,
            shift,
            chatPanelVisible);

    public static int ApplyScrollButton(
        int currentTopLine,
        int lineCount,
        LegacyChatScrollHitKind button) =>
        button switch
        {
            LegacyChatScrollHitKind.PrevButton => LegacyChatBoardVisualRules.ApplyScrollPrevButton(currentTopLine, lineCount),
            LegacyChatScrollHitKind.NextButton => LegacyChatBoardVisualRules.ApplyScrollNextButton(currentTopLine, lineCount),
            _ => Clamp(currentTopLine, lineCount)
        };

    public static int ApplyScrollThumbPosition(int currentTopLine, int thumbPosition, int lineCount) =>
        lineCount > 1
            ? LegacyChatBoardVisualRules.ResolveScrollChatBoardTopFromPosition(thumbPosition, lineCount)
            : Clamp(currentTopLine, lineCount);

    public static int ApplyMoveButtonPosition(int currentTopLine, int movePosition, int lineCount) =>
        lineCount >= 2 && movePosition < lineCount
            ? Clamp(movePosition, lineCount)
            : Clamp(currentTopLine, lineCount);
}
