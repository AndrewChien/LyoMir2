namespace MirClient.Core.Effects;

public readonly record struct LegacyMapEffect(
    int Id,
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs,
    int X,
    int Y,
    long StartMs);

public static class LegacyMapEffectRules
{
    public const int HeavyHitFrames = 3;
    public const int HeavyHitFrameTimeMs = 80;

    public static MagicEffectArchiveRef HeavyHitArchive { get; } = new(MagicEffectArchiveKind.Effect);

    public static int ResolveHeavyHitStartIndex(int dir) => (dir & 7) * 8;

    public static bool TryResolveImageIndex(LegacyMapEffect effect, long nowMs, out int imageIndex)
    {
        imageIndex = 0;
        if (effect.Id <= 0 || effect.Frames <= 0 || effect.FrameTimeMs <= 0)
            return false;

        if (!LegacyTimedEffectFrameRules.TryResolveFrame(effect.StartMs, effect.Frames, effect.FrameTimeMs, nowMs, out int effectFrame))
            return false;

        imageIndex = effect.StartIndex + effectFrame;
        return true;
    }
}
