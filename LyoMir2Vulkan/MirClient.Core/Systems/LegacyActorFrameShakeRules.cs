using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorFrameShakeRules
{
    public const int SmiteLongHitShakeFrame = 4;
    public const int SmiteLongHitShakeX = 2;
    public const int SmiteLongHitShakeY = 2;
    public const int SmiteLongHit3ShakeFrame = 4;
    public const int SmiteLongHit3ShakeX = 3;
    public const int SmiteLongHit3ShakeY = 3;
    public const int SmiteWideHit2ShakeFrame = 10;
    public const int SmiteWideHit2ShakeX = 4;
    public const int SmiteWideHit2ShakeY = 3;
    public const int SmiteLongHit2ShakeFrame = 11;
    public const int SmiteLongHit2ShakeX = 2;
    public const int SmiteLongHit2ShakeY = 2;
    public const int GhostShipLightingShakeFrame = 5;
    public const int GhostShipAppearance354ShakeX = 4;
    public const int GhostShipAppearance354ShakeY = 3;
    public const int GhostShipAppearance815ShakeX = 7;
    public const int GhostShipAppearance815ShakeY = 5;

    public static bool TryResolveHumanRunFrameActionFrame(
        ushort action,
        long elapsedMs,
        out int frame,
        out bool smiteLongHitPhase2)
    {
        frame = -1;
        smiteLongHitPhase2 = false;

        if (!IsHumanFrameShakeCandidate(action))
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

            const int Phase2Frames = 6;
            const int Phase2FrameTimeMs = 80;
            long phase2ElapsedMs = elapsedMs - phase1Ms;
            long phase2Ms = Phase2Frames * Phase2FrameTimeMs;
            if (phase2ElapsedMs >= phase2Ms)
                return false;

            frame = ClampFrame(phase2ElapsedMs, Phase2Frames, Phase2FrameTimeMs);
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

    public static LegacyScreenShakeDecision ResolveHumanRunFrameActionShake(
        ushort action,
        int frame,
        bool smiteLongHitPhase2)
    {
        return action switch
        {
            Grobal2.SM_SMITELONGHIT when smiteLongHitPhase2 && frame == SmiteLongHitShakeFrame =>
                new LegacyScreenShakeDecision(true, SmiteLongHitShakeX, SmiteLongHitShakeY),
            Grobal2.SM_SMITELONGHIT3 when frame == SmiteLongHit3ShakeFrame =>
                new LegacyScreenShakeDecision(true, SmiteLongHit3ShakeX, SmiteLongHit3ShakeY),
            Grobal2.SM_SMITEWIDEHIT2 when frame == SmiteWideHit2ShakeFrame =>
                new LegacyScreenShakeDecision(true, SmiteWideHit2ShakeX, SmiteWideHit2ShakeY),
            Grobal2.SM_SMITELONGHIT2 when frame == SmiteLongHit2ShakeFrame =>
                new LegacyScreenShakeDecision(true, SmiteLongHit2ShakeX, SmiteLongHit2ShakeY),
            _ => LegacyScreenShakeDecision.None
        };
    }

    public static LegacyScreenShakeDecision ResolveGhostShipRunFrameActionShake(
        ushort action,
        int appearance,
        int frame)
    {
        if (action != Grobal2.SM_LIGHTING || frame != GhostShipLightingShakeFrame)
            return LegacyScreenShakeDecision.None;

        return appearance switch
        {
            354 => new LegacyScreenShakeDecision(true, GhostShipAppearance354ShakeX, GhostShipAppearance354ShakeY),
            815 => new LegacyScreenShakeDecision(true, GhostShipAppearance815ShakeX, GhostShipAppearance815ShakeY),
            _ => LegacyScreenShakeDecision.None
        };
    }

    public static bool IsHumanFrameShakeCandidate(ushort action) =>
        action is Grobal2.SM_SMITELONGHIT or
            Grobal2.SM_SMITELONGHIT2 or
            Grobal2.SM_SMITELONGHIT3 or
            Grobal2.SM_SMITEWIDEHIT2;

    public static bool IsGhostShipFrameShakeCandidate(int race, int appearance, ushort action) =>
        race == 123 &&
        action == Grobal2.SM_LIGHTING &&
        appearance is 354 or 815;

    private static int ClampFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0)
            return 0;
        return frame >= frames ? frames - 1 : frame;
    }
}
