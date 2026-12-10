using MirClient.Core.Effects;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyActorFrameNormalEffectDecision(
    bool ShouldCreateEffect,
    MagicEffectArchiveRef Archive,
    int StartIndex,
    int Frames,
    int FrameTimeMs,
    bool Blend,
    LegacyActorSoundCue SoundCue)
{
    public static LegacyActorFrameNormalEffectDecision None { get; } = new(
        false,
        default,
        0,
        0,
        0,
        false,
        LegacyActorSoundCue.Empty);
}

public static class LegacyActorFrameNormalEffectRules
{
    public const int SmiteLongHitPhase2EffectFrame = 4;
    public const int SmiteLongHitPhase2StartBase = 2003;
    public const int SmiteLongHitPhase2Frames = 4;
    public const int SmiteLongHitPhase2FrameTimeMs = 115;
    public const string SmiteLongHitPhase2SoundFile = "Wav\\cboZs3_start.wav";

    public const int SmiteWideHit2SquareSoundFrame = 8;
    public const int SmiteWideHit2EffectFrame = 10;
    public const int SmiteWideHit2StartIndex = 1391;
    public const int SmiteWideHit2Frames = 14;
    public const int SmiteWideHit2FrameTimeMs = 75;

    public const int SmiteLongHit2SquareSoundFrame = 8;
    public const int SmiteLongHit2EffectFrame = 11;
    public const int SmiteLongHit2StartBase = 555;
    public const int SmiteLongHit2Frames = 5;
    public const int SmiteLongHit2FrameTimeMs = 90;

    public const int SmiteHitEffectFrame = 14;
    public const int SmiteHitStartBase = 175;
    public const int SmiteHitFrames = 2;
    public const int SmiteHitFrameTimeMs = 115;

    public const int HeroLongHitEffectFrame = 4;
    public const int HeroLongHitStartBase = 715;
    public const int HeroLongHit2StartBase = 555;
    public const int HeroLongHitFrames = 5;
    public const int HeroLongHitFrameTimeMs = 85;

    public const string SquareHitSoundFile = "Wav\\squarehit.wav";

    public static MagicEffectArchiveRef CboEffectArchive { get; } = new(MagicEffectArchiveKind.CboEffect);
    public static MagicEffectArchiveRef Magic2Archive { get; } = new(MagicEffectArchiveKind.Magic2);
    public static MagicEffectArchiveRef Magic5Archive { get; } = new(MagicEffectArchiveKind.Magic5);

    public static bool TryResolveHumanRunFrameActionFrame(
        ushort action,
        long elapsedMs,
        out int frame,
        out bool smiteLongHitPhase2)
    {
        frame = -1;
        smiteLongHitPhase2 = false;

        if (!IsHumanFrameNormalEffectCandidate(action))
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        if (action == Grobal2.SM_SMITELONGHIT)
        {
            MirActionTiming.HumanActionInfo phase1 = MirActionTiming.GetHumanActionInfo(action);
            if (phase1.Frames <= 0 || phase1.FrameTimeMs <= 0)
                return false;

            long phase1Ms = (long)phase1.Frames * phase1.FrameTimeMs;
            if (elapsedMs < phase1Ms)
            {
                frame = ClampFrame(elapsedMs, phase1.Frames, phase1.FrameTimeMs);
                return true;
            }

            const int phase2Frames = 6;
            const int phase2FrameTimeMs = 80;
            long phase2ElapsedMs = elapsedMs - phase1Ms;
            long phase2Ms = phase2Frames * phase2FrameTimeMs;
            if (phase2ElapsedMs >= phase2Ms)
                return false;

            frame = ClampFrame(phase2ElapsedMs, phase2Frames, phase2FrameTimeMs);
            smiteLongHitPhase2 = true;
            return true;
        }

        MirActionTiming.HumanActionInfo info = MirActionTiming.GetHumanActionInfo(action);
        if (info.Frames <= 0 || info.FrameTimeMs <= 0)
            return false;

        long totalMs = (long)info.Frames * info.FrameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        frame = ClampFrame(elapsedMs, info.Frames, info.FrameTimeMs);
        return true;
    }

