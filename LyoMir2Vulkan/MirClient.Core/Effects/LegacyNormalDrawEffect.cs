namespace MirClient.Core.Effects;

public readonly record struct LegacyNormalDrawEffect(
    int Id,
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs,
    bool Blend,
    int X,
    int Y,
    long StartMs,
    int SoundId,
    int SoundTriggerFrame);

public readonly record struct LegacyNormalDrawEffectSoundDecision(
    bool ShouldPlay,
    int SoundId,
    int ExtraSoundId,
    int X,
    int Y)
{
    public static LegacyNormalDrawEffectSoundDecision None { get; } = new(false, -1, -1, 0, 0);
}

public static class LegacyNormalDrawEffectRules
{
    public const int WwjAttackFrames = 20;
    public const int WwjAttackFrameTimeMs = 110;
    public const int WwjAttackSoundId = 10512;
    public const int WwjAttackExtraSoundId = 122;
    public const int WwjAttackSoundTriggerFrame = 2;

    public static MagicEffectArchiveRef WwjAttackArchive { get; } = new(MagicEffectArchiveKind.Magic4);

    public static int ResolveWwjAttackStartIndex(int dir) => ((dir & 7) * 20) + 10;

    public static bool TryResolveImageIndex(LegacyNormalDrawEffect effect, long nowMs, out int imageIndex)
    {
        imageIndex = 0;
        if (effect.Id <= 0 || effect.Frames <= 0 || effect.FrameTimeMs <= 0)
            return false;

        if (!LegacyTimedEffectFrameRules.TryResolveFrame(effect.StartMs, effect.Frames, effect.FrameTimeMs, nowMs, out int effectFrame))
            return false;

        imageIndex = effect.StartIndex + effectFrame;
        return true;
    }

    public static bool CanTriggerSound(LegacyNormalDrawEffect effect, long nowMs)
    {
        if (effect.SoundId <= 0 || effect.SoundTriggerFrame < 0 || effect.FrameTimeMs <= 0 || effect.Frames <= 0)
            return false;

        long elapsed = nowMs - effect.StartMs;
        if (elapsed < 0)
            return false;

        long triggerMs = (long)effect.SoundTriggerFrame * effect.FrameTimeMs;
        long durationMs = (long)effect.Frames * effect.FrameTimeMs;
        return elapsed > triggerMs && (durationMs <= 0 || elapsed < durationMs);
    }

    public static LegacyNormalDrawEffectSoundDecision ResolveSound(LegacyNormalDrawEffect effect, long nowMs)
    {
        if (!CanTriggerSound(effect, nowMs))
            return LegacyNormalDrawEffectSoundDecision.None;

        int extraSoundId = effect.SoundId == WwjAttackSoundId ? WwjAttackExtraSoundId : -1;
        return new LegacyNormalDrawEffectSoundDecision(true, effect.SoundId, extraSoundId, effect.X, effect.Y);
    }
}

internal static class LegacyTimedEffectFrameRules
{
    public static bool TryResolveFrame(long startMs, int frames, int frameTimeMs, long nowMs, out int frame)
    {
        frame = 0;
        if (frames <= 0 || frameTimeMs <= 0)
            return false;

        long elapsed = nowMs - startMs;
        if (elapsed < 0)
            elapsed = 0;

        long durationMs = (long)frames * frameTimeMs;
        if (durationMs > 0 && elapsed > durationMs)
            return false;

        if (elapsed <= 0)
            return true;

        frame = (int)((elapsed - 1) / frameTimeMs);
        if (frame >= frames)
            frame = frames - 1;
        if (frame < 0)
            frame = 0;

        return true;
    }
}
