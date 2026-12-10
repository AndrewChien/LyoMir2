using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyAngelBodyEffectInfo(
    MagicEffectArchiveRef BodyArchive,
    int BodyImageIndex,
    MagicEffectArchiveRef EffectArchive,
    int EffectImageIndex,
    bool HideBody,
    bool EffectBehindBody);

public readonly record struct LegacyAngelSpellEffectInfo(
    MagicEffectArchiveRef Archive,
    int ImageIndex);

public readonly record struct LegacyBanyaGuardDeathDrawInfo(
    bool Applies,
    int BodyFrameIndex,
    bool HideBody,
    bool DrawUseEffectOverlay);

public readonly record struct LegacySnowMonsterEffectInfo(
    bool Applies,
    MagicEffectArchiveRef Archive,
    int ImageIndex,
    bool UsesSecondaryOffset);

public readonly record struct LegacySnowMonsterDrawEffectInfo(
    bool Applies,
    MagicEffectArchiveRef Archive,
    int ImageIndex);

public static class LegacyMonsterSpecialAppearanceVisualRules
{
    public const int AngelRace56 = 56;
    public const int AngelRace81 = 81;
    public const int AngelDefaultArchiveMonFile = 18;
    public const int AngelDefaultBodyBase = 1280;
    public const int AngelDefaultEffectBase = 920;
    public const int AngelSpecialArchiveMonFile = 34;
    public const int AngelAppearance330BodyBase = 20;
    public const int AngelAppearance330EffectBase = 360;
    public const int AngelAppearance330DigBodyBase = 0;
    public const int AngelAppearance330DigEffectBase = 10;
    public const int AngelAppearance336BodyBase = 1840;
    public const int AngelAppearance336EffectBase = 2180;
    public const int AngelAppearance336DigBodyBase = 0;
    public const int AngelAppearance336DigEffectBase = 1830;
    public const int AngelSpecialDigUpStartFrame = 4;
    public const int AngelSpecialDigUpFrames = 6;
    public const int AngelSpecialDigUpFrameTimeMs = 120;
    public const int AngelSpellFrames = 6;
    public const int AngelSpellFrameTimeMs = 160;

    public const int BanyaGuard27LightingEffectBase = 420;
    public const int BanyaGuard28LightingEffectBase = 930;
    public const int BanyaGuard70HitEffectBase = 2230;
    public const int BanyaGuard71HitEffectBase = 2780;
    public const int BanyaGuard71LightingEffectBase = 2960;
    public const int BanyaGuard72HitEffectBase = 3490;
    public const int BanyaGuard72LightingEffectBase = 3580;
    public const int BanyaGuard78HitEffectBase = 3440;
    public const int BanyaGuard111LightingEffectBase = 3720;
    public const int BanyaGuard113LightingEffectBase = 350;
    public const int BanyaGuard115LightingEffectBase = 0;
    public const int BanyaGuard115Lighting2BodyBase = 420;
    public const int BanyaGuard115Lighting2BodyFrames = 10;
    public const int BanyaGuard117LightingEffectBase = 2665;
    public const int BanyaGuard118LightingEffectBase = 2730;
    public const int BanyaGuard119LightingEffectBase = 2840;
    public const int BanyaGuard118NowDeathEffectBase = 2770;
    public const int BanyaGuard119NowDeathEffectBase = 2880;
    public const int BanyaGuard118119StandEffectBodyStart = 0;
    public const int BanyaGuard118119WalkEffectBodyStart = 10;
    public const int BanyaGuard118119AttackEffectBodyStart = 20;
    public const int BanyaGuard118119UseEffectFrames = 10;

