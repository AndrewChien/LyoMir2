using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyNpcEffectFrameTimeSource
{
    Fixed,
    Attack,
    Critical
}

public readonly record struct LegacyNpcEffectPlan(
    int StartFrame,
    int FrameCount,
    LegacyNpcEffectFrameTimeSource FrameTimeSource,
    int FixedFrameTimeMs,
    bool UseDirection,
    bool UseNpcOffset,
    int BaseImageIndex,
    short ExtraOffsetX,
    short ExtraOffsetY)
{
    public (short Dx, short Dy) ExtraOffset => (ExtraOffsetX, ExtraOffsetY);

    public int ResolveFrameTimeMs(int attackFrameTimeMs, int criticalFrameTimeMs) =>
        FrameTimeSource switch
        {
            LegacyNpcEffectFrameTimeSource.Attack => attackFrameTimeMs,
            LegacyNpcEffectFrameTimeSource.Critical => criticalFrameTimeMs,
            _ => FixedFrameTimeMs
        };

    public bool TryResolveImageIndex(int npcOffset, int dir3, long elapsedMs, int frameTimeMs, out int imageIndex)
    {
        imageIndex = 0;

        if (FrameCount <= 0 || frameTimeMs <= 0)
            return false;

        long t = Math.Max(0, elapsedMs);
        int localFrame = (int)((t / frameTimeMs) % FrameCount);
        int effectFrame = StartFrame + localFrame;

        imageIndex = UseNpcOffset ? npcOffset + effectFrame : BaseImageIndex + effectFrame;
        if (UseDirection)
            imageIndex += dir3 * 10;

        return true;
    }
}

public static class LegacyNpcVisualRules
{
    public static bool ShouldHideBody(int appearance) =>
        appearance is (>= 42 and <= 47) or (>= 54 and <= 58);

    public static bool ShouldUseNpc2Archive(int appearance) =>
        appearance >= 100 && appearance < 130;

    public static bool ShouldUseStaticBodyFrame(int appearance) =>
        appearance is (>= 112 and <= 123) or 130 or 131;

    public static bool ShouldIgnoreDirectionOnStand(int appearance) =>
        appearance is (>= 54 and <= 59) or (>= 70 and <= 75) or (>= 81 and <= 85) or (>= 90 and <= 92) or
            (>= 94 and <= 98) or (>= 112 and <= 123) or (>= 130 and <= 132);

    public static bool ShouldUseStandFrameForHit(int appearance) =>
        appearance is 33 or 34 or 52 or (>= 54 and <= 58) or (>= 104 and <= 106) or 110 or (>= 112 and <= 117) or 121 or 132 or 133;

    public static bool ShouldIgnoreDirectionOnHit(int appearance) =>
        ShouldIgnoreDirectionOnStand(appearance) || appearance == 111;

    public static bool ShouldUseStandFrameForDigUp(int appearance) =>
        appearance == 52;

    public static bool TryResolveEffectPlan(ushort action, int appearance, out LegacyNpcEffectPlan plan)
    {
        plan = default;

        if (action == Grobal2.SM_DIGUP)
        {
            if (appearance == 52)
            {
                plan = CreatePlan(60, 12, LegacyNpcEffectFrameTimeSource.Fixed, 100);
                return true;
            }

            if (appearance == 85)
            {
                plan = CreatePlan(127, 35, LegacyNpcEffectFrameTimeSource.Critical, 0);
                return true;
            }
        }
        else if (action == Grobal2.SM_HIT)
        {
            if (appearance == 84)
            {
                plan = CreatePlan(14, 8, LegacyNpcEffectFrameTimeSource.Attack, 0);
                return true;
            }

            if (appearance == 51)
            {
                plan = CreatePlan(60, 8, LegacyNpcEffectFrameTimeSource.Fixed, 200);
                return true;
            }
        }

        plan = appearance switch
        {
            33 or 34 => CreatePlan(0, 10, LegacyNpcEffectFrameTimeSource.Fixed, 300),
            >= 54 and <= 58 or >= 94 and <= 98 => CreatePlan(0, 9, LegacyNpcEffectFrameTimeSource.Fixed, 150),
            >= 42 and <= 47 => CreatePlan(
                0,
                20,
                LegacyNpcEffectFrameTimeSource.Fixed,
                100,
                extraOffsetX: appearance switch
                {
                    42 or 43 => 71,
                    44 or 46 => 7,
                    45 => 6,
                    47 => 8,
                    _ => 0
                },
                extraOffsetY: appearance switch
                {
                    42 => 5,
                    43 => 37,
                    44 or 45 or 46 => 12,
                    47 => -12,
                    _ => 0
                }),
            >= 118 and <= 120 => CreatePlan(10, 16, LegacyNpcEffectFrameTimeSource.Fixed, 200),
            122 or 123 => CreatePlan(20, 9, LegacyNpcEffectFrameTimeSource.Fixed, 200),
            131 => CreatePlan(10, 12, LegacyNpcEffectFrameTimeSource.Fixed, 100),
            132 => CreatePlan(20, 20, LegacyNpcEffectFrameTimeSource.Fixed, 100),
            51 => CreatePlan(60, 8, LegacyNpcEffectFrameTimeSource.Fixed, 150),
            >= 60 and <= 67 => CreatePlan(0, 4, LegacyNpcEffectFrameTimeSource.Fixed, 500, useDirection: true, useNpcOffset: false, baseImageIndex: 3540),
            68 => CreatePlan(60, 4, LegacyNpcEffectFrameTimeSource.Fixed, 500, useDirection: true),
            70 or 71 or 72 or 73 or 74 or 75 or 90 or 91 => CreatePlan(4, 4, LegacyNpcEffectFrameTimeSource.Fixed, 500),
            _ => default
        };

        return plan.FrameCount > 0;
    }

    private static LegacyNpcEffectPlan CreatePlan(
        int startFrame,
        int frameCount,
        LegacyNpcEffectFrameTimeSource frameTimeSource,
        int fixedFrameTimeMs,
        bool useDirection = false,
        bool useNpcOffset = true,
        int baseImageIndex = 0,
        short extraOffsetX = 0,
        short extraOffsetY = 0) =>
        new(
            startFrame,
            frameCount,
            frameTimeSource,
            fixedFrameTimeMs,
            useDirection,
            useNpcOffset,
            baseImageIndex,
            extraOffsetX,
            extraOffsetY);
}
