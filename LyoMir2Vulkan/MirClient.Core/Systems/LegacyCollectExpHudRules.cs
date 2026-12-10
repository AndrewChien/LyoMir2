namespace MirClient.Core.Systems;

public enum LegacyCollectExpHudBarKind
{
    Experience,
    InnerPower
}

public readonly record struct LegacyCollectExpHudRect(
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyCollectExpHudImage(
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyCollectExpHudCrop(
    LegacyCollectExpHudBarKind Kind,
    int ImageIndex,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public readonly record struct LegacyCollectExpHudSparkle(
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyCollectExpHudHint(
    string Text,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp);

public static class LegacyCollectExpHudRules
{
    public const int MinLevel = 1;
    public const int MaxLevel = 4;

    public const int PanelBaseImageIndex = 463;
    public const int StateButtonImageBaseIndex = 466;
    public const int BarImageBaseIndex = 474;
    public const int BarOverlayOffset = 8;
    public const int LevelImageStride = 2;

    public const int PanelLeft = 10;
    public const int ScreenBottomReservedHeight = 250;
    public const int StateButtonLeft = 11;
    public const int StateButtonTop = 27;
    public const int ExperienceBarLeft = 16;
    public const int InnerPowerBarLeft = 27;
    public const int BarTop = 62;

    public const int ExpShineIntervalMs = 150;
    public const int StateButtonShineIntervalMs = 300;
    public const int ExpShineCount = 20;
    public const int NormalSparkleBaseImageIndex = 495;
    public const int NormalSparkleLevelStride = 8;
    public const int FullLevelSparkleBaseImageIndex = 525;

    public const int NormalSparkleFrameCount = 3;
    public const int FullLevelSparkleFrameCount = 4;

    public const int ExpHintOffsetX = 40;
    public const int ExpHintOffsetY = 60;
    public const int StateHintOffsetX = 50;
    public const int StateHintOffsetY = 30;
    public const int HintColorTColor = LegacyTextRenderingRules.ClWhite;

    public const string ReleaseHintText = "点击释放经验及内功经验";
    public const string WaitingReleaseHintText = "当经验池散发着光辉时，点击释放经验及内功经验";

    public static bool IsVisibleLevel(int level) =>
        level is >= MinLevel and <= MaxLevel;

    public static bool ShouldShowPanel(int level) =>
        IsVisibleLevel(level);

    public static bool ShouldShowStateButton(int level) =>
        level is >= 2 and <= MaxLevel;

    public static bool CanRelease(int level) =>
        ShouldShowStateButton(level);

    public static int GetPanelImageIndex(int level) =>
        PanelBaseImageIndex + level;

    public static int GetStateButtonBaseImageIndex(int level) =>
        StateButtonImageBaseIndex + level * LevelImageStride;

    public static int GetStateButtonImageIndex(int level, bool shineOn) =>
        GetStateButtonBaseImageIndex(level) + (shineOn ? 1 : 0);

    public static int GetBarBaseImageIndex(int level) =>
        BarImageBaseIndex + level * LevelImageStride;

    public static int GetBarImageIndex(int level, bool shineOn) =>
        GetBarBaseImageIndex(level) + (shineOn ? 1 : 0);

    public static int GetBarOverlayImageIndex(int level, bool shineOn) =>
        GetBarBaseImageIndex(level) + BarOverlayOffset + (shineOn ? 1 : 0);

    public static LegacyCollectExpHudRect GetPanelRect(int screenHeight, int panelWidth, int panelHeight) =>
        new(
            PanelLeft,
            (screenHeight - ScreenBottomReservedHeight - panelHeight) / 2,
            Math.Max(0, panelWidth),
            Math.Max(0, panelHeight));

    public static LegacyCollectExpHudImage GetPanelImage(int level, LegacyCollectExpHudRect panelRect) =>
        new(GetPanelImageIndex(level), panelRect.X, panelRect.Y);

    public static LegacyCollectExpHudRect GetStateButtonRect(
        LegacyCollectExpHudRect panelRect,
        int width,
        int height) =>
        new(
            panelRect.X + StateButtonLeft,
            panelRect.Y + StateButtonTop,
            Math.Max(0, width),
            Math.Max(0, height));

    public static LegacyCollectExpHudRect GetBarRect(
        LegacyCollectExpHudBarKind kind,
        LegacyCollectExpHudRect panelRect,
        int width,
        int height)
    {
        int left = kind == LegacyCollectExpHudBarKind.Experience ? ExperienceBarLeft : InnerPowerBarLeft;
        return new(
            panelRect.X + left,
            panelRect.Y + BarTop,
            Math.Max(0, width),
            Math.Max(0, height));
    }

    public static int GetOverlaySourceHeight(int textureHeight, uint value, uint maxValue)
    {
        if (textureHeight <= 0)
            return 0;

        if (maxValue == 0)
            return textureHeight;

        double consumed = textureHeight / (double)maxValue * value;
        int sourceHeight = textureHeight - (int)Math.Round(consumed);
        return Math.Clamp(sourceHeight, 0, textureHeight);
    }

    public static bool TryBuildBarOverlayCrop(
        LegacyCollectExpHudBarKind kind,
        int imageIndex,
        int textureWidth,
        int textureHeight,
        LegacyCollectExpHudRect barRect,
        uint value,
        uint maxValue,
        out LegacyCollectExpHudCrop crop)
    {
        int sourceHeight = GetOverlaySourceHeight(textureHeight, value, maxValue);
        if (textureWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        crop = new LegacyCollectExpHudCrop(
            kind,
            imageIndex,
            SourceLeft: 0,
            SourceTop: 0,
            SourceWidth: textureWidth,
            SourceHeight: sourceHeight,
            DestinationX: barRect.X,
            DestinationY: barRect.Y);
        return true;
    }

    public static bool IsFullLevelReady(int level, uint exp, uint expMax, uint ipExp, uint ipExpMax) =>
        level == MaxLevel &&
        expMax > 0 &&
        ipExpMax > 0 &&
        exp == expMax &&
        ipExp == ipExpMax;

    public static int GetSparkleFrameCount(int level) =>
        level == MaxLevel ? FullLevelSparkleFrameCount : NormalSparkleFrameCount;

    public static int NormalizeSparkleIndex(int level, int index)
    {
        int count = GetSparkleFrameCount(level);
        if (count <= 0)
            return 0;

        int value = index % count;
        return value < 0 ? value + count : value;
    }

    public static bool TryBuildSparkle(
        int level,
        int sparkleIndex,
        bool fullLevelReady,
        LegacyCollectExpHudRect panelRect,
        out LegacyCollectExpHudSparkle sparkle)
    {
        if (fullLevelReady)
        {
            int frame = NormalizeSparkleIndex(MaxLevel, sparkleIndex);
            sparkle = new LegacyCollectExpHudSparkle(
                FullLevelSparkleBaseImageIndex + frame,
                panelRect.X - 6,
                panelRect.Y);
            return true;
        }

        if (sparkleIndex < 0 || !ShouldShowStateButton(level))
        {
            sparkle = default;
            return false;
        }

        int normalFrame = NormalizeSparkleIndex(level, sparkleIndex);
        int imageIndex = NormalSparkleBaseImageIndex + (level - 1) * NormalSparkleLevelStride + normalFrame;
        int x = level == MaxLevel
            ? panelRect.X + StateButtonLeft - 16
            : panelRect.X + StateButtonLeft - 18;
        int y = level == MaxLevel
            ? panelRect.Y
            : panelRect.Y + StateButtonTop - 18;

        sparkle = new LegacyCollectExpHudSparkle(imageIndex, x, y);
        return true;
    }

    public static LegacyCollectExpHudHint BuildExpHint(
        LegacyCollectExpHudRect panelRect,
        uint exp,
        uint expMax,
        uint ipExp,
        uint ipExpMax) =>
        new(
            $"经验: {exp}/{expMax}\\内功: {ipExp}/{ipExpMax}",
            panelRect.X + ExpHintOffsetX,
            panelRect.Y + ExpHintOffsetY,
            HintColorTColor,
            DrawUp: false);

    public static LegacyCollectExpHudHint BuildStateHint(LegacyCollectExpHudRect panelRect, int level) =>
        new(
            level >= 2 ? ReleaseHintText : WaitingReleaseHintText,
            panelRect.X + StateHintOffsetX,
            panelRect.Y + StateHintOffsetY,
            HintColorTColor,
            DrawUp: false);

    public static bool Contains(LegacyCollectExpHudRect rect, int x, int y) =>
        rect.Width > 0 &&
        rect.Height > 0 &&
        x >= rect.X &&
        x < rect.X + rect.Width &&
        y >= rect.Y &&
        y < rect.Y + rect.Height;
}
