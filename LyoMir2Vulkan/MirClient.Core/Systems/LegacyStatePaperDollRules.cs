namespace MirClient.Core.Systems;

public enum LegacyStatePaperDollArchive
{
    StateItem,
    StateItem2,
    StateEffect,
    ShineEffect
}

public enum LegacyStatePaperDollHelmetEffectArchive
{
    Ui1,
    StateEffect,
    WState
}

public enum LegacyStatePaperDollHelmetEffectOffsetMode
{
    FixedMinus12Minus10,
    QuarterTextureSize,
    CustomQuarterTextureSizeMinus4X
}

public readonly record struct LegacyStatePaperDollImageRef(
    LegacyStatePaperDollArchive Archive,
    int ImageIndex);

public readonly record struct LegacyStatePaperDollEffectRule(
    int BaseImageIndex,
    int FrameCount,
    int FrameIntervalMs,
    bool ResetToFirstFrameWhenMissing)
{
    public bool Animated => FrameCount > 1;

    public int GetImageIndex(int frameIndex) =>
        BaseImageIndex + Math.Clamp(frameIndex, 0, Math.Max(0, FrameCount - 1));
}

public readonly record struct LegacyStatePaperDollHelmetEffectRule(
    LegacyStatePaperDollHelmetEffectArchive Archive,
    int BaseImageIndex,
    int FrameCount,
    int FrameIntervalMs,
    LegacyStatePaperDollHelmetEffectOffsetMode OffsetMode,
    bool ResetToFirstFrameWhenMissing)
{
    public bool Animated => FrameCount > 1;

    public int GetImageIndex(int frameIndex) =>
        BaseImageIndex + Math.Clamp(frameIndex, 0, Math.Max(0, FrameCount - 1));

    public (int X, int Y) GetDrawOffset(int textureWidth, int textureHeight)
    {
        int quarterWidth = Math.Max(0, textureWidth) / 4;
        int quarterHeight = Math.Max(0, textureHeight) / 4;
        return OffsetMode switch
        {
            LegacyStatePaperDollHelmetEffectOffsetMode.FixedMinus12Minus10 => (-12, -10),
            LegacyStatePaperDollHelmetEffectOffsetMode.QuarterTextureSize => (-quarterWidth, -quarterHeight),
            LegacyStatePaperDollHelmetEffectOffsetMode.CustomQuarterTextureSizeMinus4X => (-4 - quarterWidth, -quarterHeight),
            _ => (0, 0)
        };
    }
}

public static class LegacyStatePaperDollRules
{
    public const int MaleBackgroundImageIndex = 29;
    public const int FemaleBackgroundImageIndex = 30;
    public const int BackgroundLeft = 38;
    public const int BackgroundTop = 50;
    public const int OverlayBaseLeft = 31;
    public const int OverlayBaseTop = 94;
    public const int HairBaseImageIndex = 440;
    public const int AnimatedEffectFrameIntervalMs = 200;
    public const int HelmetWuiEffectBaseImageIndex = 220;
    public const int HelmetWuiEffectFrameCount = 32;
    public const int HelmetWuiEffectFrameIntervalMs = 60;
    public const int HelmetStateEffectBaseImageIndex = 580;
    public const int HelmetStateEffectFrameCount = 10;
    public const int HelmetStateEffectFrameIntervalMs = 100;
    public const int HelmetCustomEffectFrameCount = 20;
    public const int HelmetCustomEffectFrameIntervalMs = 200;

    public static int GetBackgroundImageIndex(int sex) =>
        sex == 1 ? FemaleBackgroundImageIndex : MaleBackgroundImageIndex;

    public static LegacyStateWindowRect GetBackgroundRect(
        int windowLeft,
        int windowTop,
        int width,
        int height) =>
        new(windowLeft + BackgroundLeft, windowTop + BackgroundTop, Math.Max(0, width), Math.Max(0, height));

    public static (int X, int Y) GetOverlayBasePoint(int windowLeft, int windowTop) =>
        (windowLeft + OverlayBaseLeft, windowTop + OverlayBaseTop);

    public static bool ShouldFallbackToWorldSpriteWhenPaperDollMissing() => false;

    public static int GetHairImageIndex(int hair, int hairEx, int sex) =>
        hairEx <= 0 ? HairBaseImageIndex + (Math.Max(0, hair) / 2) + (sex == 1 ? 1 : 0) : 0;

    public static bool ShouldHelmetExSuppressRegularHelmet(sbyte source) => source == 0;