    public const int AxeElectronicScorpionRace = 60;
    public const int AxeBossPigRace = 61;
    public const int AxeSculptureKingRace = 62;
    public const int AxeSkeletonKingRace = 63;
    public const int AxeElectronicScorpionLightingEffectBase = 430;
    public const int AxeBossPigUseEffectBase = 860;
    public const int AxeSculptureKingHitEffectBase = 1490;
    public const int AxeSculptureKingLightingEffectBase = 1380;
    public const int AxeSculptureKingNowDeathEffectBase = 1470;
    public const int AxeSkeletonKingWalkEffectBase = 3060;
    public const int AxeSkeletonKingHitEffectBase = 3140;
    public const int AxeSkeletonKingFlyAxeEffectBase = 3300;
    public const int AxeSkeletonKingLightingEffectBase = 3220;
    public const int AxeSkeletonKingStruckEffectBase = 3380;
    public const int AxeSkeletonKingNowDeathEffectBase = 3400;
    public const int AxeSkeletonKingLightingBodyExtraBase = 80;

    public const int SnowMonsterSpecialMagicNumber = 2;
    public const int SnowMonsterRace38 = 38;
    public const int SnowMonsterRace39 = 39;
    public const int SnowMonsterRace46 = 46;
    public const int SnowMonsterRace38LightingEffectBase = 2570;
    public const int SnowMonsterRace38SpecialLightingEffectBase = 2650;
    public const int SnowMonsterRace39DefaultChrEffectBase = 3240;
    public const int SnowMonsterRace39DefaultLightingEffectBase = 3670;
    public const int SnowMonsterRace39DefaultLightingEffect2Base = 3750;
    public const int SnowMonsterRace39Appearance267ChrEffectBase = 3040;
    public const int SnowMonsterRace39Appearance267LightingEffectBase = 3470;
    public const int SnowMonsterRace39Appearance267LightingEffect2Base = 3550;
    public const int SnowMonsterRace39Appearance268ChrEffectBase = 4070;
    public const int SnowMonsterRace39Appearance268LightingEffectBase = 4500;
    public const int SnowMonsterRace39Appearance268LightingEffect2Base = 4580;
    public const int SnowMonsterRace46SpecialLightingEffectBase = 1180;

    public static bool IsLegacyDead(ushort action, bool isDead) =>
        isDead || action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON;

    public static bool ShouldHideDeathBodySurface(int race, ushort action, bool isDead = false) =>
        race == 117 && IsLegacyDead(action, isDead);

    public static bool TryResolveBanyaGuardDeathDrawInfo(
        int race,
        ushort action,
        bool isDead,
        int dieStartFrame,
        int dieFrames,
        long elapsedMs,
        int dieFrameTimeMs,
        out LegacyBanyaGuardDeathDrawInfo info)
    {
        info = default;

        if (action == Grobal2.SM_SKELETON || !IsLegacyDead(action, isDead) || dieFrames <= 0)
            return false;

        int frame = dieFrames - 1;
        if (race == 117 && action == Grobal2.SM_NOWDEATH && dieFrameTimeMs > 0 && elapsedMs >= 0)
        {
            frame = (int)(elapsedMs / dieFrameTimeMs);
            if (frame >= dieFrames)
                frame = dieFrames - 1;
            if (frame < 0)
                frame = 0;
        }
        else if (race is 118 or 119 && action == Grobal2.SM_NOWDEATH)
        {
            return false;
        }
        else if (race is not (117 or 118 or 119))
        {
            return false;
        }

        info = new LegacyBanyaGuardDeathDrawInfo(
            Applies: true,
            BodyFrameIndex: dieStartFrame + frame,
            HideBody: race == 117,
            DrawUseEffectOverlay: false);
        return true;
    }

    public static bool IsAngelRace(int race) =>
        race is AngelRace56 or AngelRace81;

    public static bool IsAxeMonsterLightingBodyFrameCandidate(int race, ushort action) =>
        action == Grobal2.SM_LIGHTING &&
        race is AxeBossPigRace or AxeSkeletonKingRace;

