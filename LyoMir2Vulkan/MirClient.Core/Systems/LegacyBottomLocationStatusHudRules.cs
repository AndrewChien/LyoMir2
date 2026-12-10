namespace MirClient.Core.Systems;

public readonly record struct LegacyBottomLocationStatusHudLayout(
    LegacyBottomHudTextLine? MapLine,
    LegacyBottomHudTextLine ClockLine,
    LegacyAttackModeHudRect AttackModeButtonRect,
    LegacyAttackModeHudTextLine? AttackModeLine,
    bool DrawSafeZoneText);

public static class LegacyBottomLocationStatusHudRules
{
    public const bool SafeZoneFlagDrawsBottomText = false;

    public static LegacyBottomLocationStatusHudLayout BuildLayout(
        string? mapTitle,
        bool hasMyselfPosition,
        int myselfX,
        int myselfY,
        DateTime now,
        int screenWidth,
        int screenHeight,
        int bottomTop,
        bool heroHud,
        int attackMode,
        bool attackModeVisible,
        LegacyAttackModeHudVisualState attackModeState,
        bool canRunSafeZone)
    {
        LegacyBottomHudTextLine? mapLine = TryBuildMapLine(
            mapTitle,
            hasMyselfPosition,
            myselfX,
            myselfY,
            screenHeight,
            out LegacyBottomHudTextLine resolvedMapLine)
            ? resolvedMapLine
            : null;

        LegacyAttackModeHudTextLine? attackModeLine = TryBuildAttackModeTextLine(
            attackMode,
            attackModeVisible,
            screenWidth,
            bottomTop,
            heroHud,
            attackModeState,
            out LegacyAttackModeHudTextLine resolvedAttackModeLine)
            ? resolvedAttackModeLine
            : null;

        return new(
            mapLine,
            BuildClockLine(now, screenWidth, screenHeight),
            GetAttackModeButtonRect(screenWidth, bottomTop, heroHud),
            attackModeLine,
            ShouldDrawSafeZoneText(canRunSafeZone));
    }

    public static bool TryBuildMapLine(
        string? mapTitle,
        bool hasMyselfPosition,
        int myselfX,
        int myselfY,
        int screenHeight,
        out LegacyBottomHudTextLine line)
    {
        if (string.IsNullOrWhiteSpace(mapTitle))
        {
            line = default;
            return false;
        }

        string title = mapTitle.Trim();
        line = hasMyselfPosition
            ? LegacyBottomHudTextRules.BuildMapCoordinateLine(title, myselfX, myselfY, screenHeight)
            : LegacyBottomHudTextRules.BuildMapTitleOnlyLine(title, screenHeight);
        return true;
    }

    public static LegacyBottomHudTextLine BuildClockLine(DateTime time, int screenWidth, int screenHeight) =>
        LegacyBottomHudTextRules.BuildClockLine(time, screenWidth, screenHeight);

    public static LegacyAttackModeHudRect GetAttackModeButtonRect(int screenWidth, int bottomTop, bool heroHud) =>
        LegacyAttackModeHudTextRules.GetButtonRect(screenWidth, bottomTop, heroHud);

    public static bool TryBuildAttackModeTextLine(
        int mode,
        bool attackModeVisible,
        int screenWidth,
        int bottomTop,
        bool heroHud,
        LegacyAttackModeHudVisualState state,
        out LegacyAttackModeHudTextLine line)
    {
        if (!attackModeVisible)
        {
            line = default;
            return false;
        }

        return LegacyAttackModeHudTextRules.TryBuildTextLine(
            mode,
            screenWidth,
            bottomTop,
            heroHud,
            state,
            out line);
    }

    public static bool ShouldDrawSafeZoneText(bool canRunSafeZone) =>
        SafeZoneFlagDrawsBottomText && canRunSafeZone;
}
