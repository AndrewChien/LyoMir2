namespace MirClient.Core.Systems;

public enum LegacyBottomHudTextKind
{
    Hp,
    Mp,
    MapCoordinate,
    Level,
    Clock,
    HeroGlory
}

public readonly record struct LegacyBottomHudTextLine(
    LegacyBottomHudTextKind Kind,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    bool Bold,
    bool DrawShadow);

public readonly record struct LegacyBottomHudMeterRect(
    int X,
    int Y,
    int Width,
    int Height);

public enum LegacyBottomHudHintKind
{
    Level,
    Experience,
    Weight,
    Vigour
}

public readonly record struct LegacyBottomHudHint(
    LegacyBottomHudHintKind Kind,
    string Text,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp);

public readonly record struct LegacyBottomHudHintRect(
    LegacyBottomHudHintKind Kind,
    int X,
    int Y,
    int Width,
    int Height)
{
    public bool Contains(int x, int y) =>
        x >= X && x < X + Width && y >= Y && y < Y + Height;
}

public static class LegacyBottomHudTextRules
{
    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClWhite = LegacyTextRenderingRules.ClWhite;

    public const int HpX = 28;
    public const int MpX = 88;
    public const int VitalYFromBottom = 37;

    public const int MapX = 20;
    public const int MapYFromBottom = 17;

    public const int LevelRightInset = 140;
    public const int LevelYFromBottom = 104;

    public const int ClockRightInset = 128;
    public const int ClockYFromBottom = 21;

    public const int HeroGloryRightInset = 39;
    public const int HeroGloryYFromBottom = 95;

    public const int ExpMeterRightInset = 134;
    public const int ExpMeterYFromBottom = 73;
    public const int WeightMeterRightInset = 134;
    public const int WeightMeterYFromBottom = 40;
    public const int MeterWidth = 72;
    public const int MeterHeight = 14;

    public const int BaseScreenWidth = 800;
    public const int LevelHintLocalLeft = 664;
    public const int LevelHintLocalTop = 144;
    public const int LevelHintWidth = 34;
    public const int LevelHintHeight = 14;
    public const int ExpHintLocalLeft = 666;
    public const int ExpHintLocalTop = 178;
    public const int WeightHintLocalLeft = 666;
    public const int WeightHintLocalTop = 212;

    public static LegacyBottomHudTextLine BuildHpLine(int hp, int maxHp, int screenHeight) =>
        BoldLine(
            LegacyBottomHudTextKind.Hp,
            FormatMinMax(hp, maxHp),
            HpX,
            screenHeight - VitalYFromBottom);

    public static LegacyBottomHudTextLine BuildMpLine(int mp, int maxMp, int screenHeight) =>
        BoldLine(
            LegacyBottomHudTextKind.Mp,
            FormatMinMax(mp, maxMp),
            MpX,
            screenHeight - VitalYFromBottom);

    public static LegacyBottomHudTextLine BuildMapCoordinateLine(string? mapTitle, int x, int y, int screenHeight) =>
        BoldLine(
            LegacyBottomHudTextKind.MapCoordinate,
            $"{(mapTitle ?? string.Empty).Trim()} {x}:{y}",
            MapX,
            screenHeight - MapYFromBottom);

    public static LegacyBottomHudTextLine BuildMapTitleOnlyLine(string? mapTitle, int screenHeight) =>
        BoldLine(
            LegacyBottomHudTextKind.MapCoordinate,
            (mapTitle ?? string.Empty).Trim(),
            MapX,
            screenHeight - MapYFromBottom);

    public static LegacyBottomHudTextLine BuildLevelLine(int level, int screenWidth, int screenHeight) =>
        PlainLine(
            LegacyBottomHudTextKind.Level,
            Math.Max(0, level).ToString(System.Globalization.CultureInfo.InvariantCulture),
            screenWidth - LevelRightInset,
            screenHeight - LevelYFromBottom);

