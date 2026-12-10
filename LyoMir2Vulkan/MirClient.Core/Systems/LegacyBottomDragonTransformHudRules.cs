namespace MirClient.Core.Systems;

public readonly record struct LegacyBottomDragonTransformHudOverlay(
    int ImageIndex,
    int X,
    int Y);

public static class LegacyBottomDragonTransformHudRules
{
    public const int StateMask = 0x00020000;
    public const int FrameCount = 14;
    public const int FrameIntervalMs = 120;
    public const int FirstImageBaseIndex = 240;
    public const int SecondImageBaseIndex = 260;
    public const int ThirdImageBaseIndex = 280;
    public const int BottomPanelHeight = LegacyBottomHudButtonHintRules.BottomPanelHeight;

    public static bool ShouldDraw(int maxHp, int maxMp, int status, int job, int level) =>
        LegacyBottomVitalHudRules.ShouldDraw(maxHp, maxMp) &&
        !LegacyBottomVitalHudRules.UsesWarriorLowLevelBranch(job, level) &&
        (status & StateMask) != 0;

    public static int GetBottomTop(int screenHeight) =>
        Math.Max(0, Math.Max(0, screenHeight) - BottomPanelHeight);

    public static int NormalizeFrameIndex(int frameIndex)
    {
        int frame = frameIndex % FrameCount;
        return frame < 0 ? frame + FrameCount : frame;
    }

    public static bool AdvanceFrame(long nowMs, ref long lastTickMs, ref int frameIndex)
    {
        frameIndex = NormalizeFrameIndex(frameIndex);
        if (lastTickMs <= 0)
        {
            lastTickMs = nowMs;
            return false;
        }

        if (nowMs - lastTickMs <= FrameIntervalMs)
            return false;

        lastTickMs = nowMs;
        frameIndex = NormalizeFrameIndex(frameIndex + 1);
        return true;
    }

    public static LegacyBottomDragonTransformHudOverlay[] GetOverlays(int screenHeight, int frameIndex)
    {
        int frame = NormalizeFrameIndex(frameIndex);
        int bottomTop = GetBottomTop(screenHeight);
        return new[]
        {
            new LegacyBottomDragonTransformHudOverlay(FirstImageBaseIndex + frame, 37, bottomTop + 90),
            new LegacyBottomDragonTransformHudOverlay(SecondImageBaseIndex + frame, 32, bottomTop + 90),
            new LegacyBottomDragonTransformHudOverlay(ThirdImageBaseIndex + frame, -64, bottomTop - 10)
        };
    }
}
