using MirClient.Core.Effects;
using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyHumanHitEffectImageRef(
    MagicEffectArchiveRef Archive,
    int ImageIndex,
    int RelativeFrame);

public static class LegacyHumanHitEffectRules
{
    public const int RushExBase = 80;
    public const int RushExDirStride = 10;
    public const int SmiteHitBase = 160;
    public const int SmiteHitDirStride = 20;
    public const int SmiteLongHitPhase1Base = 1920;
    public const int SmiteLongHitPhase2Base = 320;
    public const int SmiteLongHitDirStride = 10;
    public const int SmiteLongHit3Base = 2380;
    public const int SmiteLongHit3DirStride = 10;
    public const int SmiteLongHit2Base = 400;
    public const int SmiteLongHit2DirStride = 20;
    public const int SmiteWideHitBase = 560;
    public const int SmiteWideHitDirStride = 10;
    public const int WsjAttackHitEffectNumber = 7;

    public static bool TryResolveImage(
        ushort action,
        int dir,
        int absoluteFrame,
        int magicFireLevel,
        bool smiteLongHitPhase2,
        bool useCboLib,
        out LegacyHumanHitEffectImageRef image)
    {
        image = default;
        dir &= 7;

        if (useCboLib && TryResolveCboImage(action, dir, absoluteFrame, smiteLongHitPhase2, out image))
            return true;

        int hitEffectNumber = GetLegacyHitEffectNumber(action, magicFireLevel);
        if (hitEffectNumber <= 0)
            return false;

        MirActionTiming.HumanActionInfo info = MirActionTiming.GetHumanActionInfo(action);
        if (info.Frames <= 0)
            return false;

        int startFrame = info.Start + (dir * (info.Frames + info.Skip));
        int relativeFrame = absoluteFrame - startFrame;
        if ((uint)relativeFrame >= (uint)info.Frames)
            return false;

        if (!MagicEffectAtlas.TryGetEffectBase(hitEffectNumber - 1, mType: 1, out MagicEffectArchiveRef archive, out int baseIndex))
            return false;

        image = new LegacyHumanHitEffectImageRef(
            archive,
            baseIndex + (dir * 10) + relativeFrame,
            relativeFrame);
        return true;
    }

    public static bool TryResolveImage(
        ushort action,
        int dir,
        int absoluteFrame,
        int magicFireLevel,
        bool smiteLongHitPhase2,
        out LegacyHumanHitEffectImageRef image) =>
        TryResolveImage(action, dir, absoluteFrame, magicFireLevel, smiteLongHitPhase2, useCboLib: true, out image);

    private static bool TryResolveCboImage(
        ushort action,
        int dir,
        int absoluteFrame,
        bool smiteLongHitPhase2,
        out LegacyHumanHitEffectImageRef image)
    {
        image = default;

        MagicEffectArchiveRef archive;
        int startFrame;
        int frames;
        int baseIndex;
        int dirStride;

        switch (action)
        {
            case Grobal2.SM_RUSHEX:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, RushExBase, RushExDirStride);
                break;

            case Grobal2.SM_SMITEHIT:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, SmiteHitBase, SmiteHitDirStride);
                break;

            case Grobal2.SM_SMITELONGHIT:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                if (smiteLongHitPhase2)
                    (startFrame, frames, baseIndex, dirStride) = GetFixedFramePlan(dir, start: 320, frames: 6, skip: 4, SmiteLongHitPhase2Base, SmiteLongHitDirStride);
                else
                    (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, SmiteLongHitPhase1Base, SmiteLongHitDirStride);
                break;

            case Grobal2.SM_SMITELONGHIT3:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8Images2);
                (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, SmiteLongHit3Base, SmiteLongHit3DirStride);
                break;

            case Grobal2.SM_SMITELONGHIT2:
            case Grobal2.SM_SMITEWIDEHIT2:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, SmiteLongHit2Base, SmiteLongHit2DirStride);
                break;

            case Grobal2.SM_SMITEWIDEHIT:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                (startFrame, frames, baseIndex, dirStride) = GetActionFramePlan(action, dir, SmiteWideHitBase, SmiteWideHitDirStride);
                break;

            default:
                return false;
        }

        int relativeFrame = absoluteFrame - startFrame;
        if ((uint)relativeFrame >= (uint)frames)
            return false;

        image = new LegacyHumanHitEffectImageRef(
            archive,
            baseIndex + (dir * dirStride) + relativeFrame,
            relativeFrame);
        return true;
    }

    private static int GetLegacyHitEffectNumber(ushort action, int magicFireLevel)
    {
        int hitEffectNumber = action switch
        {
            Grobal2.SM_POWERHIT => 1,
            Grobal2.SM_LONGHIT => 2,
            Grobal2.SM_WIDEHIT => 3,
            Grobal2.SM_FIREHIT => 4,
            Grobal2.SM_CRSHIT => 5,
            Grobal2.SM_HERO_LONGHIT2 => 6,
            Grobal2.SM_WSJATTACK => WsjAttackHitEffectNumber,
            Grobal2.SM_HERO_LONGHIT => 8,
            _ => 0
        };

        if (hitEffectNumber is >= 1 and <= 4)
        {
            hitEffectNumber += (magicFireLevel / 4) switch
            {
                1 => 101,
                2 => 201,
                3 => 301,
                _ => 0
            };
        }

        return hitEffectNumber;
    }

    private static (int StartFrame, int Frames, int BaseIndex, int DirStride) GetActionFramePlan(
        ushort action,
        int dir,
        int baseIndex,
        int dirStride)
    {
        MirActionTiming.HumanActionInfo info = MirActionTiming.GetHumanActionInfo(action);
        return GetFixedFramePlan(dir, info.Start, info.Frames, info.Skip, baseIndex, dirStride);
    }

    private static (int StartFrame, int Frames, int BaseIndex, int DirStride) GetFixedFramePlan(
        int dir,
        int start,
        int frames,
        int skip,
        int baseIndex,
        int dirStride)
    {
        int startFrame = start + (dir * (frames + skip));
        return (startFrame, frames, baseIndex, dirStride);
    }
}
