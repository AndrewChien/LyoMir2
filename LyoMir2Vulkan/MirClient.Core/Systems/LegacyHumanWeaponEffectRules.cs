using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyHumanWeaponEffectArchive
{
    HumEffect2,
    HumEffect3,
    CboHumEffect,
    CboHumEffect2,
    CboHumEffect3,
    ExtraWeaponEffect
}

public readonly record struct LegacyHumanWeaponEffectImageRef(
    LegacyHumanWeaponEffectArchive Archive,
    int ImageIndex,
    int EffectId,
    int FileIndex = 0);

public static class LegacyHumanWeaponEffectRules
{
    public const int HumanFrame = 600;
    public const int CboFrame = 2000;
    public const int WeaponEffectTickMs = 200;

    public static bool TryResolveImage(
        int effectId,
        int weaponShape,
        int sex,
        ushort action,
        int magicEffectNumber,
        int dir,
        int currentFrame,
        bool useCboLib,
        bool smiteLongHitPhase2,
        long nowMs,
        out LegacyHumanWeaponEffectImageRef image)
    {
        image = default;

        if (effectId <= 0)
            return false;

        dir &= 7;
        sex &= 1;

        if (action == Grobal2.SM_SMITELONGHIT && useCboLib && !smiteLongHitPhase2)
            return TryResolveOrdinaryImage(effectId, sex, GetWarModeDefaultFrame(dir), out image);

        if (useCboLib &&
            TryGetCboWeaponEffectPlan(action, magicEffectNumber, smiteLongHitPhase2, out int frameCount, out int ndir, out int maxIdx))
        {
            return TryResolveCboImage(effectId, weaponShape, sex, dir, currentFrame, frameCount, ndir, maxIdx, nowMs, out image);
        }

        return TryResolveOrdinaryImage(effectId, sex, currentFrame, out image);
    }