    public static LegacyActorFrameNormalEffectDecision ResolveHumanRunFrameActionEffect(
        ushort action,
        int dir,
        int frame,
        bool smiteLongHitPhase2)
    {
        dir &= 7;

        if (action == Grobal2.SM_SMITELONGHIT)
        {
            if (!smiteLongHitPhase2 || frame != SmiteLongHitPhase2EffectFrame)
                return LegacyActorFrameNormalEffectDecision.None;

            return new LegacyActorFrameNormalEffectDecision(
                true,
                CboEffectArchive,
                (dir * 10) + SmiteLongHitPhase2StartBase,
                SmiteLongHitPhase2Frames,
                SmiteLongHitPhase2FrameTimeMs,
                true,
                LegacyActorSoundCue.File(SmiteLongHitPhase2SoundFile));
        }

        if (action == Grobal2.SM_SMITEWIDEHIT2)
        {
            if (frame == SmiteWideHit2SquareSoundFrame)
                return SoundOnly(SquareHitSoundFile);

            if (frame != SmiteWideHit2EffectFrame)
                return LegacyActorFrameNormalEffectDecision.None;

            return new LegacyActorFrameNormalEffectDecision(
                true,
                Magic2Archive,
                SmiteWideHit2StartIndex,
                SmiteWideHit2Frames,
                SmiteWideHit2FrameTimeMs,
                true,
                LegacyActorSoundCue.Empty);
        }

        if (action == Grobal2.SM_SMITELONGHIT2)
        {
            if (frame == SmiteLongHit2SquareSoundFrame)
                return SoundOnly(SquareHitSoundFile);

            if (frame != SmiteLongHit2EffectFrame)
                return LegacyActorFrameNormalEffectDecision.None;

            return new LegacyActorFrameNormalEffectDecision(
                true,
                Magic5Archive,
                (dir * 10) + SmiteLongHit2StartBase,
                SmiteLongHit2Frames,
                SmiteLongHit2FrameTimeMs,
                true,
                LegacyActorSoundCue.Empty);
        }

        if (action == Grobal2.SM_SMITEHIT && frame == SmiteHitEffectFrame)
        {
            return new LegacyActorFrameNormalEffectDecision(
                true,
                CboEffectArchive,
                (dir * 20) + SmiteHitStartBase,
                SmiteHitFrames,
                SmiteHitFrameTimeMs,
                true,
                LegacyActorSoundCue.Empty);
        }

        if (action == Grobal2.SM_HERO_LONGHIT2 && frame == HeroLongHitEffectFrame)
        {
            return new LegacyActorFrameNormalEffectDecision(
                true,
                Magic5Archive,
                (dir * 10) + HeroLongHit2StartBase,
                HeroLongHitFrames,
                HeroLongHitFrameTimeMs,
                true,
                LegacyActorSoundCue.Empty);
        }

        if (action == Grobal2.SM_HERO_LONGHIT && frame == HeroLongHitEffectFrame)
        {
            return new LegacyActorFrameNormalEffectDecision(
                true,
                Magic5Archive,
                (dir * 10) + HeroLongHitStartBase,
                HeroLongHitFrames,
                HeroLongHitFrameTimeMs,
                true,
                LegacyActorSoundCue.Empty);
        }

        return LegacyActorFrameNormalEffectDecision.None;
    }

    public static bool IsHumanFrameNormalEffectCandidate(ushort action) =>
        action is Grobal2.SM_SMITELONGHIT or
            Grobal2.SM_SMITELONGHIT2 or
            Grobal2.SM_SMITEWIDEHIT2 or
            Grobal2.SM_SMITEHIT or
            Grobal2.SM_HERO_LONGHIT or
            Grobal2.SM_HERO_LONGHIT2;

    private static LegacyActorFrameNormalEffectDecision SoundOnly(string fileName) => new(
        false,
        default,
        0,
        0,
        0,
        false,
        LegacyActorSoundCue.File(fileName));

    private static int ClampFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0)
            return 0;
        return frame >= frames ? frames - 1 : frame;
    }
}
