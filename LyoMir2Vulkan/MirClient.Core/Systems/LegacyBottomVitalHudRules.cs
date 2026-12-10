namespace MirClient.Core.Systems;

public enum LegacyBottomVitalHudBranch
{
    Normal,
    WarriorLowLevel
}

public readonly record struct LegacyBottomVitalHudImageLayout(
    int ImageIndex,
    int X,
    int Y);

public readonly record struct LegacyBottomVitalHudCrop(
    int ImageIndex,
    int SourceLeft,
    int SourceTop,
    int SourceWidth,
    int SourceHeight,
    int DestinationX,
    int DestinationY);

public static class LegacyBottomVitalHudRules
{
    public const int NormalImageIndex = 4;
    public const int WarriorLowLevelBackgroundImageIndex = 5;
    public const int WarriorLowLevelFillImageIndex = 6;

    public const int WarriorJob = 0;
    public const int WarriorLowLevelMaxExclusive = 28;

    public const int BottomPanelHeight = LegacyBottomHudButtonHintRules.BottomPanelHeight;
    public const int NormalX = 40;
    public const int NormalTop = 91;
    public const int WarriorLowLevelX = 38;
    public const int WarriorLowLevelTop = 90;
    public const int WarriorLowLevelRightCrop = 2;

    public static bool ShouldDraw(int maxHp, int maxMp) =>
        maxHp > 0 && maxMp > 0;

    public static bool UsesWarriorLowLevelBranch(int job, int level) =>
        job == WarriorJob && level < WarriorLowLevelMaxExclusive;

    public static LegacyBottomVitalHudBranch ResolveBranch(int job, int level) =>
        UsesWarriorLowLevelBranch(job, level)
            ? LegacyBottomVitalHudBranch.WarriorLowLevel
            : LegacyBottomVitalHudBranch.Normal;

    public static int GetBottomTop(int screenHeight) =>
        Math.Max(0, Math.Max(0, screenHeight) - BottomPanelHeight);

    public static LegacyBottomVitalHudImageLayout GetNormalLayout(int screenHeight) =>
        new(NormalImageIndex, NormalX, GetBottomTop(screenHeight) + NormalTop);

    public static LegacyBottomVitalHudImageLayout GetWarriorLowLevelBackgroundLayout(int screenHeight) =>
        new(
            WarriorLowLevelBackgroundImageIndex,
            WarriorLowLevelX,
            GetBottomTop(screenHeight) + WarriorLowLevelTop);

    public static LegacyBottomVitalHudImageLayout GetWarriorLowLevelFillLayout(int screenHeight) =>
        new(
            WarriorLowLevelFillImageIndex,
            WarriorLowLevelX,
            GetBottomTop(screenHeight) + WarriorLowLevelTop);

    public static int GetWarriorLowLevelSourceWidth(int textureWidth) =>
        Math.Max(0, textureWidth - WarriorLowLevelRightCrop);

    public static int GetNormalHpSourceWidth(int textureWidth) =>
        Math.Max(0, textureWidth / 2 - 1);

    public static int GetNormalMpSourceLeft(int textureWidth) =>
        Math.Max(0, textureWidth / 2 + 1);

    public static int GetNormalMpSourceWidth(int textureWidth)
    {
        int sourceLeft = GetNormalMpSourceLeft(textureWidth);
        int sourceRight = textureWidth - 1;
        return Math.Max(0, sourceRight - sourceLeft);
    }

    public static int GetFillSourceTop(int textureHeight, int value, int maxValue)
    {
        if (textureHeight <= 0 || value <= 0 || maxValue <= 0)
            return Math.Max(0, textureHeight);

        int safeValue = Math.Clamp(value, 0, maxValue);
        int sourceTop = (int)Math.Round(textureHeight / (double)maxValue * (maxValue - safeValue));
        return Math.Clamp(sourceTop, 0, textureHeight);
    }

    public static bool TryBuildWarriorLowLevelBackgroundCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        out LegacyBottomVitalHudCrop crop)
    {
        int sourceWidth = GetWarriorLowLevelSourceWidth(textureWidth);
        if (sourceWidth <= 0 || textureHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVitalHudImageLayout layout = GetWarriorLowLevelBackgroundLayout(screenHeight);
        crop = new LegacyBottomVitalHudCrop(
            layout.ImageIndex,
            0,
            0,
            sourceWidth,
            textureHeight,
            layout.X,
            layout.Y);
        return true;
    }

    public static bool TryBuildWarriorLowLevelHpFillCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int hp,
        int maxHp,
        out LegacyBottomVitalHudCrop crop)
    {
        int sourceWidth = GetWarriorLowLevelSourceWidth(textureWidth);
        int sourceTop = GetFillSourceTop(textureHeight, hp, maxHp);
        int sourceHeight = Math.Max(0, textureHeight - sourceTop);
        if (maxHp <= 0 || sourceWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVitalHudImageLayout layout = GetWarriorLowLevelFillLayout(screenHeight);
        crop = new LegacyBottomVitalHudCrop(
            layout.ImageIndex,
            0,
            sourceTop,
            sourceWidth,
            sourceHeight,
            layout.X,
            layout.Y + sourceTop);
        return true;
    }

    public static bool TryBuildNormalHpCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int hp,
        int maxHp,
        out LegacyBottomVitalHudCrop crop)
    {
        int sourceTop = GetFillSourceTop(textureHeight, hp, maxHp);
        int sourceWidth = GetNormalHpSourceWidth(textureWidth);
        int sourceHeight = Math.Max(0, textureHeight - sourceTop);
        if (maxHp <= 0 || sourceWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVitalHudImageLayout layout = GetNormalLayout(screenHeight);
        crop = new LegacyBottomVitalHudCrop(
            layout.ImageIndex,
            0,
            sourceTop,
            sourceWidth,
            sourceHeight,
            layout.X,
            layout.Y + sourceTop);
        return true;
    }

    public static bool TryBuildNormalMpCrop(
        int textureWidth,
        int textureHeight,
        int screenHeight,
        int mp,
        int maxMp,
        out LegacyBottomVitalHudCrop crop)
    {
        int sourceLeft = GetNormalMpSourceLeft(textureWidth);
        int sourceTop = GetFillSourceTop(textureHeight, mp, maxMp);
        int sourceWidth = GetNormalMpSourceWidth(textureWidth);
        int sourceHeight = Math.Max(0, textureHeight - sourceTop);
        if (maxMp <= 0 || sourceWidth <= 0 || sourceHeight <= 0)
        {
            crop = default;
            return false;
        }

        LegacyBottomVitalHudImageLayout layout = GetNormalLayout(screenHeight);
        crop = new LegacyBottomVitalHudCrop(
            layout.ImageIndex,
            sourceLeft,
            sourceTop,
            sourceWidth,
            sourceHeight,
            layout.X + sourceLeft,
            layout.Y + sourceTop);
        return true;
    }
}