    public static LegacyBottomHudTextLine BuildClockLine(DateTime time, int screenWidth, int screenHeight) =>
        PlainLine(
            LegacyBottomHudTextKind.Clock,
            time.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture),
            screenWidth - ClockRightInset,
            screenHeight - ClockYFromBottom);

    public static LegacyBottomHudTextLine BuildHeroGloryLine(int gloryPoint, int screenWidth, int screenHeight) =>
        PlainLine(
            LegacyBottomHudTextKind.HeroGlory,
            Math.Max(0, gloryPoint).ToString(System.Globalization.CultureInfo.InvariantCulture),
            screenWidth - HeroGloryRightInset,
            screenHeight - HeroGloryYFromBottom);

    public static LegacyBottomHudMeterRect GetExpMeterRect(int screenWidth, int screenHeight) =>
        new(
            screenWidth - ExpMeterRightInset,
            screenHeight - ExpMeterYFromBottom,
            MeterWidth,
            MeterHeight);

    public static LegacyBottomHudMeterRect GetWeightMeterRect(int screenWidth, int screenHeight) =>
        new(
            screenWidth - WeightMeterRightInset,
            screenHeight - WeightMeterYFromBottom,
            MeterWidth,
            MeterHeight);

    public static LegacyBottomHudHintRect GetLevelHintRect(int screenWidth, int bottomTop) =>
        new(
            LegacyBottomHudHintKind.Level,
            screenWidth - BaseScreenWidth + LevelHintLocalLeft,
            bottomTop + LevelHintLocalTop,
            LevelHintWidth,
            LevelHintHeight);

    public static LegacyBottomHudHintRect GetExperienceHintRect(int screenWidth, int bottomTop) =>
        new(
            LegacyBottomHudHintKind.Experience,
            screenWidth - BaseScreenWidth + ExpHintLocalLeft,
            bottomTop + ExpHintLocalTop,
            MeterWidth,
            MeterHeight);

    public static LegacyBottomHudHintRect GetWeightHintRect(int screenWidth, int bottomTop) =>
        new(
            LegacyBottomHudHintKind.Weight,
            screenWidth - BaseScreenWidth + WeightHintLocalLeft,
            bottomTop + WeightHintLocalTop,
            MeterWidth,
            MeterHeight);

    public static bool TryBuildHint(
        int mouseX,
        int mouseY,
        int screenWidth,
        int bottomTop,
        int level,
        int exp,
        int maxExp,
        int weight,
        int maxWeight,
        out LegacyBottomHudHint hint)
    {
        LegacyBottomHudHintRect levelRect = GetLevelHintRect(screenWidth, bottomTop);
        if (levelRect.Contains(mouseX, mouseY))
        {
            hint = BuildHint(
                LegacyBottomHudHintKind.Level,
                $"当前等级{Math.Max(0, level).ToString(System.Globalization.CultureInfo.InvariantCulture)}",
                levelRect);
            return true;
        }

        LegacyBottomHudHintRect expRect = GetExperienceHintRect(screenWidth, bottomTop);
        if (expRect.Contains(mouseX, mouseY) && maxExp > 0)
        {
            hint = BuildHint(
                LegacyBottomHudHintKind.Experience,
                $"当前经验{FormatPercent(exp, maxExp)}%",
                expRect);
            return true;
        }

        LegacyBottomHudHintRect weightRect = GetWeightHintRect(screenWidth, bottomTop);
        if (weightRect.Contains(mouseX, mouseY) && maxWeight > 0)
        {
            hint = BuildHint(
                LegacyBottomHudHintKind.Weight,
                $"包裹负重{FormatPercent(weight, maxWeight)}%",
                weightRect);
            return true;
        }

        hint = default;
        return false;
    }

    public static string FormatMinMax(int value, int max)
    {
        int safeMax = Math.Max(0, max);
        int safeValue = Math.Clamp(value, 0, safeMax);
        return $"{safeValue.ToString(System.Globalization.CultureInfo.InvariantCulture)}/{safeMax.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
    }

    private static LegacyBottomHudTextLine BoldLine(
        LegacyBottomHudTextKind kind,
        string text,
        int x,
        int y) =>
        new(kind, text, x, y, ClWhite, ClBlack, Bold: true, DrawShadow: true);

    private static LegacyBottomHudTextLine PlainLine(
        LegacyBottomHudTextKind kind,
        string text,
        int x,
        int y) =>
        new(kind, text, x, y, ClWhite, ClBlack, Bold: false, DrawShadow: false);

    private static LegacyBottomHudHint BuildHint(
        LegacyBottomHudHintKind kind,
        string text,
        LegacyBottomHudHintRect rect) =>
        new(kind, text, rect.X, rect.Y, ClBlack, DrawUp: true);

    private static string FormatPercent(int value, int max)
    {
        double ratio = max > 0 ? value * 100.0 / max : 0.0;
        return ratio.ToString("F2", System.Globalization.CultureInfo.InvariantCulture);
    }
}
