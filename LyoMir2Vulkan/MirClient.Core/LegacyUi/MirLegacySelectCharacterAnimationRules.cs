namespace MirClient.Core.LegacyUi;

public static class MirLegacySelectCharacterAnimationRules
{
    public const int FreezeFrameCount = 13;
    public const int SelectedFrameCount = 16;
    public const int FreezeFrameStepMs = 110;
    public const int SelectedFrameStepMs = 230;
    public const int EffectFrameStepMs = 110;
    public const int FadeFrameStepMs = 25;
    public const int StartButtonTagStepMs = 120;
    public const int SelectedDarkLevelStart = 30;
    public const int StartButtonOverlayAlpha = 170;
    public const float StartButtonOverlayOpacity = StartButtonOverlayAlpha / 255f;

    public static int GetUnfreezingFrameIndex(byte job, byte sex, int aniIndex)
    {
        return 60 + (job * 40) + (sex * 120) + aniIndex;
    }

    public static int GetFreezingFrameIndex(byte job, byte sex, int aniIndex)
    {
        return 60 + (job * 40) + (sex * 120) + (FreezeFrameCount - aniIndex - 1);
    }

    public static int GetSelectedFrameIndex(byte job, byte sex, int aniIndex)
    {
        return 40 + (job * 40) + (sex * 120) + aniIndex;
    }

    public static int GetEffectFrameIndex(int effIndex)
    {
        return 4 + effIndex;
    }

    public static bool TryAdvanceFrame(long nowMs, ref long lastTickMs, int intervalMs, ref int frameIndex)
    {
        if (nowMs - lastTickMs <= intervalMs)
            return false;

        lastTickMs = nowMs;
        frameIndex++;
        return true;
    }

    public static bool TryAdvanceLoopingFrame(long nowMs, ref long lastTickMs, int intervalMs, ref int frameIndex, int maxFrames)
    {
        if (!TryAdvanceFrame(nowMs, ref lastTickMs, intervalMs, ref frameIndex))
            return false;

        if (frameIndex > maxFrames - 1)
            frameIndex = 0;

        return true;
    }

    public static bool TryAdvanceStartButtonTag(long nowMs, bool reselectMode, ref long lastTickMs, ref int tag)
    {
        if (!reselectMode || tag <= 0)
            return false;

        if (nowMs - lastTickMs <= StartButtonTagStepMs)
            return false;

        lastTickMs = nowMs;
        tag--;
        if (tag < 0)
            tag = 0;

        return true;
    }

    public static (int X, int Y, int W, int H) GetStartButtonOverlayBounds(int x, int y, int width, int height, int tag)
    {
        int overlayHeight = Math.Max(0, Math.Min(tag, height));
        return (x, y + height - overlayHeight, width, overlayHeight);
    }
}
