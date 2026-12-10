namespace MirClient.Core.Systems;

public enum LegacyBottomAccessoryHudElement
{
    DayNightIcon,
    DetectBoxPanel,
    ChatStretch
}

public readonly record struct LegacyBottomAccessoryHudLayout(
    LegacyBottomAccessoryHudElement Element,
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyBottomDetectBoxRect(
    int X,
    int Y,
    int Width,
    int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(int x, int y) =>
        x >= X && x < Right && y >= Y && y < Bottom;
}

public readonly record struct LegacyBottomDetectBoxShineState(
    int Index,
    long TickMs,
    int ImageIndex);

public static class LegacyBottomAccessoryHudRules
{
    public const int BottomPanelHeight = LegacyBottomHudButtonHintRules.BottomPanelHeight;

    public const int DayBrightMorning = 0;
    public const int DayBrightDay = 1;
    public const int DayBrightEvening = 2;
    public const int DayBrightNight = 3;
    public const int DayNightMorningImageIndex = 15;
    public const int DayNightDayImageIndex = 12;
    public const int DayNightEveningImageIndex = 13;
    public const int DayNightNightImageIndex = 14;
    public const int DayNightRightInset = 52;
    public const int DayNightTopOffset = 79;

    public const int DetectBoxPanelImageIndex = 896;
    public const int DetectBoxPanelX = 0;
    public const int DetectBoxPanelYFromBottom = 152 + 79;
    public const int DetectBoxButtonLeft = 1;
    public const int DetectBoxButtonTop = 55;
    public const int DetectBoxButtonWidth = 33;
    public const int DetectBoxButtonHeight = 30;
    public const int DetectBoxShineBaseImageIndex = 260;
    public const int DetectBoxShineInitialIndex = 5;
    public const long DetectBoxShineIntervalMs = 120;
    public const int DetectMovingItemIndex = 5000 + 500 + 50 + 10 + 1;
    public const int DetectBoxPutOnSeries = 1;
    public const int DetectBoxTakeOffSeries = 0;
    public const int DetectBoxUseThrottleMs = 500;

    public const int ChatStretchImageIndex = 20;
    public const int ChatStretchRightInset = 207;
    public const int ChatStretchYFromBottom = 127;

    public static int GetBottomTop(int screenHeight) =>
        screenHeight - BottomPanelHeight;

    public static bool TryGetDayNightIconImageIndex(int dayBright, out int imageIndex)
    {
        imageIndex = dayBright switch
        {
            DayBrightMorning => DayNightMorningImageIndex,
            DayBrightDay => DayNightDayImageIndex,
            DayBrightEvening => DayNightEveningImageIndex,
            DayBrightNight => DayNightNightImageIndex,
            _ => -1
        };

        return imageIndex >= 0;
    }

    public static bool TryGetDayNightIconLayout(
        int screenWidth,
        int screenHeight,
        int dayBright,
        out LegacyBottomAccessoryHudLayout layout)
    {
        if (!TryGetDayNightIconImageIndex(dayBright, out int imageIndex))
        {
            layout = default;
            return false;
        }

        layout = new LegacyBottomAccessoryHudLayout(
            LegacyBottomAccessoryHudElement.DayNightIcon,
            imageIndex,
            screenWidth - DayNightRightInset,
            GetBottomTop(screenHeight) + DayNightTopOffset);
        return true;
    }

    public static LegacyBottomAccessoryHudLayout GetDetectBoxPanelLayout(int screenHeight) =>
        new(
            LegacyBottomAccessoryHudElement.DetectBoxPanel,
            DetectBoxPanelImageIndex,
            DetectBoxPanelX,
            screenHeight - DetectBoxPanelYFromBottom);

    public static LegacyBottomDetectBoxRect GetDetectBoxButtonRect(int screenHeight) =>
        new(
            DetectBoxButtonLeft,
            GetBottomTop(screenHeight) + DetectBoxButtonTop,
            DetectBoxButtonWidth,
            DetectBoxButtonHeight);

    public static LegacyBottomDetectBoxRect GetDetectBoxCenteredRect(
        int screenHeight,
        int imageWidth,
        int imageHeight)
    {
        LegacyBottomDetectBoxRect button = GetDetectBoxButtonRect(screenHeight);
        int width = Math.Max(0, imageWidth);
        int height = Math.Max(0, imageHeight);
        return new LegacyBottomDetectBoxRect(
            button.X + ((button.Width - width) / 2),
            button.Y + ((button.Height - height) / 2),
            width,
            height);
    }

    public static bool TryAdvanceDetectBoxShine(
        int currentIndex,
        long currentTickMs,
        long nowMs,
        out LegacyBottomDetectBoxShineState state)
    {
        if (currentIndex <= 0)
        {
            state = default;
            return false;
        }

        int index = currentIndex;
        long tickMs = currentTickMs;
        if (nowMs - currentTickMs > DetectBoxShineIntervalMs)
        {
            tickMs = nowMs;
            index--;
        }

        state = new LegacyBottomDetectBoxShineState(
            index,
            tickMs,
            DetectBoxShineBaseImageIndex + index);
        return true;
    }

    public static LegacyBottomAccessoryHudLayout GetChatStretchLayout(int screenWidth, int screenHeight) =>
        new(
            LegacyBottomAccessoryHudElement.ChatStretch,
            ChatStretchImageIndex,
            screenWidth - ChatStretchRightInset,
            screenHeight - ChatStretchYFromBottom);
}
