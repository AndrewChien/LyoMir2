using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyHumanWeaponBreakEffectImageRef(
    int ImageIndex,
    int RelativeFrame);

public static class LegacyHumanWeaponBreakEffectRules
{
    public const int BaseImageIndex = 3750;
    public const int DirectionStride = 10;
    public const int FrameCount = 5;
    public const int FrameIntervalMs = 120;
    public const int DurationMs = FrameCount * FrameIntervalMs;

    public static bool ShouldStartForFeature(int feature) =>
        FeatureCodec.Race(feature) == 0;

    public static bool ShouldExpire(long nowMs, long startMs) =>
        nowMs - startMs > DurationMs;

    public static bool TryResolveImage(
        int dir,
        long nowMs,
        long startMs,
        out LegacyHumanWeaponBreakEffectImageRef image)
    {
        image = default;

        long elapsedMs = nowMs - startMs;
        if (elapsedMs < 0 || elapsedMs > DurationMs)
            return false;

        int frame = elapsedMs <= 0
            ? 0
            : (int)((elapsedMs - 1) / FrameIntervalMs);
        if (frame >= FrameCount)
            frame = FrameCount - 1;

        image = new LegacyHumanWeaponBreakEffectImageRef(
            BaseImageIndex + ((dir & 7) * DirectionStride) + frame,
            frame);
        return true;
    }
}