    public static bool TryResolveAxeMonsterLightingBodyFrameIndex(
        int race,
        ushort action,
        int dir,
        long elapsedMs,
        int attackStartFrame,
        int attackFrames,
        int attackSkip,
        int attackFrameTimeMs,
        out int frameIndex)
    {
        frameIndex = 0;

        if (!IsAxeMonsterLightingBodyFrameCandidate(race, action) || attackFrames <= 0)
            return false;

        int frame = ResolveFiniteEffectFrame(elapsedMs, attackFrames, attackFrameTimeMs);
        if (frame < 0)
            return false;

        int baseIndex = attackStartFrame + (Math.Clamp(dir, 0, 7) * (attackFrames + attackSkip));
        if (race == AxeSkeletonKingRace)
            baseIndex += AxeSkeletonKingLightingBodyExtraBase;

        frameIndex = baseIndex + frame;
        return true;
    }

    public static bool TryResolveAxeMonsterUseEffectInfo(
        int race,
        ushort action,
        int dir,
        long elapsedMs,
        int actionFrames,
        int actionFrameTimeMs,
        out MagicEffectArchiveRef archive,
        out int imageIndex)
    {
        archive = default;
        imageIndex = 0;

        if (!TryResolveAxeMonsterUseEffectBase(race, action, out int archiveMonFile, out int baseIndex, out int dirStride))
            return false;

        int frame;
        if (race == AxeSkeletonKingRace && action == Grobal2.SM_WALK)
        {
            if (actionFrames <= 0 || actionFrameTimeMs <= 0)
                return false;

            if (elapsedMs < 0)
                elapsedMs = 0;

            long totalMs = (long)actionFrames * actionFrameTimeMs;
            if (totalMs <= 0 || elapsedMs >= totalMs)
                return false;

            frame = 0;
        }
        else
        {
            frame = ResolveFiniteEffectFrame(elapsedMs, actionFrames, actionFrameTimeMs);
            if (frame < 0)
                return false;
        }

        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, archiveMonFile);
        imageIndex = baseIndex + (Math.Clamp(dir, 0, 7) * dirStride) + frame;
        return true;
    }

    private static bool TryResolveAxeMonsterUseEffectBase(
        int race,
        ushort action,
        out int archiveMonFile,
        out int baseIndex,
        out int dirStride)
    {
        archiveMonFile = 0;
        baseIndex = 0;
        dirStride = 0;

        switch (race)
        {
            case AxeElectronicScorpionRace when action == Grobal2.SM_LIGHTING:
                archiveMonFile = 19;
                baseIndex = AxeElectronicScorpionLightingEffectBase;
                dirStride = 10;
                return true;
            case AxeBossPigRace when action is Grobal2.SM_HIT or Grobal2.SM_LIGHTING:
                archiveMonFile = 19;
                baseIndex = AxeBossPigUseEffectBase;
                dirStride = 10;
                return true;
            case AxeSculptureKingRace when action == Grobal2.SM_HIT:
                archiveMonFile = 19;
                baseIndex = AxeSculptureKingHitEffectBase;
                dirStride = 10;
                return true;
            case AxeSculptureKingRace when action == Grobal2.SM_LIGHTING:
                archiveMonFile = 19;
                baseIndex = AxeSculptureKingLightingEffectBase;
                dirStride = 10;
                return true;
            case AxeSculptureKingRace when action == Grobal2.SM_NOWDEATH:
                archiveMonFile = 19;
                baseIndex = AxeSculptureKingNowDeathEffectBase;
                dirStride = 0;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_WALK:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingWalkEffectBase;
                dirStride = 10;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_HIT:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingHitEffectBase;
                dirStride = 10;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_FLYAXE:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingFlyAxeEffectBase;
                dirStride = 10;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_LIGHTING:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingLightingEffectBase;
                dirStride = 10;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_STRUCK:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingStruckEffectBase;
                dirStride = 2;
                return true;
            case AxeSkeletonKingRace when action == Grobal2.SM_NOWDEATH:
                archiveMonFile = 20;
                baseIndex = AxeSkeletonKingNowDeathEffectBase;
                dirStride = 4;
                return true;
            default:
                return false;
        }
    }

    private static int ResolveFiniteEffectFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        if (frames <= 0 || frameTimeMs <= 0)
            return -1;

        if (elapsedMs < 0)
            elapsedMs = 0;

        long totalMs = (long)frames * frameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return -1;

        int frame = (int)(elapsedMs / frameTimeMs);
        return frame >= 0 && frame < frames ? frame : -1;
    }

    public static bool TryResolveFiniteDeathEffectFrame(long elapsedMs, int frames, int frameTimeMs, out int frame)
    {
        frame = ResolveFiniteEffectFrame(elapsedMs, frames, frameTimeMs);
        return frame >= 0;
    }

    public static bool UsesSnowMonsterSpecialMagicDeathFrames(int race, ushort action, int magicNumber) =>
        action == Grobal2.SM_LIGHTING &&
        magicNumber == SnowMonsterSpecialMagicNumber &&
        race is SnowMonsterRace38 or SnowMonsterRace39 or SnowMonsterRace46;

    public static bool TryResolveSnowMonsterSpecialMagicBodyFrameIndex(
        int race,
        ushort action,
        int magicNumber,
        int dir,
        long elapsedMs,
        int deathStartFrame,
        int deathFrames,
        int deathSkip,
        int deathFrameTimeMs,
        out int frameIndex)
    {
        frameIndex = 0;

        if (!UsesSnowMonsterSpecialMagicDeathFrames(race, action, magicNumber) || deathFrames <= 0)
            return false;

        int baseIndex = deathStartFrame + (Math.Clamp(dir, 0, 7) * (deathFrames + deathSkip));
        if (deathFrameTimeMs <= 0 || elapsedMs < 0)
        {
            frameIndex = baseIndex;
            return true;
        }

        int frame = ResolveFiniteEffectFrame(elapsedMs, deathFrames, deathFrameTimeMs);
        if (frame < 0)
            return false;

        frameIndex = baseIndex + frame;
        return true;
    }

    public static bool TryResolveSnowMonsterLightingEffectInfo(
        int race,
        int appearance,
        ushort action,
        int magicNumber,
        int dir,
        long elapsedMs,
        int actionStartFrame,
        int effectFrames,
        int frameTimeMs,
        out LegacySnowMonsterEffectInfo primary,
        out LegacySnowMonsterEffectInfo secondary,
        out LegacySnowMonsterDrawEffectInfo chrEffect)
    {
        primary = default;
        secondary = default;
        chrEffect = default;

        if (action != Grobal2.SM_LIGHTING || effectFrames <= 0 || frameTimeMs <= 0)
            return false;

        int frame = ResolveFiniteEffectFrame(elapsedMs, effectFrames, frameTimeMs);
        if (frame < 0)
            return false;

        int dir10 = Math.Clamp(dir, 0, 7) * 10;
        switch (race)
        {
            case SnowMonsterRace38:
                primary = new LegacySnowMonsterEffectInfo(
                    Applies: true,
                    Archive: new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 26),
                    ImageIndex: (magicNumber == SnowMonsterSpecialMagicNumber ? SnowMonsterRace38SpecialLightingEffectBase : SnowMonsterRace38LightingEffectBase) + dir10 + frame,
                    UsesSecondaryOffset: false);
                return true;

            case SnowMonsterRace39:
                int archiveMonFile;
                int chrBase;
                int primaryBase;
                int secondaryBase;
                if (appearance == 267)
                {
                    archiveMonFile = 27;
                    chrBase = SnowMonsterRace39Appearance267ChrEffectBase;
                    primaryBase = SnowMonsterRace39Appearance267LightingEffectBase;
                    secondaryBase = SnowMonsterRace39Appearance267LightingEffect2Base;
                }
                else if (appearance == 268)
                {
                    archiveMonFile = 27;
                    chrBase = SnowMonsterRace39Appearance268ChrEffectBase;
                    primaryBase = SnowMonsterRace39Appearance268LightingEffectBase;
                    secondaryBase = SnowMonsterRace39Appearance268LightingEffect2Base;
                }
                else
                {
                    archiveMonFile = 26;
                    chrBase = SnowMonsterRace39DefaultChrEffectBase;
                    primaryBase = SnowMonsterRace39DefaultLightingEffectBase;
                    secondaryBase = SnowMonsterRace39DefaultLightingEffect2Base;
                }

                MagicEffectArchiveRef race39Archive = new(MagicEffectArchiveKind.Mon, archiveMonFile);
                chrEffect = new LegacySnowMonsterDrawEffectInfo(Applies: true, Archive: race39Archive, ImageIndex: chrBase + actionStartFrame + frame);
                primary = new LegacySnowMonsterEffectInfo(Applies: true, Archive: race39Archive, ImageIndex: primaryBase + dir10 + frame, UsesSecondaryOffset: false);
                secondary = new LegacySnowMonsterEffectInfo(Applies: true, Archive: race39Archive, ImageIndex: secondaryBase + frame, UsesSecondaryOffset: true);
                return true;

            case SnowMonsterRace46 when magicNumber == SnowMonsterSpecialMagicNumber:
                primary = new LegacySnowMonsterEffectInfo(
                    Applies: true,
                    Archive: new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 27),
                    ImageIndex: SnowMonsterRace46SpecialLightingEffectBase + frame,
                    UsesSecondaryOffset: false);
                return true;

            default:
                return false;
        }
    }

    public static bool UsesAngelAttackFrames(int race, ushort action) =>
        IsAngelRace(race) &&
        action is Grobal2.SM_HIT or Grobal2.SM_FLYAXE or Grobal2.SM_LIGHTING or Grobal2.SM_SPELL;

    public static bool TryResolveAngelSpellTimeline(
        int race,
        int appearance,
        out int frames,
        out int frameTimeMs)
    {
        frames = 0;
        frameTimeMs = 0;

        _ = appearance;
        if (!IsAngelRace(race))
            return false;

        frames = AngelSpellFrames;
        frameTimeMs = AngelSpellFrameTimeMs;
        return true;
    }

    public static bool TryResolveAngelSpellEffectInfo(
        int race,
        int appearance,
        ushort action,
        int effectNumber,
        long elapsedMs,
        out LegacyAngelSpellEffectInfo info)
    {
        info = default;

        if (action != Grobal2.SM_SPELL ||
            effectNumber <= 0 ||
            !TryResolveAngelSpellTimeline(race, appearance, out int frames, out int frameTimeMs))
        {
            return false;
        }

        int frame = ResolveFiniteEffectFrame(elapsedMs, frames, frameTimeMs);
        if (frame < 0)
            return false;

        if (!MagicEffectAtlas.TryGetEffectBase(effectNumber - 1, mType: 0, out MagicEffectArchiveRef archive, out int baseIndex))
            return false;

        info = new LegacyAngelSpellEffectInfo(archive, baseIndex + frame);
        return true;
    }

    public static bool TryResolveAngelDeathFrameIndex(
        int race,
        ushort action,
        int dir,
        long elapsedMs,
        int dieStartFrame,
        int dieFrames,
        int dieSkip,
        int dieFrameTimeMs,
        out int frameIndex)
    {
        frameIndex = 0;

        if (!IsAngelRace(race) || action is not (Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH) || dieFrames <= 0)
            return false;

        int baseIndex = dieStartFrame + (Math.Clamp(dir, 0, 7) * (dieFrames + dieSkip));
        if (action == Grobal2.SM_DEATH)
        {
            frameIndex = baseIndex + (dieFrames - 1);
            return true;
        }

        if (dieFrameTimeMs <= 0 || elapsedMs < 0)
        {
            frameIndex = baseIndex;
            return true;
        }

        int frame = (int)(elapsedMs / dieFrameTimeMs);
        if (frame >= dieFrames)
            frame = dieFrames - 1;
        if (frame < 0)
            frame = 0;

        frameIndex = baseIndex + frame;
        return true;
    }

    public static bool UsesAngelSpecialDigUpFrames(int race, int appearance, ushort action) =>
        IsAngelRace(race) &&
        action == Grobal2.SM_DIGUP &&
        appearance is 330 or 336;

    public static bool UsesAngelDefaultDigUpDeathFrames(int race, int appearance, ushort action) =>
        IsAngelRace(race) &&
        action == Grobal2.SM_DIGUP &&
        appearance is not (330 or 336);

    public static bool TryResolveAngelSpecialDigUpFrameIndex(
        int race,
        int appearance,
        ushort action,
        long elapsedMs,
        out int frameIndex)
    {
        frameIndex = 0;

        if (!UsesAngelSpecialDigUpFrames(race, appearance, action))
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        long totalMs = (long)AngelSpecialDigUpFrames * AngelSpecialDigUpFrameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        int frame = (int)(elapsedMs / AngelSpecialDigUpFrameTimeMs);
        if (frame < 0 || frame >= AngelSpecialDigUpFrames)
            return false;

        frameIndex = AngelSpecialDigUpStartFrame + frame;
        return true;
    }

    public static bool IsAngelEffectFrontDirection(int dir) =>
        Math.Clamp(dir, 0, 7) is 0 or 1 or 2 or 6 or 7;

    public static bool TryResolveAngelBodyEffectInfo(
        int race,
        int appearance,
        ushort action,
        int currentFrameIndex,
        int dir,
        out LegacyAngelBodyEffectInfo info)
    {
        info = default;

        if (!IsAngelRace(race) || currentFrameIndex < 0)
            return false;

        MagicEffectArchiveRef archive;
        int bodyBase;
        int effectBase;
        bool hideBody = false;
        bool effectBehindBody = true;

        if (appearance == 330)
        {
            archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, AngelSpecialArchiveMonFile);
            bodyBase = action == Grobal2.SM_DIGUP ? AngelAppearance330DigBodyBase : AngelAppearance330BodyBase;
            effectBase = action == Grobal2.SM_DIGUP ? AngelAppearance330DigEffectBase : AngelAppearance330EffectBase;
            effectBehindBody = !IsAngelEffectFrontDirection(dir);
        }
        else if (appearance == 336)
        {
            archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, AngelSpecialArchiveMonFile);
            bodyBase = action == Grobal2.SM_DIGUP ? AngelAppearance336DigBodyBase : AngelAppearance336BodyBase;
            effectBase = action == Grobal2.SM_DIGUP ? AngelAppearance336DigEffectBase : AngelAppearance336EffectBase;
            effectBehindBody = !IsAngelEffectFrontDirection(dir);
        }
        else
        {
            archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, AngelDefaultArchiveMonFile);
            bodyBase = AngelDefaultBodyBase;
            effectBase = AngelDefaultEffectBase;
            hideBody = action == Grobal2.SM_DIGUP;
        }

        info = new LegacyAngelBodyEffectInfo(
            archive,
            bodyBase + currentFrameIndex,
            archive,
            effectBase + currentFrameIndex,
            hideBody,
            effectBehindBody);
        return true;
    }

    public static bool UsesBanyaGuardNoDirectionBodyFrames(int race, ushort action) =>
        race is >= 117 and <= 119 &&
        action is Grobal2.SM_HIT or Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1;

    public static bool UsesBanyaGuardAttackBodyFrames(int race, ushort action) =>
        race is 113 or 114 &&
        action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1;

    public static bool IsBanyaGuardBodyFrameCandidate(int race, ushort action) =>
        race == 115 && action == Grobal2.SM_LIGHTING_2;

    public static bool IsBanyaGuard118119LiveUseEffectAction(ushort action) =>
        action is Grobal2.SM_TURN or
            Grobal2.SM_WALK or
            Grobal2.SM_BACKSTEP or
            Grobal2.SM_HIT or
            Grobal2.SM_LIGHTING or
            Grobal2.SM_LIGHTING_1;

    public static bool IsBanyaGuard118119LiveUseEffectBodyFrame(ushort action, int currentBodyFrameIndex)
    {
        if (currentBodyFrameIndex >= BanyaGuard118119StandEffectBodyStart &&
            currentBodyFrameIndex < BanyaGuard118119StandEffectBodyStart + BanyaGuard118119UseEffectFrames)
        {
            return IsBanyaGuard118119LiveUseEffectAction(action);
        }

        int startFrame = action switch
        {
            Grobal2.SM_WALK or Grobal2.SM_BACKSTEP => BanyaGuard118119WalkEffectBodyStart,
            Grobal2.SM_HIT or Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1 => BanyaGuard118119AttackEffectBodyStart,
            _ => -1
        };

        return startFrame >= 0 &&
            currentBodyFrameIndex >= startFrame &&
            currentBodyFrameIndex < startFrame + BanyaGuard118119UseEffectFrames;
    }

    public static bool TryResolveBanyaGuard118119UseEffectInfo(
        int race,
        ushort action,
        int currentBodyFrameIndex,
        long elapsedMs,
        int deathFrames,
        int deathFrameTimeMs,
        out MagicEffectArchiveRef archive,
        out int imageIndex)
    {
        archive = default;
        imageIndex = 0;

        if (race is not (118 or 119))
            return false;

        archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);

        if (action == Grobal2.SM_NOWDEATH)
        {
            if (deathFrames <= 0 || deathFrameTimeMs <= 0)
                return false;

            if (elapsedMs < 0)
                elapsedMs = 0;

            int frame = (int)(elapsedMs / deathFrameTimeMs);
            if (frame < 0 || frame >= deathFrames)
                return false;

            int baseIndex = race == 118 ? BanyaGuard118NowDeathEffectBase : BanyaGuard119NowDeathEffectBase;
            imageIndex = baseIndex + frame;
            return true;
        }

        if (!IsBanyaGuard118119LiveUseEffectAction(action) ||
            !IsBanyaGuard118119LiveUseEffectBodyFrame(action, currentBodyFrameIndex))
        {
            return false;
        }

        int liveBaseIndex = race == 118 ? BanyaGuard118LightingEffectBase : BanyaGuard119LightingEffectBase;
        imageIndex = liveBaseIndex + currentBodyFrameIndex;
        return true;
    }

    public static bool TryResolveBanyaGuardBodyFrameIndex(
        int race,
        ushort action,
        int dir,
        long elapsedMs,
        int frameTimeMs,
        out int frameIndex)
    {
        frameIndex = 0;

        if (!IsBanyaGuardBodyFrameCandidate(race, action))
            return false;

        int baseIndex = BanyaGuard115Lighting2BodyBase + (Math.Clamp(dir, 0, 7) * 10);
        if (frameTimeMs <= 0 || elapsedMs < 0)
        {
            frameIndex = baseIndex;
            return true;
        }

        long totalMs = (long)BanyaGuard115Lighting2BodyFrames * frameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0 || frame >= BanyaGuard115Lighting2BodyFrames)
            return false;

        frameIndex = baseIndex + frame;
        return true;
    }

    public static bool TryResolveMagic8EffectImageIndex(
        int appearance,
        ushort action,
        long elapsedMs,
        int frames,
        int frameTimeMs,
        out int imageIndex)
    {
        imageIndex = 0;

        int baseIndex = action switch
        {
            Grobal2.SM_DIGUP => appearance switch
            {
                703 => 220,
                705 => 230,
                707 => 240,
                _ => -1
            },
            Grobal2.SM_NOWDEATH => appearance switch
            {
                703 or 704 => 1970,
                705 or 706 => 1980,
                707 or 708 => 1990,
                _ => -1
            },
            _ => -1
        };

        if (baseIndex < 0 || frames <= 0 || frameTimeMs <= 0)
            return false;

        int frame = ResolveFiniteEffectFrame(elapsedMs, frames, frameTimeMs);
        if (frame < 0)
            return false;

        imageIndex = baseIndex + frame;
        return true;
    }

    public static bool TryResolveBanyaGuardLightingEffectImageIndex(
        int race,
        ushort action,
        int actionStartFrame,
        int frames,
        int frameTimeMs,
        long elapsedMs,
        out int imageIndex)
    {
        imageIndex = 0;

        if (frames <= 0 || frameTimeMs <= 0)
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        long totalMs = (long)frames * frameTimeMs;
        if (totalMs <= 0 || elapsedMs >= totalMs)
            return false;

        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0 || frame >= frames)
            return false;

        switch (race)
        {
            case 117 when action == Grobal2.SM_LIGHTING_1:
                imageIndex = BanyaGuard117LightingEffectBase + frame;
                return true;
            case 118 when action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1:
                imageIndex = BanyaGuard118LightingEffectBase + actionStartFrame + frame;
                return true;
            case 119 when action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1:
                imageIndex = BanyaGuard119LightingEffectBase + actionStartFrame + frame;
                return true;
            default:
                return false;
        }
    }

    public static bool TryResolveBanyaGuardLightingEffectInfo(
        int race,
        ushort action,
        int dir,
        long elapsedMs,
        int frameTimeMs,
        out MagicEffectArchiveRef archive,
        out int imageIndex,
        int actionFrames = 0,
        int actionStartFrame = 20)
    {
        archive = default;
        imageIndex = 0;

        if (frameTimeMs <= 0)
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        int frame = (int)(elapsedMs / frameTimeMs);
        int dir10 = Math.Clamp(dir, 0, 7) * 10;

        switch (race)
        {
            case 70 when action == Grobal2.SM_HIT:
                if (actionFrames <= 0 || frame >= actionFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                imageIndex = BanyaGuard70HitEffectBase + dir10 + frame;
                return true;
            case 71 when action == Grobal2.SM_HIT:
                if (actionFrames <= 0 || frame >= actionFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                imageIndex = BanyaGuard71HitEffectBase + dir10 + frame;
                return true;
            case 72 when action == Grobal2.SM_HIT:
                if (actionFrames <= 0 || frame >= actionFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                imageIndex = BanyaGuard72HitEffectBase + dir10 + frame;
                return true;
            case 78 when action == Grobal2.SM_HIT:
                if (actionFrames <= 0 || frame >= actionFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 22);
                imageIndex = BanyaGuard78HitEffectBase + dir10 + frame;
                return true;
            case 27 when action == Grobal2.SM_LIGHTING:
                if (actionFrames <= 0 || frame >= actionFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 26);
                imageIndex = BanyaGuard27LightingEffectBase + dir10 + frame;
                return true;
            case 28 when action == Grobal2.SM_LIGHTING:
                int effectFrames = actionFrames - 4;
                if (effectFrames <= 0 || frame >= effectFrames)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 26);
                imageIndex = BanyaGuard28LightingEffectBase + dir10 + frame;
                return true;
            case 71 when action == Grobal2.SM_LIGHTING:
                if (frame >= 6)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                imageIndex = BanyaGuard71LightingEffectBase + dir10 + frame;
                return true;
            case 72 when action == Grobal2.SM_LIGHTING:
                if (frame >= 6)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 21);
                imageIndex = BanyaGuard72LightingEffectBase + frame;
                return true;
            case 111 when action == Grobal2.SM_LIGHTING:
                if (frame >= 10)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 24);
                imageIndex = BanyaGuard111LightingEffectBase + frame;
                return true;
            case 113 when action == Grobal2.SM_LIGHTING:
                if (frame >= 6)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                imageIndex = BanyaGuard113LightingEffectBase + dir10 + frame;
                return true;
            case 115 when action == Grobal2.SM_LIGHTING_2:
                if (frame >= 11)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 2);
                imageIndex = BanyaGuard115LightingEffectBase + frame;
                return true;
            case 117 when action == Grobal2.SM_LIGHTING_1:
                if (frame >= 4)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                imageIndex = BanyaGuard117LightingEffectBase + frame;
                return true;
            case 118 when action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1:
                if (frame >= 10)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                imageIndex = BanyaGuard118LightingEffectBase + actionStartFrame + frame;
                return true;
            case 119 when action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1:
                if (frame >= 10)
                    return false;

                archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Mon, 33);
                imageIndex = BanyaGuard119LightingEffectBase + actionStartFrame + frame;
                return true;
            default:
                return false;
        }
    }
}