    public static bool TryResolveWStateImage(int rawImageIndex, out LegacyStatePaperDollImageRef image)
    {
        image = default;
        if (rawImageIndex < 0)
            return false;

        if (rawImageIndex < 10_000)
        {
            image = new LegacyStatePaperDollImageRef(LegacyStatePaperDollArchive.StateItem, rawImageIndex);
            return true;
        }

        if (rawImageIndex < 20_000)
        {
            image = new LegacyStatePaperDollImageRef(LegacyStatePaperDollArchive.StateItem2, rawImageIndex - 10_000);
            return true;
        }

        if (rawImageIndex < 30_000)
        {
            image = new LegacyStatePaperDollImageRef(LegacyStatePaperDollArchive.StateEffect, rawImageIndex - 20_000);
            return true;
        }

        if (rawImageIndex < 40_000)
        {
            image = new LegacyStatePaperDollImageRef(LegacyStatePaperDollArchive.ShineEffect, rawImageIndex - 30_000);
            return true;
        }

        return false;
    }

    public static bool TryGetDressReserveEffectRule(
        byte reserve3,
        int sex,
        out LegacyStatePaperDollEffectRule rule)
    {
        rule = reserve3 switch
        {
            1 => Static(2425 + NormalizeSex(sex)),
            2 => Static(2541 + (NormalizeSex(sex) * 2)),
            3 => Animated(2600, 20),
            4 => Animated(NormalizeSex(sex) == 0 ? 3550 : 3570, 10),
            5 => Animated(NormalizeSex(sex) == 0 ? 3680 : 3690, 8),
            6 => Animated(3800, 8),
            7 => Animated(NormalizeSex(sex) == 0 ? 3950 : 3959, 9),
            8 => Animated(NormalizeSex(sex) == 0 ? 3968 : 3978, 10),
            >= 100 and <= 249 => Animated(30000 + (((reserve3 + 1 - 100) * 20) - 20), 20, resetToFirstFrameWhenMissing: true),
            _ => default
        };

        return rule.FrameCount > 0;
    }

    public static bool TryGetWeaponReserveEffectRule(
        byte reserve3,
        out LegacyStatePaperDollEffectRule rule)
    {
        rule = reserve3 switch
        {
            3 => Static(2427),
            1 => Static(1403),
            2 => Animated(1890, 10),
            4 => Animated(2530, 8),
            5 => Animated(2550, 10),
            6 => Animated(2560, 10),
            >= 7 and <= 9 => Animated(3480 + ((reserve3 - 7) * 20), 14),
            >= 10 and <= 12 => Animated(3610 + ((reserve3 - 10) * 20), 18),
            >= 13 and <= 15 => Animated(3820 + ((reserve3 - 13) * 20), 18),
            16 => Animated(2850, 16),
            >= 100 and <= 249 => Animated(30000 + (((reserve3 + 1 - 100) * 20) - 20), 20, resetToFirstFrameWhenMissing: true),
            _ => default
        };

        return rule.FrameCount > 0;
    }

    public static bool TryGetHelmetReserveEffectRule(
        byte shape,
        byte reserve3,
        out LegacyStatePaperDollHelmetEffectRule rule)
    {
        if (shape == 190 || reserve3 == 4)
        {
            rule = new LegacyStatePaperDollHelmetEffectRule(
                LegacyStatePaperDollHelmetEffectArchive.Ui1,
                HelmetWuiEffectBaseImageIndex,
                HelmetWuiEffectFrameCount,
                HelmetWuiEffectFrameIntervalMs,
                LegacyStatePaperDollHelmetEffectOffsetMode.FixedMinus12Minus10,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 == 3)
        {
            rule = new LegacyStatePaperDollHelmetEffectRule(
                LegacyStatePaperDollHelmetEffectArchive.StateEffect,
                HelmetStateEffectBaseImageIndex,
                HelmetStateEffectFrameCount,
                HelmetStateEffectFrameIntervalMs,
                LegacyStatePaperDollHelmetEffectOffsetMode.QuarterTextureSize,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 >= 100)
        {
            rule = new LegacyStatePaperDollHelmetEffectRule(
                LegacyStatePaperDollHelmetEffectArchive.WState,
                30000 + ((reserve3 - 100) * 20),
                HelmetCustomEffectFrameCount,
                HelmetCustomEffectFrameIntervalMs,
                LegacyStatePaperDollHelmetEffectOffsetMode.CustomQuarterTextureSizeMinus4X,
                ResetToFirstFrameWhenMissing: true);
            return true;
        }

        rule = default;
        return false;
    }

    private static int NormalizeSex(int sex) => sex == 1 ? 1 : 0;

    private static LegacyStatePaperDollEffectRule Static(int imageIndex) =>
        new(imageIndex, 1, 0, ResetToFirstFrameWhenMissing: false);

    private static LegacyStatePaperDollEffectRule Animated(
        int baseImageIndex,
        int frameCount,
        bool resetToFirstFrameWhenMissing = false) =>
        new(baseImageIndex, frameCount, AnimatedEffectFrameIntervalMs, resetToFirstFrameWhenMissing);
}
