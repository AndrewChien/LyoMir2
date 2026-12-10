namespace MirClient.Core.Effects;

public static class MapMagicEffectAtlas
{
    public const int RedThunderEffectNumber = 80;
    public const int RedThunderVariantCount = 7;
    private const int RedThunderVariantStride = 10;

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
        => TryGetInfo(effectNumber, effectType, magicLevel: 0, poison: 0, selfX: 0, selfY: 0, out archive, out startIndex, out frames, out frameTimeMs);

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        int selfX,
        int selfY,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
        => TryGetInfo(effectNumber, effectType, magicLevel: 0, poison: 0, selfX, selfY, out archive, out startIndex, out frames, out frameTimeMs);

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        int magicLevel,
        int poison,
        int selfX,
        int selfY,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
    {
        archive = default;
        startIndex = 0;
        frames = 0;
        frameTimeMs = 0;

        if (effectNumber <= 0)
            return false;

        // Best-effort subset aligned with Delphi `magiceff.pas:TMagicEff.Create` special cases.
        switch (effectNumber)
        {
            case 4 when (MagicType)effectType == MagicType.Explosion:
                if (magicLevel / 4 is >= 1 and <= 3)
                {
                    archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                    startIndex = (poison == 2 ? 830 : 620) + (((magicLevel / 4) - 1) * 10);
                    frames = 8;
                    frameTimeMs = 80;
                    return true;
                }

                break;
            case 18 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                startIndex = 1570;
                frames = 10;
                frameTimeMs = 80;
                return true;
            case 21 when (MagicType)effectType == MagicType.Explosion:
                switch (magicLevel / 4)
                {
                    case 1:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                        startIndex = 350;
                        frames = 11;
                        frameTimeMs = 80;
                        return true;
                    case 2:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                        startIndex = 380;
                        frames = 11;
                        frameTimeMs = 80;
                        return true;
                    case 3:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                        startIndex = 410;
                        frames = 14;
                        frameTimeMs = 80;
                        return true;
                    default:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                        startIndex = 1660;
                        frames = 20;
                        frameTimeMs = 80;
                        return true;
                }
            case 26 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                startIndex = 3990;
                frames = 10;
                frameTimeMs = 80;
                return true;
            case 27 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                startIndex = 1800;
                frames = 10;
                frameTimeMs = 80;
                return true;
            case 30 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                startIndex = 3930;
                frames = 16;
                frameTimeMs = 80;
                return true;
            case 31 when (MagicType)effectType == MagicType.Explosion:
                switch (magicLevel / 4)
                {
                    case 1:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8);
                        startIndex = 90;
                        frames = 18;
                        frameTimeMs = 80;
                        return true;
                    case 2:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8);
                        startIndex = 110;
                        frames = 18;
                        frameTimeMs = 80;
                        return true;
                    case 3:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8);
                        startIndex = 130;
                        frames = 18;
                        frameTimeMs = 80;
                        return true;
                    default:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
                        startIndex = 3850;
                        frames = 20;
                        frameTimeMs = 80;
                        return true;
                }
            case 40 when (MagicType)effectType == MagicType.Explosion:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 620;
                frames = 20;
                frameTimeMs = 100;
                return true;
            case 45 when (MagicType)effectType == MagicType.Explosion:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 920;
                frames = 20;
                frameTimeMs = 120;
                return true;
            case 47 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic2);
                startIndex = 1010;
                frames = 14;
                frameTimeMs = 120;
                return true;
            case 48 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                int bloodLevelBucket = magicLevel / 4;
                startIndex = bloodLevelBucket switch
                {
                    1 => 690,
                    2 => 840,
                    3 => 990,
                    _ => 1060
                };
                frames = 20;
                frameTimeMs = bloodLevelBucket == 0 ? 85 : 70;
                return true;
            case 49 when (MagicType)effectType == MagicType.Explosion:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 1110;
                frames = 10;
                frameTimeMs = 120;
                return true;
            case 51 when (MagicType)effectType == MagicType.Explosion:
                switch (magicLevel / 4)
                {
                    case 1:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 530;
                        break;
                    case 2:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 560;
                        break;
                    case 3:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 590;
                        break;
                    default:
                        if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                            return false;
                        startIndex = 650;
                        break;
                }

                frames = 30;
                frameTimeMs = 60;
                return true;
            case 106 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                startIndex = 3150;
                frames = 8;
                frameTimeMs = 80;
                return true;
            case 112 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.CboEffect);
                startIndex = 4020;
                frames = 10;
                frameTimeMs = 80;
                return true;
            case MagicEffExplosionAtlas.DragonExplosionEffectNumber when (MagicType)effectType == MagicType.Explosion:
                return MagicEffExplosionAtlas.TryGetInfo(effectNumber, effectType, magicLevel, selfX, selfY, out archive, out startIndex, out frames, out frameTimeMs);
            case 125 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic10);
                startIndex = 80;
                frames = 17;
                frameTimeMs = 80;
                return true;
            case 127 when (MagicType)effectType == MagicType.Explosion:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic10);
                startIndex = 30;
                frames = 21;
                frameTimeMs = 80;
                return true;
            case 80 when (MagicType)effectType == MagicType.RedGroundThunder:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 400;
                frames = 5;
                frameTimeMs = 50;
                return true;
            case 91 when (MagicType)effectType == MagicType.Lava:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 440;
                frames = 20;
                frameTimeMs = 50;
                return true;
            case 92 when (MagicType)effectType == MagicType.Spurt:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 470;
                frames = 10;
                frameTimeMs = 50;
                return true;
            case 70:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 400;
                frames = 5;
                frameTimeMs = 50;
                return true;
            case 71:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 440;
                frames = 20;
                frameTimeMs = 50;
                return true;
            case 72:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 470;
                frames = 10;
                frameTimeMs = 50;
                return true;
            case RedThunderEffectNumber:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 230;
                frames = 5;
                frameTimeMs = 50;
                return true;
            case 105 when (MagicType)effectType == MagicType.Thunder:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 2120 + 1230;
                frames = 20;
                frameTimeMs = 100;
                return true;
            case >= 106 and <= 110 when (MagicType)effectType == MagicType.Thunder:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 2160 + 1230 + ((effectNumber - 106) * 20);
                frames = 20;
                frameTimeMs = 100;
                return true;
            case 90:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 350;
                frames = 34;
                frameTimeMs = 50;
                return true;
            case 100 when (MagicType)effectType == MagicType.Thunder:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 780;
                frames = 9;
                frameTimeMs = 80;
                return true;
            case 101 when (MagicType)effectType == MagicType.Thunder:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 790;
                frames = 10;
                frameTimeMs = 90;
                return true;
            case 61 when (MagicType)effectType == MagicType.Thunder:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 495;
                frames = 24;
                frameTimeMs = 90;
                return true;
            case 62 when (MagicType)effectType == MagicType.Thunder:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 390;
                frames = 25;
                frameTimeMs = 90;
                return true;
            case 64 when (MagicType)effectType == MagicType.Thunder:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 230;
                frames = 27;
                frameTimeMs = 90;
                return true;
            case 65 when (MagicType)effectType == MagicType.Thunder:
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 560;
                frames = 37;
                frameTimeMs = 90;
                return true;
            case 34 when (MagicType)effectType == MagicType.ThunderEx:
                switch (magicLevel / 4)
                {
                    case 1:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 380;
                        frames = 9;
                        frameTimeMs = 100;
                        return true;
                    case 2:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 390;
                        frames = 9;
                        frameTimeMs = 100;
                        return true;
                    case 3:
                        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic9);
                        startIndex = 400;
                        frames = 9;
                        frameTimeMs = 100;
                        return true;
                    default:
                        if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                            return false;

                        startIndex = 140;
                        frames = 20;
                        frameTimeMs = 100;
                        return true;
                }
            case 91:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Dragon);
                startIndex = 440;
                frames = 20;
                frameTimeMs = 50;
                return true;
            case 92:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic2);
                startIndex = 1250;
                frames = 14;
                frameTimeMs = 50;
                return true;
            case 93:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic2);
                startIndex = 1280;
                frames = 10;
                frameTimeMs = 50;
                return true;
            case 32 when (MagicType)effectType == MagicType.GroundEffect:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                startIndex = 3580;
                frames = 20;
                frameTimeMs = 20;
                return true;
            case 33 when (MagicType)effectType == MagicType.GroundEffect:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 24);
                startIndex = 3730;
                frames = 20;
                frameTimeMs = 120;
                return true;
            case 37 when (MagicType)effectType == MagicType.GroundEffect:
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 22);
                startIndex = 3520;
                frames = 20;
                frameTimeMs = 20;
                return true;
            case MagicEffExplosionAtlas.DragonBlastEffectNumber when (MagicType)effectType == MagicType.Explosion:
                return MagicEffExplosionAtlas.TryGetInfo(effectNumber, effectType, magicLevel: 0, selfX, selfY, out archive, out startIndex, out frames, out frameTimeMs);
        }

        if ((MagicType)effectType == MagicType.Thunder)
        {
            switch (magicLevel / 4)
            {
                case 1:
                    archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                    startIndex = 210;
                    frames = 5;
                    frameTimeMs = 80;
                    return true;
                case 2:
                    archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                    startIndex = 230;
                    frames = 5;
                    frameTimeMs = 80;
                    return true;
                case 3:
                    archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7);
                    startIndex = 250;
                    frames = 7;
                    frameTimeMs = 80;
                    return true;
                default:
                    archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic2);
                    startIndex = 10;
                    frames = 6;
                    frameTimeMs = MagicEffTimeline.DefaultFrameTimeMs;
                    return true;
            }
        }

        if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out int baseIndex))
            return false;

        if ((uint)effectType > byte.MaxValue)
            effectType = 0;

        MagicEffTimelineInfo timeline = MagicEffTimeline.Get((byte)effectType);

        startIndex = baseIndex + MagicEffTimeline.ExplosionBaseOffset;
        frames = timeline.ExplosionFrames > 0 ? timeline.ExplosionFrames : MapMagicEffect.DefaultFrames;
        frameTimeMs = timeline.FrameTimeMs > 0 ? timeline.FrameTimeMs : MapMagicEffect.DefaultFrameTimeMs;
        return true;
    }

    public static int ResolveImageIndex(
        int effectNumber,
        int effectType,
        byte dir16,
        int startIndex,
        int frame,
        int variantIndex = 0)
    {
        if (IsRedThunderEffect(effectNumber, effectType))
        {
            int variantOffset = Math.Clamp(variantIndex, 0, RedThunderVariantCount - 1) * RedThunderVariantStride;
            return startIndex + variantOffset + frame;
        }

        if (effectNumber == 112 && (MagicType)effectType == MagicType.Explosion)
            return ResolveDirectional112StartIndex(startIndex, startIndex + 10, dir16) + frame;

        return MagicEffExplosionAtlas.ResolveImageIndex(effectNumber, effectType, dir16, startIndex, frame);
    }

    public static bool UsesLegacyBlend(int effectNumber, int effectType) =>
        IsRedThunderEffect(effectNumber, effectType) ||
        (effectNumber == 90 && (MagicType)effectType == MagicType.Explosion);

    private static bool IsRedThunderEffect(int effectNumber, int effectType) =>
        effectNumber == RedThunderEffectNumber && (MagicType)effectType == MagicType.RedThunder;

    private static int ResolveDirectional112StartIndex(int startIndex, int alternateStartIndex, byte dir16) =>
        dir16 is >= 1 and <= 8 ? startIndex : alternateStartIndex;
}
