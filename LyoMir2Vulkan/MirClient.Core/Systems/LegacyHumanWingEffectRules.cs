using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyHumanWingEffectArchive
{
    Effect,
    HumEffect,
    HumEffect2,
    HumEffect3,
    CboHumEffect,
    CboHumEffect2,
    CboHumEffect3
}

public readonly record struct LegacyHumanWingEffectImageRef(
    LegacyHumanWingEffectArchive Archive,
    int ImageIndex,
    int EffectId);

public static class LegacyHumanWingEffectRules
{
    public const int HumanFrame = 600;
    public const int CboFrame = 2000;
    public const int HumanWingEffectTickMs = 200;
    public const int Effect50TickMs = 100;
    public const int Effect50BaseIndex = 352;
    public const int Effect50MaxCurrentFrame = 536;

    public static bool TryResolveImage(
        int effectId,
        ushort action,
        int magicEffectNumber,
        int dir,
        int currentFrame,
        bool useCboLib,
        bool smiteLongHitPhase2,
        long nowMs,
        bool hideHumanWingOption,
        out LegacyHumanWingEffectImageRef image)
    {
        image = default;

        if (hideHumanWingOption || effectId <= 0)
            return false;

        dir &= 7;
        if (effectId == 50)
        {
            int frameGate = ShouldUseSmiteLongHitPhase1WarModeFrame(effectId, action, useCboLib, smiteLongHitPhase2)
                ? GetWarModeDefaultFrame(dir)
                : currentFrame;

            if (frameGate > Effect50MaxCurrentFrame)
                return false;

            image = new LegacyHumanWingEffectImageRef(
                LegacyHumanWingEffectArchive.Effect,
                Effect50BaseIndex + GetAnimatedFrame(nowMs, 20, Effect50TickMs),
                effectId);
            return true;
        }

        if (ShouldUseSmiteLongHitPhase1WarModeFrame(effectId, action, useCboLib, smiteLongHitPhase2))
            return TryResolveOrdinaryImage(effectId, dir, GetWarModeDefaultFrame(dir), nowMs, out image);

        if (ShouldUseSmiteLongHitPhase1CurrentFrame(effectId, action, useCboLib, smiteLongHitPhase2))
            return TryResolveOrdinaryImage(effectId, dir, currentFrame, nowMs, out image);

        if (useCboLib &&
            TryGetCboActionEffectPlan(action, magicEffectNumber, smiteLongHitPhase2, out int frameCount, out int ndir, out int maxIdx))
        {
            return TryResolveCboImage(effectId, dir, currentFrame, frameCount, ndir, maxIdx, nowMs, out image);
        }

        return TryResolveOrdinaryImage(effectId, dir, currentFrame, nowMs, out image);
    }

    public static bool TryGetCboActionEffectPlan(
        ushort action,
        int magicEffectNumber,
        bool smiteLongHitPhase2,
        out int frameCount,
        out int ndir,
        out int maxIdx)
    {
        frameCount = 0;
        ndir = 0;
        maxIdx = 0;

        switch (action)
        {
            case Grobal2.SM_RUSHEX:
                frameCount = 8;
                ndir = 10;
                maxIdx = 80;
                return true;
            case Grobal2.SM_SMITEHIT:
                frameCount = 15;
                ndir = 20;
                maxIdx = 160;
                return true;
            case Grobal2.SM_SMITELONGHIT when smiteLongHitPhase2:
            case Grobal2.SM_SMITELONGHIT3:
                frameCount = 6;
                ndir = 10;
                maxIdx = 320;
                return true;
            case Grobal2.SM_SMITELONGHIT2:
            case Grobal2.SM_SMITEWIDEHIT2:
                frameCount = 12;
                ndir = 20;
                maxIdx = 400;
                return true;
            case Grobal2.SM_SMITEWIDEHIT:
                frameCount = 10;
                ndir = 10;
                maxIdx = 560;
                return true;
            case Grobal2.SM_SPELL:
                return TryGetCboSpellEffectPlan(magicEffectNumber, out frameCount, out ndir, out maxIdx);
            default:
                return false;
        }
    }

    public static bool IsSmiteLongHitPhase2(ushort action, long elapsedMs)
    {
        if (action != Grobal2.SM_SMITELONGHIT)
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        var phase1 = MirClient.Core.World.MirActionTiming.GetHumanActionInfo(action);
        long phase1Ms = (long)phase1.Frames * phase1.FrameTimeMs;
        const int phase2Frames = 6;
        const int phase2FrameTimeMs = 80;
        long phase2ElapsedMs = elapsedMs - phase1Ms;
        return phase1Ms > 0 && phase2ElapsedMs >= 0 && phase2ElapsedMs < (long)phase2Frames * phase2FrameTimeMs;
    }

