namespace MirClient.Core.Effects;

public static class MagicEffExplosionAtlas
{
    public const int DragonExplosionEffectNumber = 116;
    public const int DragonExplosionFirstSegmentStartIndex = 2060;
    public const int DragonExplosionSecondSegmentStartIndex = 2150;
    public const int DragonExplosionFrameSwitch = 6;
    public const int DragonBlastEffectNumber = 117;
    public const int DragonBlastBaseStartIndex = 2200;
    public const int DragonBlastDirStride = 20;

    public static int ResolveImageIndex(int effectNumber, byte dir16, int startIndex, int frame)
    {
        return effectNumber switch
        {
            DragonExplosionEffectNumber when frame >= DragonExplosionFrameSwitch => DragonExplosionSecondSegmentStartIndex + frame - DragonExplosionFrameSwitch,
            DragonExplosionEffectNumber => startIndex + (dir16 / 2) * 10 + frame,
            _ => startIndex + frame
        };
    }

    public static int ResolveImageIndex(int effectNumber, int effectType, byte dir16, int startIndex, int frame)
    {
        if (effectNumber == DragonExplosionEffectNumber && (MagicType)effectType == MagicType.Explosion)
            return ResolveImageIndex(effectNumber, dir16, startIndex, frame);

        if (effectNumber == DragonBlastEffectNumber && (MagicType)effectType == MagicType.Explosion)
            return startIndex + (dir16 / 2) * DragonBlastDirStride + frame;

        return startIndex + frame;
    }

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        int magicLevel,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
        => TryGetInfo(effectNumber, effectType, magicLevel, selfX: 0, selfY: 0, out archive, out startIndex, out frames, out frameTimeMs);

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        int magicLevel,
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

        MagicType magicType = (MagicType)effectType;
        switch (effectNumber)
        {
            case 104 when magicType == MagicType.GroundEffect:
            {
                // Delphi: race 120 TFireDragon SM_LIGHTING creates MAGIC_SOULBALL_ATT1 as
                // `mtGroundEffect`, then overrides `ImgLib=g_WMon33Img`, `MagExplosionBase=2140+1230`.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 2140 + 1230;
                frames = 20;
                frameTimeMs = 50;
                return true;
            }
            case 111 when magicType == MagicType.GroundEffect:
            {
                // Delphi: `TBanyaGuardMon` race 117 `SM_LIGHTING` frame 1 creates `MAGIC_SIDESTONE_ATT1`
                // with `ImgLib=g_WMon33Img`, `MagExplosionBase=2670`, `ExplosionFrame=10`, `NextFrameTime=150`.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 2670;
                frames = 10;
                frameTimeMs = 150;
                return true;
            }
            case 39:
            {
                // Delphi: `TMagicEff.Create` sets `ExplosionFrame=8` for `id=39`.
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out int baseIndex))
                    return false;

