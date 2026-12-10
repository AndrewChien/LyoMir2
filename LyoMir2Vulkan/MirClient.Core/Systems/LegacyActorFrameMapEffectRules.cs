using MirClient.Core.Effects;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyActorFrameMapEffectDecision(
    bool ShouldCreateEffect,
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs,
    int SoundId,
    bool IncrementPileStones)
{
    public static LegacyActorFrameMapEffectDecision None { get; } = new(
        false,
        default,
        0,
        0,
        0,
        -1,
        false);
}

public static class LegacyActorFrameMapEffectRules
{
    public const int HeavyHitEffectFrame = 5;
    public const int StrikeStoneSoundId = 91;

    public static bool TryResolveHumanRunFrameActionFrame(ushort action, long elapsedMs, out int frame)
    {
        frame = -1;
        if (!IsHumanFrameMapEffectCandidate(action))
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        MirActionTiming.HumanActionInfo info = MirActionTiming.GetHumanActionInfo(action);
        if (info.Frames <= 0 || info.FrameTimeMs <= 0)
            return false;

        long totalMs = (long)info.Frames * info.FrameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        frame = ClampFrame(elapsedMs, info.Frames, info.FrameTimeMs);
        return true;
    }

    public static LegacyActorFrameMapEffectDecision ResolveHumanRunFrameActionMapEffect(
        ushort action,
        int dir,
        int frame,
        bool digFragment)
    {
        if (!digFragment || action != Grobal2.SM_HEAVYHIT || frame != HeavyHitEffectFrame)
            return LegacyActorFrameMapEffectDecision.None;

        return new LegacyActorFrameMapEffectDecision(
            true,
            LegacyMapEffectRules.HeavyHitArchive,
            LegacyMapEffectRules.ResolveHeavyHitStartIndex(dir),
            LegacyMapEffectRules.HeavyHitFrames,
            LegacyMapEffectRules.HeavyHitFrameTimeMs,
            StrikeStoneSoundId,
            IncrementPileStones: true);
    }

    public static bool IsHumanFrameMapEffectCandidate(ushort action) => action == Grobal2.SM_HEAVYHIT;

    private static int ClampFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0)
            return 0;
        return frame >= frames ? frames - 1 : frame;
    }
}