    private static bool TryResolveOrdinaryImage(
        int effectId,
        int sex,
        int currentFrame,
        out LegacyHumanWeaponEffectImageRef image)
    {
        image = default;

        if (currentFrame < 0)
            return false;

        return effectId switch
        {
            1 or 2 => BuildImage(
                LegacyHumanWeaponEffectArchive.HumEffect2,
                (HumanFrame * (((effectId - 1) * 2) + sex)) + currentFrame,
                effectId,
                out image),
            3 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect2, 6000 + (HumanFrame * sex) + currentFrame, effectId, out image),
            4 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect2, 8400 + (HumanFrame * sex) + currentFrame, effectId, out image),
            5 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect2, 9600 + (HumanFrame * sex) + currentFrame, effectId, out image),
            6 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect2, 10800 + (HumanFrame * sex) + currentFrame, effectId, out image),
            7 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 6000 + (HumanFrame * sex) + currentFrame, effectId, out image),
            8 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 3600 + (HumanFrame * sex) + currentFrame, effectId, out image),
            9 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 4800 + (HumanFrame * sex) + currentFrame, effectId, out image),
            10 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 9600 + (HumanFrame * sex) + currentFrame, effectId, out image),
            11 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 8400 + (HumanFrame * sex) + currentFrame, effectId, out image),
            12 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 10800 + (HumanFrame * sex) + currentFrame, effectId, out image),
            13 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 14400 + (HumanFrame * sex) + currentFrame, effectId, out image),
            14 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 15600 + (HumanFrame * sex) + currentFrame, effectId, out image),
            15 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect3, 16800 + (HumanFrame * sex) + currentFrame, effectId, out image),
            16 => BuildImage(LegacyHumanWeaponEffectArchive.HumEffect2, 13200 + (HumanFrame * sex) + currentFrame, effectId, out image),
            > 99 => BuildImage(
                LegacyHumanWeaponEffectArchive.ExtraWeaponEffect,
                (HumanFrame * sex) + currentFrame,
                effectId,
                out image,
                fileIndex: effectId),
            _ => false
        };
    }

    private static bool TryResolveCboImage(
        int effectId,
        int weaponShape,
        int sex,
        int dir,
        int currentFrame,
        int frameCount,
        int ndir,
        int maxIdx,
        long nowMs,
        out LegacyHumanWeaponEffectImageRef image)
    {
        image = default;

        if (currentFrame < 0)
            return false;

        int idx = currentFrame < maxIdx
            ? (dir * ndir) + GetAnimatedFrame(nowMs, Math.Max(1, frameCount), WeaponEffectTickMs)
            : currentFrame;

        return currentFrame < maxIdx
            ? TryResolveCboAnimatedImage(effectId, weaponShape, sex, idx, out image)
            : TryResolveCboActionFrameImage(effectId, sex, idx, out image);
    }

    private static bool TryResolveCboAnimatedImage(
        int effectId,
        int weaponShape,
        int sex,
        int idx,
        out LegacyHumanWeaponEffectImageRef image)
    {
        image = default;

        return effectId switch
        {
            1 or 2 => BuildImage(
                LegacyHumanWeaponEffectArchive.CboHumEffect,
                40000 + (CboFrame * (((effectId - 1) * 2) + sex)) + idx,
                effectId,
                out image),
            3 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect2, 4000 + (CboFrame * sex) + idx, effectId, out image),
            4 => TryResolveCboShape4Image(weaponShape, sex, idx, effectId, out image),
            7 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 20000 + (CboFrame * sex) + idx, effectId, out image),
            8 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 12000 + (CboFrame * sex) + idx, effectId, out image),
            9 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 16000 + (CboFrame * sex) + idx, effectId, out image),
            10 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 32000 + (CboFrame * sex) + idx, effectId, out image),
            11 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 28000 + (CboFrame * sex) + idx, effectId, out image),
            12 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 36000 + (CboFrame * sex) + idx, effectId, out image),
            13 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 48000 + (CboFrame * sex) + idx, effectId, out image),
            14 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 52000 + (CboFrame * sex) + idx, effectId, out image),
            15 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 56000 + (CboFrame * sex) + idx, effectId, out image),
            _ => false
        };
    }

    private static bool TryResolveCboActionFrameImage(
        int effectId,
        int sex,
        int idx,
        out LegacyHumanWeaponEffectImageRef image)
    {
        image = default;

        return effectId switch
        {
            1 or 2 => BuildImage(
                LegacyHumanWeaponEffectArchive.CboHumEffect,
                40000 + (CboFrame * (((effectId - 1) * 2) + sex)) + idx,
                effectId,
                out image),
            3 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect2, 4000 + (CboFrame * sex) + idx, effectId, out image),
            4 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect2, 12000 + (CboFrame * sex) + idx, effectId, out image),
            5 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect2, 16000 + (CboFrame * sex) + idx, effectId, out image),
            6 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect2, 20000 + (CboFrame * sex) + idx, effectId, out image),
            7 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 20000 + (CboFrame * sex) + idx, effectId, out image),
            8 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 12000 + (CboFrame * sex) + idx, effectId, out image),
            9 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 16000 + (CboFrame * sex) + idx, effectId, out image),
            10 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 32000 + (CboFrame * sex) + idx, effectId, out image),
            11 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 28000 + (CboFrame * sex) + idx, effectId, out image),
            12 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 36000 + (CboFrame * sex) + idx, effectId, out image),
            13 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 48000 + (CboFrame * sex) + idx, effectId, out image),
            14 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 52000 + (CboFrame * sex) + idx, effectId, out image),
            15 => BuildImage(LegacyHumanWeaponEffectArchive.CboHumEffect3, 56000 + (CboFrame * sex) + idx, effectId, out image),
            _ => false
        };
    }

    private static bool TryResolveCboShape4Image(
        int weaponShape,
        int sex,
        int idx,
        int effectId,
        out LegacyHumanWeaponEffectImageRef image)
    {
        int baseIndex = weaponShape switch
        {
            160 or 161 => 12000,
            162 or 163 => 16000,
            164 or 165 => 20000,
            _ => -1
        };

        if (baseIndex < 0)
        {
            image = default;
            return false;
        }

        return BuildImage(
            LegacyHumanWeaponEffectArchive.CboHumEffect2,
            baseIndex + (CboFrame * sex) + idx,
            effectId,
            out image);
    }

    private static bool TryGetCboWeaponEffectPlan(
        ushort action,
        int magicEffectNumber,
        bool smiteLongHitPhase2,
        out int frameCount,
        out int ndir,
        out int maxIdx)
    {
        if (action == Grobal2.SM_SMITELONGHIT3)
        {
            frameCount = 6;
            ndir = 10;
            maxIdx = 160;
            return true;
        }

        return LegacyHumanWingEffectRules.TryGetCboActionEffectPlan(
            action,
            magicEffectNumber,
            smiteLongHitPhase2,
            out frameCount,
            out ndir,
            out maxIdx);
    }

    private static int GetWarModeDefaultFrame(int dir) => 192 + (dir & 7);

    private static int GetAnimatedFrame(long nowMs, int frameCount, int tickMs)
    {
        if (nowMs < 0)
            nowMs = 0;

        return (int)((nowMs / Math.Max(1, tickMs)) % Math.Max(1, frameCount));
    }

    private static bool BuildImage(
        LegacyHumanWeaponEffectArchive archive,
        int imageIndex,
        int effectId,
        out LegacyHumanWeaponEffectImageRef image,
        int fileIndex = 0)
    {
        image = default;
        if (imageIndex < 0)
            return false;

        image = new LegacyHumanWeaponEffectImageRef(archive, imageIndex, effectId, fileIndex);
        return true;
    }
}