                startIndex = baseIndex + MagicEffTimeline.ExplosionBaseOffset;
                frames = 8;
                frameTimeMs = MagicEffTimeline.DefaultFrameTimeMs;
                return true;
            }
            case 75 when magicType == MagicType.ExploBujauk:
            {
                // Delphi: `PlayScn.NewMagic` creates `TExploBujaukEffect` for `Magnumb=75` and uses `MagExplosionBase=220`.
                // Some resource packs don't ship `Magic10.wil`; in our default assets the usable frames live in `Magic5.wil` at 220..222.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic5);
                startIndex = 220;
                frames = 3;
                frameTimeMs = 80;
                return true;
            }
            case 102 when magicType == MagicType.ExploBujauk:
            {
                // Delphi: TBanyaGuardMon race 115 MAGIC_FOX_FIRE2 uses TExploBujaukEffect,
                // MagExplosionBase=1320, ExplosionFrame=10, and fixed explosion DrawBlend from g_WMon33Img.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 1320;
                frames = 10;
                frameTimeMs = 100;
                return true;
            }
            case 103 when magicType == MagicType.ExploBujauk:
            {
                // Delphi: TBanyaGuardMon race 115 MAGIC_FOX_CURSE uses TExploBujaukEffect,
                // MagExplosionBase=1330, ExplosionFrame=20, and fixed explosion DrawBlend from g_WMon33Img.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                startIndex = 1330;
                frames = 20;
                frameTimeMs = 100;
                return true;
            }
            case 63:
            {
                // Delphi: `PlayScn.NewMagic` overrides the explosion to `MagExplosionBase=780; NextFrameTime=100; ExplosionFrame=25`.
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out _))
                    return false;

                startIndex = 780;
                frames = 25;
                frameTimeMs = 100;
                return true;
            }
            case 100:
            case 101:
            {
                // Delphi: `PlayScn.NewMagic` overrides `NextFrameTime=100` and uses `ExplosionFrame=5/10`.
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out int baseIndex))
                    return false;

                startIndex = baseIndex + MagicEffTimeline.ExplosionBaseOffset;
                frames = effectNumber == 100 ? 5 : 10;
                frameTimeMs = 100;
                return true;
            }
            case DragonExplosionEffectNumber:
            {
                // Delphi: `PlayScn.NewMagic` sets `MagExplosionBase=2060+(Dir16 div 2)*10`,
                // `ExplosionFrame=16`, `NextFrameTime=80`, and switches frames 6..15 to 2150...
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8Images2);
                startIndex = DragonExplosionFirstSegmentStartIndex;
                frames = 16;
                frameTimeMs = 80;
                return true;
            }
            case DragonBlastEffectNumber when magicType == MagicType.Explosion:
            {
                // Delphi: `PlayScn.NewMagic` sets `MagExplosionBase=2200+(Dir16 div 2)*20`,
                // `ExplosionFrame=13`, `NextFrameTime=80`, and `ImgLib=g_WMagic8Images2`.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8Images2);
                startIndex = DragonBlastBaseStartIndex;
                frames = 13;
                frameTimeMs = 80;
                return true;
            }
            case 121:
            {
                // Delphi: `PlayScn.NewMagic` overrides the explosion to `MagExplosionBase=0; NextFrameTime=100; ExplosionFrame=8; ImgLib=g_WMagic8Images2`.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic8Images2);
                startIndex = 0;
                frames = 8;
                frameTimeMs = 100;
                return true;
            }
            case 122:
            {
                // Delphi: `PlayScn.NewMagic` overrides the explosion to `MagExplosionBase=860; NextFrameTime=100; ExplosionFrame=20; ImgLib=g_WMagic7Images2`.
                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7Images2);
                startIndex = 860;
                frames = 20;
                frameTimeMs = 100;
                return true;
            }
        }

        if (magicType == MagicType.BujaukGroundEffect)
        {
            switch (effectNumber)
            {
                case 74:
            {
                // Delphi: `TBujaukGroundEffect` uses `GetEffectBase(73, 0)` for the explosion part.
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out startIndex))
                    return false;

                frames = 10;
                frameTimeMs = 80;
                return true;
                }
                case 46:
            {
                // Delphi: `img := GetEffectBase(45, 0) + 10 + curframe; ExplosionFrame := 24; NextFrameTime := 50`.
                if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, selfX, selfY, out archive, out int baseIndex))
                    return false;

                startIndex = baseIndex + MagicEffTimeline.FlyBaseOffset;
                frames = 24;
                frameTimeMs = 50;
                    return true;
                }
                case 11:
                    return TryGetBujauk11Or12ExplosionInfo(
                        magicLevel,
                        fallbackStartIndex: 1160 + 160,
                        level1StartIndex: 2470,
                        level2StartIndex: 2490,
                        level3StartIndex: 2520,
                        out archive,
                        out startIndex,
                        out frames,
                        out frameTimeMs);
                case 12:
                    return TryGetBujauk11Or12ExplosionInfo(
                        magicLevel,
                        fallbackStartIndex: 1160 + 180,
                        level1StartIndex: 2410,
                        level2StartIndex: 2430,
                        level3StartIndex: 2450,
                        out archive,
                        out startIndex,
                        out frames,
                        out frameTimeMs);
            }
        }

        return MapMagicEffectAtlas.TryGetInfo(effectNumber, effectType, selfX, selfY, out archive, out startIndex, out frames, out frameTimeMs);
    }

    private static bool TryGetBujauk11Or12ExplosionInfo(
        int magicLevel,
        int fallbackStartIndex,
        int level1StartIndex,
        int level2StartIndex,
        int level3StartIndex,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
    {
        frames = magicLevel > 3 ? 20 : 16;
        frameTimeMs = 50;

        archive = magicLevel > 3
            ? new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic7)
            : new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);

        int bucket = magicLevel / 4;
        startIndex = bucket switch
        {
            1 => level1StartIndex,
            2 => level2StartIndex,
            3 => level3StartIndex,
            _ => fallbackStartIndex
        };

        return true;
    }
}
