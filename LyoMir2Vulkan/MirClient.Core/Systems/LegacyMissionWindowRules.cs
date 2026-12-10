using MirClient.Core.LegacyUi;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMissionWindowRect(int Left, int Top, int Width, int Height);

public static class LegacyMissionWindowRules
{
    public const int WindowRightInset = 328;
    public const int WindowTop = 0;
    public const int WindowImageIndex = 280;
    public const int CloseButtonLeft = 308;
    public const int CloseButtonTop = 4;
    public const int CloseButtonImageIndex = 64;
    public const int TabLeft = 20;
    public const int TabTop = 40;
    public const int TabStride = 56;
    public const int TabImageIndex = 286;
    public const int ActiveTabImageIndex = 287;
    public const int TitleScrollUpLeft = 288;
    public const int TitleScrollUpTop = 140;
    public const int TitleScrollDownLeft = 288;
    public const int TitleScrollDownTop = 160;
    public const int DetailScrollUpLeft = 288;
    public const int DetailScrollUpTop = 305;
    public const int DetailScrollDownLeft = 288;
    public const int DetailScrollDownTop = 325;
    public const int ScrollUpImageIndex = 292;
    public const int ScrollDownImageIndex = 294;
    public const int ListLeft = 27;
    public const int ListTop = 71;
    public const int DetailLeft = 27;
    public const int DetailTop = 220;
    public const int LineHeight = 16;
    public const int TitleHitHeightInclusive = 14;
    public const int CommandHitHeight = 14;
    public const int VisibleTitleLines = 7;
    public const int VisibleDetailLines = 8;
    public const long ClickThrottleMs = 500;
    public const long ScrollButtonClickThrottleMs = MirLegacyButton.DefaultClickThrottleMs;
    public const long CommandButtonClickThrottleMs = 0;
    public const MirLegacyClickSound RowSelectClickSound = MirLegacyClickSound.Glass;
    public const MirLegacyClickSound ScrollButtonClickSound = MirLegacyClickSound.Glass;
    public const MirLegacyClickSound CommandClickSound = MirLegacyClickSound.Glass;

    public static LegacyMissionWindowRect GetWindowRect(int screenWidth, int imageWidth, int imageHeight)
    {
        int left = Math.Clamp(screenWidth - WindowRightInset, 0, Math.Max(0, screenWidth - Math.Max(0, imageWidth)));
        return new LegacyMissionWindowRect(left, WindowTop, Math.Max(0, imageWidth), Math.Max(0, imageHeight));
    }

    public static bool IsCommandPressed(string command, string pressedCommand) =>
        string.Equals(command, pressedCommand, StringComparison.Ordinal);
}
