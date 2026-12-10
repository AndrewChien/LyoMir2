using MirClient.Core.World;
using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyHumanSpellActionInfo(int Start, int Frames, int Skip, int FrameTimeMs);

public static class LegacyHumanSpellActionRules
{
    public const int DefaultSpellFrames = 10;

    public static bool TryGetCboSpellActionInfo(int effectNumber, out LegacyHumanSpellActionInfo info)
    {
        info = effectNumber switch
        {
            104 => new LegacyHumanSpellActionInfo(Start: 640, Frames: 6, Skip: 4, FrameTimeMs: 92),
            105 => new LegacyHumanSpellActionInfo(Start: 800, Frames: 10, Skip: 10, FrameTimeMs: 88),
            106 => new LegacyHumanSpellActionInfo(Start: 1040, Frames: 8, Skip: 12, FrameTimeMs: 88),
            107 => new LegacyHumanSpellActionInfo(Start: 1200, Frames: 13, Skip: 7, FrameTimeMs: 72),
            108 => new LegacyHumanSpellActionInfo(Start: 1200, Frames: 6, Skip: 4, FrameTimeMs: 95),
            109 => new LegacyHumanSpellActionInfo(Start: 1440, Frames: 12, Skip: 8, FrameTimeMs: 78),
            110 => new LegacyHumanSpellActionInfo(Start: 1600, Frames: 12, Skip: 8, FrameTimeMs: 78),
            111 => new LegacyHumanSpellActionInfo(Start: 1760, Frames: 14, Skip: 6, FrameTimeMs: 65),
            112 => new LegacyHumanSpellActionInfo(Start: 720, Frames: 6, Skip: 4, FrameTimeMs: 95),
            113 => new LegacyHumanSpellActionInfo(Start: 400, Frames: 12, Skip: 8, FrameTimeMs: 70),
            114 => new LegacyHumanSpellActionInfo(Start: 400, Frames: 12, Skip: 8, FrameTimeMs: 85),
            _ => default
        };

        return info.Frames > 0 && info.FrameTimeMs > 0;
    }

    public static bool UsesCboLib(int effectNumber) => TryGetCboSpellActionInfo(effectNumber, out _);

    public static int GetSpellEffectFrames(int effectNumber)
    {
        if (effectNumber <= 0)
            return 0;

        if (TryGetCboSpellActionInfo(effectNumber, out LegacyHumanSpellActionInfo cboInfo))
            return cboInfo.Frames;

        return effectNumber switch
        {
            26 => 20,
            35 => 15,
            43 => 20,
            120 => 12,
            122 => 8,
            _ => DefaultSpellFrames
        };
    }

    public static int GetSpellEffectFrameTimeMs(int effectNumber)
    {
        if (TryGetCboSpellActionInfo(effectNumber, out LegacyHumanSpellActionInfo cboInfo))
            return cboInfo.FrameTimeMs;

        (_, _, _, int frameTimeMs, _) = MirActionTiming.GetHumanActionInfo(Grobal2.SM_SPELL);
        if (frameTimeMs <= 0)
            frameTimeMs = 60;

        if (effectNumber == 26)
            frameTimeMs = Math.Max(1, frameTimeMs / 2);

        return frameTimeMs;
    }

    public static bool TryResolveSpellEffectFrame(int effectNumber, long elapsedMs, out int frame)
    {
        frame = -1;

        int frames = GetSpellEffectFrames(effectNumber);
        int frameTimeMs = GetSpellEffectFrameTimeMs(effectNumber);
        if (frames <= 0 || frameTimeMs <= 0)
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        frame = (int)(elapsedMs / frameTimeMs);
        return frame >= 0 && frame < frames;
    }

    public static int ResolveCurrentSpellEffectFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        if (frames <= 0 || frameTimeMs <= 0)
            return -1;

        if (elapsedMs < 0)
            elapsedMs = 0;

        int frame = (int)(elapsedMs / frameTimeMs);
        return frame < 0 ? 0 : frame;
    }

    public static int GetFinalServerMagicTriggerFrame(int effectNumber, int frames)
    {
        if (frames <= 0)
            return -1;

        return frames - 1;
    }

    public static bool IsNewMagicEarlyTriggerEffect(int effectNumber) =>
        effectNumber is >= 105 and <= 107 or >= 109 and <= 111;

    public static bool IsNewMagicEarlyTriggerFrame(int effectNumber, int frame) =>
        effectNumber switch
        {
            105 or 106 => frame == 7,
            107 or 109 => frame == 9,
            110 => frame is 6 or 8 or 10,
            111 => frame == 10,
            _ => false
        };

    public static bool NewMagicUsesFireSound(byte effectType, int effectNumber, bool targetActorFound) =>
        (MagicType)effectType switch
        {
            MagicType.Ready or MagicType.Fly or MagicType.FlyAxe => true,
            MagicType.Explosion => effectNumber == 48 && targetActorFound,
            MagicType.ExploBujauk or MagicType.BujaukGroundEffect or MagicType.FireBall => true,
            _ => false
        };
}
