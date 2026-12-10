namespace MirClient.Core.Systems;

public enum LegacyItemShineArchive
{
    Ui1,
    WMain,
    WMain2,
    WMain3,
    StateEffect,
    StateItem,
    ShineItems
}

public readonly record struct LegacyItemShineRule(
    LegacyItemShineArchive Archive,
    int BaseImageIndex,
    int FrameCount,
    int FrameIntervalMs,
    bool ResetToFirstFrameWhenMissing)
{
    public bool Animated => FrameCount > 1;

    public int GetImageIndex(int frameIndex) =>
        BaseImageIndex + Math.Clamp(frameIndex, 0, Math.Max(0, FrameCount - 1));
}

public static class LegacyItemShineRules
{
    public const int Shape190FrameCount = 32;
    public const int Reserve1DefaultFrameCount = 9;
    public const int Reserve1Std15Or16FrameCount = 11;
    public const int Reserve2FrameCount = 6;
    public const int Reserve3FrameCount = 10;
    public const int Reserve5FrameCount = 10;
    public const int ReserveCustomFrameCount = 20;
    public const int ReserveAnimatedFrameIntervalMs = 100;
    public const int ReserveCustomFrameIntervalMs = 200;

    public static bool IsClassicBagItemShineStdMode(byte stdMode) =>
        stdMode is 5 or 6 or 10 or 11 or (>= 15 and <= 24) or (>= 26 and <= 30);

    public static bool TryGetClassicBagItemShineRule(
        byte stdMode,
        byte shape,
        byte reserve3,
        int shape190FrameIntervalMs,
        out LegacyItemShineRule rule)
    {
        rule = default;
        if (!IsClassicBagItemShineStdMode(stdMode))
            return false;

        if (shape == 190 || reserve3 == 4)
        {
            int group = ResolveClassicBagWuiShineGroup(stdMode);
            if (group < 0)
                return false;

            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.Ui1,
                100 + (group * 40),
                Shape190FrameCount,
                shape190FrameIntervalMs,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 == 1)
        {
            int n = stdMode is 15 or 16 ? 2 : 0;
            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.WMain,
                640 - (n * 10),
                n == 2 ? Reserve1Std15Or16FrameCount : Reserve1DefaultFrameCount,
                ReserveAnimatedFrameIntervalMs,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 == 2)
        {
            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.WMain2,
                260,
                Reserve2FrameCount,
                ReserveAnimatedFrameIntervalMs,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 == 3)
        {
            int group = ResolveClassicBagStateEffectShineGroup(stdMode);
            if (group < 0)
                return false;

            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.StateEffect,
                530 + (group * 10),
                Reserve3FrameCount,
                ReserveAnimatedFrameIntervalMs,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 == 5)
        {
            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.StateItem,
                3910,
                Reserve5FrameCount,
                ReserveAnimatedFrameIntervalMs,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 is >= 6 and <= 10)
        {
            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.WMain3,
                750 + ((reserve3 - 6) * 2),
                1,
                0,
                ResetToFirstFrameWhenMissing: false);
            return true;
        }

        if (reserve3 is >= 100 and <= 249)
        {
            rule = new LegacyItemShineRule(
                LegacyItemShineArchive.ShineItems,
                (reserve3 - 100) * 20,
                ReserveCustomFrameCount,
                ReserveCustomFrameIntervalMs,
                ResetToFirstFrameWhenMissing: true);
            return true;
        }

        return false;
    }

    public static int ResolveClassicBagWuiShineGroup(byte stdMode) => stdMode switch
    {
        30 => 6,
        19 or 20 or 21 => 2,
        15 => 3,
        24 or 25 or 26 => 0,
        22 or 23 => 1,
        27 => 5,
        28 => 4,
        _ => -1
    };

    public static int ResolveClassicBagStateEffectShineGroup(byte stdMode) => stdMode switch
    {
        30 => 6,
        19 or 20 or 21 => 2,
        15 => 5,
        24 or 25 or 26 => 1,
        22 or 23 => 0,
        27 => 4,
        28 => 3,
        _ => -1
    };
}
