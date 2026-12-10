using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyFireDragonSoulFrameInfo(int StartFrame, int Frames, int FrameTimeMs);

public static class LegacyFireDragonSoulFrameRules
{
    public const int Race = 120;
    public const int BodyArchiveMonFile = 33;
    public const int BodyImageBase = 2900;
    public const int StateCount = 5;
    public const int StateStride = 80;
    public const int StandStart = 0;
    public const int LightingStart = 20;
    public const int DeathStart = 400;
    public const int StandFrames = 20;
    public const int LightingFrames = 10;
    public const int DeathFrames = 18;
    public const int CorpseFrame = DeathStart + DeathFrames - 1;
    public const int FrameTimeMs = 150;
    public const int DrawEffectPrimaryOffset = 20;
    public const int DrawEffectFallbackOffset = 40;
    public const int DrawEffectPrimaryLowerExclusive = 419;
    public const int DrawEffectPrimaryUpperExclusive = 438;

    public static byte NormalizeTempState(int tempState) =>
        tempState is >= 1 and <= StateCount ? (byte)tempState : (byte)1;

    public static bool TryResolveActionInfo(int race, ushort action, int tempState, out LegacyFireDragonSoulFrameInfo info)
    {
        info = default;
        if (race != Race)
            return false;

        int stateBase = (NormalizeTempState(tempState) - 1) * StateStride;
        switch (action)
        {
            case Grobal2.SM_TURN:
                info = new LegacyFireDragonSoulFrameInfo(stateBase + StandStart, StandFrames, FrameTimeMs);
                return true;
            case Grobal2.SM_LIGHTING:
            case Grobal2.SM_LIGHTING_1:
            case Grobal2.SM_LIGHTING_2:
            case Grobal2.SM_LIGHTING_3:
                info = new LegacyFireDragonSoulFrameInfo(stateBase + LightingStart, LightingFrames, FrameTimeMs);
                return true;
            case Grobal2.SM_NOWDEATH:
                info = new LegacyFireDragonSoulFrameInfo(DeathStart, DeathFrames, FrameTimeMs);
                return true;
            default:
                return false;
        }
    }

    public static bool TryResolveFrameIndex(int race, ushort action, int tempState, long elapsedMs, out int frameIndex)
    {
        return TryResolveFrameIndex(race, action, isDead: false, tempState, elapsedMs, out frameIndex);
    }

    public static bool TryResolveActionFrame(int race, ushort action, long elapsedMs, out int frame)
    {
        frame = 0;
        if (!TryResolveActionInfo(race, action, tempState: 1, out LegacyFireDragonSoulFrameInfo info))
            return false;

        long safeElapsedMs = Math.Max(0, elapsedMs);
        frame = ResolveFrame(safeElapsedMs, info.Frames, info.FrameTimeMs, loop: action == Grobal2.SM_TURN);
        return true;
    }

    public static bool TryResolveFrameIndex(int race, ushort action, bool isDead, int tempState, long elapsedMs, out int frameIndex)
    {
        frameIndex = 0;
        if (race != Race)
            return false;

        if ((isDead && action != Grobal2.SM_NOWDEATH) || action == Grobal2.SM_DEATH)
        {
            frameIndex = CorpseFrame;
            return true;
        }

        if (!TryResolveActionInfo(race, action, tempState, out LegacyFireDragonSoulFrameInfo info))
            return false;

        long safeElapsedMs = Math.Max(0, elapsedMs);
        bool isStandAction = action == Grobal2.SM_TURN;
        bool isDeathAction = action == Grobal2.SM_NOWDEATH;
        int frame = ResolveFrame(safeElapsedMs, info.Frames, info.FrameTimeMs, loop: isStandAction);

        if (!isStandAction && !isDeathAction && safeElapsedMs >= (long)info.Frames * info.FrameTimeMs)
        {
            int standBase = (NormalizeTempState(tempState) - 1) * StateStride;
            int standFrame = ResolveFrame(safeElapsedMs, StandFrames, FrameTimeMs, loop: true);
            frameIndex = standBase + standFrame;
            return true;
        }

        frameIndex = info.StartFrame + frame;
        return true;
    }

    public static bool TryResolveBodyImageIndex(int race, ushort action, int tempState, long elapsedMs, out int imageIndex)
    {
        return TryResolveBodyImageIndex(race, action, isDead: false, tempState, elapsedMs, out imageIndex);
    }

    public static bool TryResolveBodyImageIndex(int race, ushort action, bool isDead, int tempState, long elapsedMs, out int imageIndex)
    {
        imageIndex = 0;
        if (!TryResolveFrameIndex(race, action, isDead, tempState, elapsedMs, out int currentFrame))
            return false;

        imageIndex = BodyImageBase + currentFrame;
        return true;
    }

    public static bool TryResolveDrawEffectImageIndex(int race, ushort action, int tempState, long elapsedMs, out int imageIndex)
    {
        return TryResolveDrawEffectImageIndex(race, action, isDead: false, tempState, elapsedMs, out imageIndex);
    }

    public static bool TryResolveDrawEffectImageIndex(int race, ushort action, bool isDead, int tempState, long elapsedMs, out int imageIndex)
    {
        imageIndex = 0;
        if (isDead || action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH)
            return false;

        if (!TryResolveFrameIndex(race, action, isDead, tempState, elapsedMs, out int currentFrame))
            return false;

        imageIndex = ResolveDrawEffectImageIndex(currentFrame);
        return true;
    }

    public static int ResolveDrawEffectImageIndex(int currentFrame) =>
        BodyImageBase + currentFrame + ResolveDrawEffectFrameOffset(currentFrame);

    public static int ResolveDrawEffectFrameOffset(int currentFrame)
    {
        int primaryFrame = currentFrame + DrawEffectPrimaryOffset;
        return primaryFrame > DrawEffectPrimaryLowerExclusive && primaryFrame < DrawEffectPrimaryUpperExclusive
            ? DrawEffectPrimaryOffset
            : DrawEffectFallbackOffset;
    }

    private static int ResolveFrame(long elapsedMs, int frames, int frameTimeMs, bool loop)
    {
        if (frames <= 0 || frameTimeMs <= 0)
            return 0;

        long totalMs = (long)frames * frameTimeMs;
        if (totalMs <= 0)
            return 0;

        long effectiveMs = loop ? elapsedMs % totalMs : Math.Min(elapsedMs, totalMs - 1);
        int frame = (int)(effectiveMs / frameTimeMs);
        return Math.Clamp(frame, 0, frames - 1);
    }
}