    private static bool TryResolveOrdinaryImage(
        int effectId,
        int dir,
        int currentFrame,
        long nowMs,
        out LegacyHumanWingEffectImageRef image)
    {
        int idx = currentFrame < 64
            ? (dir * 8) + GetAnimatedFrame(nowMs, 8, HumanWingEffectTickMs)
            : currentFrame;

        int baseOffset = (effectId - 1) * HumanFrame;
        if (effectId >= 35)
        {
            int start = effectId switch
            {
                41 => 7200,
                42 => 7800,
                43 => 12000,
                44 => 12600,
                45 => 13200,
                46 => 13800,
                _ => baseOffset - 20400
            };

            return BuildImage(LegacyHumanWingEffectArchive.HumEffect3, start + idx, effectId, out image);
        }

        if (effectId >= 20)
            return BuildImage(LegacyHumanWingEffectArchive.HumEffect2, baseOffset - 12000 + idx, effectId, out image);

        return BuildImage(LegacyHumanWingEffectArchive.HumEffect, baseOffset + idx, effectId, out image);
    }

    private static bool ShouldUseSmiteLongHitPhase1WarModeFrame(
        int effectId,
        ushort action,
        bool useCboLib,
        bool smiteLongHitPhase2) =>
        action == Grobal2.SM_SMITELONGHIT &&
        useCboLib &&
        !smiteLongHitPhase2 &&
        (effectId < 20 || effectId == 50);

    private static bool ShouldUseSmiteLongHitPhase1CurrentFrame(
        int effectId,
        ushort action,
        bool useCboLib,
        bool smiteLongHitPhase2) =>
        action == Grobal2.SM_SMITELONGHIT &&
        useCboLib &&
        !smiteLongHitPhase2 &&
        effectId >= 20 &&
        effectId != 50;

    private static bool TryResolveCboImage(
        int effectId,
        int dir,
        int currentFrame,
        int frameCount,
        int ndir,
        int maxIdx,
        long nowMs,
        out LegacyHumanWingEffectImageRef image)
    {
        int idx = currentFrame < maxIdx
            ? (dir * ndir) + GetAnimatedFrame(nowMs, Math.Max(1, frameCount), HumanWingEffectTickMs)
            : currentFrame;

        int offset = (effectId - 1) * CboFrame;
        if (offset >= 68000)
        {
            int start = effectId switch
            {
                41 => 24000,
                42 => 26000,
                43 => 40000,
                44 => 42000,
                45 => 44000,
                46 => 46000,
                _ => offset - 68000
            };

            return BuildImage(LegacyHumanWingEffectArchive.CboHumEffect3, start + idx, effectId, out image);
        }

        if (offset >= 56000)
            return BuildImage(LegacyHumanWingEffectArchive.CboHumEffect2, offset - 56000 + idx, effectId, out image);

        return BuildImage(LegacyHumanWingEffectArchive.CboHumEffect, offset + idx, effectId, out image);
    }

    private static bool TryGetCboSpellEffectPlan(int effectNumber, out int frameCount, out int ndir, out int maxIdx)
    {
        frameCount = 0;
        ndir = 0;
        maxIdx = 0;

        switch (effectNumber)
        {
            case 104:
                frameCount = 6;
                ndir = 10;
                maxIdx = 640;
                return true;
            case 112:
                frameCount = 6;
                ndir = 10;
                maxIdx = 720;
                return true;
            case 106:
                frameCount = 8;
                ndir = 10;
                maxIdx = 800;
                return true;
            case 105:
                frameCount = 10;
                ndir = 10;
                maxIdx = 880;
                return true;
            case 107:
                frameCount = 13;
                ndir = 10;
                maxIdx = 1040;
                return true;
            case 108:
                frameCount = 6;
                ndir = 10;
                maxIdx = 1200;
                return true;
            case 109:
                frameCount = 12;
                ndir = 20;
                maxIdx = 1440;
                return true;
            case 110:
                frameCount = 12;
                ndir = 20;
                maxIdx = 1600;
                return true;
            case 111:
                frameCount = 14;
                ndir = 20;
                maxIdx = 1760;
                return true;
            default:
                return false;
        }
    }

    private static int GetWarModeDefaultFrame(int dir) => 192 + (dir & 7);

    private static int GetAnimatedFrame(long nowMs, int frameCount, int tickMs)
    {
        if (nowMs < 0)
            nowMs = 0;

        return (int)((nowMs / Math.Max(1, tickMs)) % Math.Max(1, frameCount));
    }

    private static bool BuildImage(
        LegacyHumanWingEffectArchive archive,
        int imageIndex,
        int effectId,
        out LegacyHumanWingEffectImageRef image)
    {
        image = default;
        if (imageIndex < 0)
            return false;

        image = new LegacyHumanWingEffectImageRef(archive, imageIndex, effectId);
        return true;
    }
}
