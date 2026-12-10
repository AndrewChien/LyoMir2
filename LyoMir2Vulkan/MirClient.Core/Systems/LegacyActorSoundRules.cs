using MirClient.Core.World;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyActorSoundRules
{
    private const int SndHitShort = 50;
    private const int SndHitWooden = 51;
    private const int SndHitSword = 52;
    private const int SndHitDo = 53;
    private const int SndHitAxe = 54;
    private const int SndHitClub = 55;
    private const int SndHitLong = 56;
    private const int SndHitFist = 57;
    private const int SndStruckShort = 60;
    private const int SndStruckWooden = 61;
    private const int SndStruckSword = 62;
    private const int SndStruckDo = 63;
    private const int SndStruckAxe = 64;
    private const int SndStruckClub = 65;
    private const int SndStruckBodySword = 70;
    private const int SndStruckBodyAxe = 71;
    private const int SndStruckBodyLongstick = 72;
    private const int SndStruckBodyFist = 73;
    private const int SndStruckArmorSword = 80;
    private const int SndStruckArmorAxe = 81;
    private const int SndStruckArmorLongstick = 82;
    private const int SndStruckArmorFist = 83;
    private const int SndWalkGroundL = 1;
    private const int SndRunGroundL = 3;
    private const int SndWalkStoneL = 5;
    private const int SndWalkLawnL = 9;
    private const int SndWalkRoughL = 13;
    private const int SndWalkWoodL = 17;
    private const int SndWalkCaveL = 21;
    private const int SndWalkRoomL = 25;
    private const int SndWalkWaterL = 29;
    private const int SndYedoMan = 130;
    private const int SndYedoWoman = 131;
    private const int SndLongHit = 132;
    private const int SndWideHit = 133;
    private const int SndFireHit = 137;
    private const int SndManStruck = 138;
    private const int SndWomanStruck = 139;
    private const int SndCrsHit = 140;
    private const int SndTwinHit = 141;
    private const int SndManDie = 144;
    private const int SndWomanDie = 145;
    private const int MaxMagicLv = 3;
    private const int WwjAttackStartSound = 10510;
    private const int WwjAttackFrameSound = 122;
    private const int WwjAttackFrame2Sound = 10512;
    private const int WsjAttackSound = 123;
    private const int WtjAttackSound = 124;
    public const string GhostShipLightingHitSoundFile = "Wav\\xsws_pbec.wav";

    public static int ResolveMonsterSoundBaseId(int appearance)
    {
        int soundAppearance = appearance switch
        {
            >= 700 and <= 702 => 37,
            703 or 705 or 707 => 170,
            704 or 706 or 708 => 171,
            _ => appearance
        };

        long baseId = 200L + (long)soundAppearance * 10L;
        if (baseId <= 0)
            return 200;
        if (baseId > int.MaxValue)
            return int.MaxValue;
        return (int)baseId;
    }

    public static int ResolveAppearSoundId(int race, int appearance)
    {
        if (!IsGenericMonsterSoundRace(race))
            return -1;

        return ResolveMonsterSoundBaseId(appearance);
    }

    public static bool IsGenericMonsterSoundRace(int race) =>
        race != 0 && race != Grobal2.RCC_MERCHANT && race != 50;

    public static bool IsSnowMonsterLightingDie2Appearance(int appearance) =>
        appearance is 250 or 251 or 255 or 256;

    public static bool IsGhostShipSpecialAppearance(int race, int appearance) =>
        race == 123 && appearance is 354 or 815;

    public static bool IsBanyaGuardSpecialSoundRace(int race) =>
        race is 70 or 71 or 72 or 78 or 101 or 111 or 113 or 114 or 115 or 117 or 118 or 119;

    public static bool IsDragonStatueSoundRace(int race) =>
        race is 84 or 87;

    public static bool IsFireDragonSoundRace(int race) =>
        race is 83 or 120;

    public static bool IsDragonSoundRace(int race) =>
        race == 122;

    public static bool IsRedThunderZumaSoundRace(int race) =>
        race == 104;

    public static bool IsFrostTigerFrameSoundCandidate(int race, ushort action) =>
        race == 103 && action == Grobal2.SM_LIGHTING;

    public static bool IsSkeletonOmaRandomMoveSoundCandidate(int race, ushort action) =>
        (race is 118 or 119) && (action is Grobal2.SM_WALK or Grobal2.SM_BACKSTEP);

    public static bool ShouldPlaySkeletonOmaRandomMoveSound(int randomRoll) =>
        randomRoll >= 0 && randomRoll % 3 == 1;

    public static bool IsBanyaGuardFrameSoundCandidate(int race, ushort action) =>
        (action == Grobal2.SM_LIGHTING && race is 70 or 71 or 72 or 78 or 101 or 111 or 113 or 114 or 117) ||
        (action == Grobal2.SM_LIGHTING_1 && race == 114);

    public static bool IsFireDragonFrameSoundCandidate(int race, ushort action) =>
        (race == 83 && action == Grobal2.SM_HIT) ||
        (race == 83 && action is (Grobal2.SM_81 or Grobal2.SM_82 or Grobal2.SM_83)) ||
        (race == 120 && action is (Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1 or Grobal2.SM_LIGHTING_2 or Grobal2.SM_LIGHTING_3));

    public static LegacyActorSoundCueSet ResolveDeathSoundCues(ushort action, int race, int appearance, int sex)
    {
        if (action != Grobal2.SM_NOWDEATH)
            return LegacyActorSoundCueSet.Empty;

        if (IsGenericMonsterSoundRace(race))
            return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(ResolveMonsterSoundBaseId(appearance) + 5));

        if (race == 0)
            return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id((sex & 1) == 1 ? SndWomanDie : SndManDie));

        return LegacyActorSoundCueSet.Empty;
    }

    public static LegacyActorSoundCueSet ResolveMonsterActionStartSoundCues(
        ushort action,
        int race,
        int appearance,
        int normalSoundRandomRoll = -1)
    {
        if (IsSkeletonOmaRandomMoveSoundCandidate(race, action) &&
            ShouldPlaySkeletonOmaRandomMoveSound(normalSoundRandomRoll))
        {
            return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(race == 118 ? 3451 : 3461));
        }

        if (IsBanyaGuardSpecialSoundRace(race))
        {
            int attackSoundId = ResolveMonsterSoundBaseId(appearance) + 2;

            if (action == Grobal2.SM_LIGHTING_1 && race == 117)
                return LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(1900), LegacyActorSoundCue.Id(attackSoundId));

            if (race == 118 && (action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1))
                return LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(3452), LegacyActorSoundCue.Id(attackSoundId));

            if (race == 119 && (action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1))
                return LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(3462), LegacyActorSoundCue.Id(attackSoundId));

            if (action == Grobal2.SM_LIGHTING_2 && race == 115)
                return LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(3428), LegacyActorSoundCue.Id(attackSoundId));
        }

        if (!IsGenericMonsterSoundRace(race))
            return LegacyActorSoundCueSet.Empty;

        int baseSoundId = ResolveMonsterSoundBaseId(appearance);
        return action switch
        {
            Grobal2.SM_LIGHTING when IsSnowMonsterLightingDie2Appearance(appearance) =>
                LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(baseSoundId + 6)),
            Grobal2.SM_THROW or
            Grobal2.SM_HIT or
            Grobal2.SM_FLYAXE or
            Grobal2.SM_LIGHTING or
            Grobal2.SM_LIGHTING_1 or
            Grobal2.SM_LIGHTING_2 or
            Grobal2.SM_LIGHTING_3 or
            Grobal2.SM_DIGDOWN => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(baseSoundId + 2)),
            _ => LegacyActorSoundCueSet.Empty
        };
    }

    public static LegacyActorSoundCueSet ResolveMonsterFrameSoundCues(
        ushort action,
        int race,
        int appearance,
        int frame,
        int normalSoundRandomRoll,
        int magicSerial = 0)
    {
        if (!IsGenericMonsterSoundRace(race))
            return LegacyActorSoundCueSet.Empty;

        int baseSoundId = ResolveMonsterSoundBaseId(appearance);

        if (IsFireDragonSoundRace(race))
        {
            if (frame == 0 && IsFireDragonFrameSoundCandidate(race, action))
                return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8201));

            if (race == 83 && action == Grobal2.SM_HIT)
                return frame > 0 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8202)) : LegacyActorSoundCueSet.Empty;

            if (race == 120 && frame == 1)
            {
                return action switch
                {
                    Grobal2.SM_LIGHTING => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3476)),
                    Grobal2.SM_LIGHTING_1 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3477)),
                    Grobal2.SM_LIGHTING_2 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3478)),
                    _ => LegacyActorSoundCueSet.Empty
                };
            }

            if (race == 83 && action is (Grobal2.SM_81 or Grobal2.SM_82 or Grobal2.SM_83))
                return frame == 4 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8203)) : LegacyActorSoundCueSet.Empty;
        }

        if (race == 122)
        {
            if (frame == 0 && (action is Grobal2.SM_HIT or Grobal2.SM_LIGHTING))
                return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8201));

            if (action == Grobal2.SM_HIT)
                return frame == 4 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8203)) : LegacyActorSoundCueSet.Empty;

            if (action == Grobal2.SM_LIGHTING)
                return frame > 0 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8202)) : LegacyActorSoundCueSet.Empty;
        }

        if (IsFrostTigerFrameSoundCandidate(race, action))
        {
            if (frame == 0 && magicSerial > 0)
                return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(10000 + (magicSerial * 10) + 1));

            return LegacyActorSoundCueSet.Empty;
        }

        if (IsBanyaGuardSpecialSoundRace(race))
        {
            if (action == Grobal2.SM_LIGHTING && race == 117 && frame == 1)
                return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3462));

            if (action == Grobal2.SM_LIGHTING && frame == 4)
            {
                if (race == 101 && magicSerial > 0)
                    return LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(10000 + (magicSerial * 10) + 1));

                return race switch
                {
                    70 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(10112)),
                    71 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(10012)),
                    72 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(2276)),
                    78 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(2396)),
                    111 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(2276)),
                    113 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3406)),
                    114 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3416)),
                    _ => LegacyActorSoundCueSet.Empty
                };
            }

            if (action == Grobal2.SM_LIGHTING_1 && frame == 4)
                return race switch
                {
                    114 => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(3417)),
                    _ => LegacyActorSoundCueSet.Empty
                };
        }

        if (IsRedThunderZumaSoundRace(race))
        {
            if (action == Grobal2.SM_LIGHTING)
                return frame == 2 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8301)) : LegacyActorSoundCueSet.Empty;
        }

        if (IsDragonStatueSoundRace(race))
        {
            if (action == Grobal2.SM_LIGHTING)
                return frame == 4 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(8222)) : LegacyActorSoundCueSet.Empty;
        }

        if (IsGhostShipSpecialAppearance(race, appearance))
        {
            if (action == Grobal2.SM_HIT)
            {
                return frame == 2
                    ? LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(baseSoundId + 3), LegacyActorSoundCue.Id(SndWideHit))
                    : LegacyActorSoundCueSet.Empty;
            }

            if (action == Grobal2.SM_LIGHTING && frame == 4)
                return LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(baseSoundId + 3), LegacyActorSoundCue.File(GhostShipLightingHitSoundFile));
        }

        if (action == Grobal2.SM_HIT)
            return frame == 3 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(baseSoundId + 3)) : LegacyActorSoundCueSet.Empty;

        if (action == Grobal2.SM_POWERHIT)
            return frame == 2
                ? LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(baseSoundId + 3), LegacyActorSoundCue.Id(SndYedoMan))
                : LegacyActorSoundCueSet.Empty;

        if (action == Grobal2.SM_NOWDEATH && appearance == 80)
            return frame == 2 ? LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(baseSoundId + 6)) : LegacyActorSoundCueSet.Empty;

        return LegacyActorSoundCueSet.Empty;
    }

    public static bool TryResolveMonsterAttackEffectRepeatSoundCount(
        ushort action,
        int race,
        int appearance,
        int frame,
        int randomRoll,
        out int soundId,
        out int repeatCount)
    {
        soundId = 8301;
        repeatCount = 0;

        if (!LegacyMonsterAttackEffectRules.TryResolveBurst(
                action,
                race,
                frame,
                randomRoll,
                out LegacyMonsterAttackEffectBurstDecision decision))
        {
            return false;
        }

        soundId = decision.SoundId;
        repeatCount = decision.RepeatCount;
        return true;
    }

    public static bool IsMonsterAttackEffectRepeatSoundCandidate(ushort action, int race, int frame) =>
        LegacyMonsterAttackEffectRules.IsCandidate(action, race, frame);

    public static bool IsFootstepAction(ushort action) =>
        action is Grobal2.SM_WALK or
            Grobal2.SM_BACKSTEP or
            Grobal2.SM_RUN or
            Grobal2.SM_HORSERUN or
            Grobal2.SM_RUSH or
            Grobal2.SM_RUSHKUNG;

    public static int AlignFootstepMapCoordinate(int coordinate) => coordinate / 2 * 2;

    public static int ResolveFootstepBaseSoundId(
        ushort action,
        int backgroundImageIndex,
        int area,
        int midImageIndex,
        int frontImageIndex)
    {
        if (!IsFootstepAction(action))
            return -1;

        int soundId = ResolveWalkFootstepBaseSoundId(backgroundImageIndex, area, midImageIndex, frontImageIndex);
        return action is Grobal2.SM_RUN or Grobal2.SM_HORSERUN ? soundId + 2 : soundId;
    }

    public static int ResolveWalkFootstepBaseSoundId(
        int backgroundImageIndex,
        int area,
        int midImageIndex,
        int frontImageIndex)
    {
        int background = (area * 10000) + backgroundImageIndex - 1;
        int soundId = background switch
        {
            >= 330 and <= 349 or
            >= 450 and <= 454 or
            >= 550 and <= 554 or
            >= 750 and <= 754 or
            >= 950 and <= 954 or
            >= 1250 and <= 1254 or
            >= 1400 and <= 1424 or
            >= 1455 and <= 1474 or
            >= 1500 and <= 1524 or
            >= 1550 and <= 1574 => SndWalkLawnL,

            >= 250 and <= 254 or
            >= 1005 and <= 1009 or
            >= 1050 and <= 1054 or
            >= 1060 and <= 1064 or
            >= 1450 and <= 1454 or
            >= 1650 and <= 1654 => SndWalkRoughL,

            >= 605 and <= 609 or
            >= 650 and <= 654 or
            >= 660 and <= 664 or
            >= 2000 and <= 2049 or
            >= 3025 and <= 3049 or
            >= 2400 and <= 2424 or
            >= 4625 and <= 4649 or
            >= 4675 and <= 4678 => SndWalkStoneL,

            >= 1825 and <= 1924 or
            >= 2150 and <= 2174 or
            >= 3075 and <= 3099 or
            >= 3325 and <= 3349 or
            >= 3375 and <= 3399 => SndWalkCaveL,

            3230 or 3231 or 3246 or 3277 => SndWalkWoodL,
            >= 3780 and <= 3799 => SndWalkWoodL,
            >= 3825 and <= 4434 => (background - 3825) % 25 == 0 ? SndWalkWoodL : SndWalkGroundL,

            >= 2075 and <= 2099 or
            >= 2125 and <= 2149 => SndWalkRoomL,

            >= 1800 and <= 1824 => SndWalkWaterL,
            _ => SndWalkGroundL
        };

        if (background is >= 825 and <= 1349 && ((background - 825) / 25) % 2 == 0)
            soundId = SndWalkStoneL;

        if (background is >= 1375 and <= 1799 && ((background - 1375) / 25) % 2 == 0)
            soundId = SndWalkCaveL;

        if (background is 1385 or 1386 or 1391 or 1392)
            soundId = SndWalkWoodL;

        int middle = midImageIndex - 1;
        soundId = middle switch
        {
            >= 0 and <= 115 => SndWalkGroundL,
            >= 120 and <= 124 => SndWalkLawnL,
            _ => soundId
        };

        int front = frontImageIndex - 1;
        return front switch
        {
            >= 221 and <= 289 or
            >= 583 and <= 658 or
            >= 1183 and <= 1206 or
            >= 7163 and <= 7295 or
            >= 7404 and <= 7414 => SndWalkStoneL,

            >= 3125 and <= 3267 or
            >= 3757 and <= 3948 or
            >= 6030 and <= 6999 => SndWalkWoodL,

            >= 3316 and <= 3589 => SndWalkRoomL,
            _ => soundId
        };
    }

    public static int ResolveHumanWeaponHitSoundId(int weapon)
    {
        int weaponType = weapon / 2;
        return weaponType switch
        {
            6 or 20 => SndHitShort,
            1 or 27 or 28 or 33 => SndHitWooden,
            2 or 13 or 9 or 5 or 14 or 22 or 25 or 30 or 35 or 36 or 37 => SndHitSword,
            4 or 17 or 10 or 15 or 16 or 23 or 26 or 29 or 31 or 34 => SndHitDo,
            3 or 7 or 11 => SndHitAxe,
            24 => SndHitClub,
            8 or 12 or 18 or 21 or 32 => SndHitLong,
            _ => SndHitFist
        };
    }

    public static LegacyActorSoundCueSet ResolveHumanCombatActionStartSoundCues(ushort action)
    {
        return action switch
        {
            Grobal2.SM_WWJATTACK => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(WwjAttackStartSound)),
            Grobal2.SM_WSJATTACK => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(WsjAttackSound)),
            Grobal2.SM_WTJATTACK => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(WtjAttackSound)),
            _ => LegacyActorSoundCueSet.Empty
        };
    }

    public static bool TryResolveHumanCombatRunActSoundFrame(
        ushort action,
        long elapsedMs,
        out int frame,
        out bool smiteLongHitPhase2)
    {
        frame = -1;
        smiteLongHitPhase2 = false;

        if (!IsHumanCombatFrameSoundCandidate(action))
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

    public static LegacyActorSoundCueSet ResolveHumanCombatFrameSoundCues(
        ushort action,
        int weapon,
        int sex,
        int magicFireLevel,
        int frame,
        bool smiteLongHitPhase2)
    {
        if (frame < 0)
            return LegacyActorSoundCueSet.Empty;

        if (action == Grobal2.SM_WWJATTACK)
        {
            if (frame > 5)
                return LegacyActorSoundCueSet.Empty;

            return frame == 2
                ? LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(WwjAttackFrameSound), LegacyActorSoundCue.Id(WwjAttackFrame2Sound))
                : LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(WwjAttackFrameSound));
        }

        if (action == Grobal2.SM_SMITELONGHIT && smiteLongHitPhase2)
            return LegacyActorSoundCueSet.Empty;

        int triggerFrame = action switch
        {
            Grobal2.SM_TWNHIT or Grobal2.SM_RUSHEX => 1,
            _ => 2
        };

        return frame == triggerFrame
            ? ResolveHumanCombatActionSoundCues(action, weapon, sex, magicFireLevel)
            : LegacyActorSoundCueSet.Empty;
    }

    public static bool IsHumanCombatFrameSoundCandidate(ushort action) =>
        action is Grobal2.SM_THROW or
            Grobal2.SM_HIT or
            Grobal2.SM_HEAVYHIT or
            Grobal2.SM_BIGHIT or
            Grobal2.SM_FLYAXE or
            Grobal2.SM_LIGHTING or
            Grobal2.SM_LIGHTING_1 or
            Grobal2.SM_LIGHTING_2 or
            Grobal2.SM_LIGHTING_3 or
            Grobal2.SM_DIGDOWN or
            Grobal2.SM_POWERHIT or
            Grobal2.SM_LONGHIT or
            Grobal2.SM_HERO_LONGHIT or
            Grobal2.SM_HERO_LONGHIT2 or
            Grobal2.SM_SQUHIT or
            Grobal2.SM_CRSHIT or
            Grobal2.SM_WIDEHIT or
            Grobal2.SM_FIREHIT or
            Grobal2.SM_PURSUEHIT or
            Grobal2.SM_SMITEHIT or
            Grobal2.SM_SMITELONGHIT or
            Grobal2.SM_SMITELONGHIT2 or
            Grobal2.SM_SMITELONGHIT3 or
            Grobal2.SM_SMITEWIDEHIT or
            Grobal2.SM_SMITEWIDEHIT2 or
            Grobal2.SM_TWNHIT or
            Grobal2.SM_RUSHEX or
            Grobal2.SM_WWJATTACK or
            Grobal2.SM_WSJATTACK or
            Grobal2.SM_WTJATTACK;

    public static LegacyActorSoundCueSet ResolveHumanCombatActionSoundCues(ushort action, int weapon, int sex, int magicFireLevel)
    {
        int weaponSoundId = ResolveHumanWeaponHitSoundId(weapon);
        int yedoSoundId = sex == 0 ? SndYedoMan : SndYedoWoman;
        string smiteLongFile = sex == 0 ? "Wav\\cboZs3_start_m.wav" : "Wav\\cboZs3_start_w.wav";

        return action switch
        {
            Grobal2.SM_HIT or Grobal2.SM_HEAVYHIT or Grobal2.SM_BIGHIT or
            Grobal2.SM_FLYAXE or Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1 or Grobal2.SM_LIGHTING_2 or Grobal2.SM_LIGHTING_3 or
            Grobal2.SM_DIGDOWN => LegacyActorSoundCueSet.One(LegacyActorSoundCue.Id(weaponSoundId)),

            Grobal2.SM_POWERHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(yedoSoundId)),
            Grobal2.SM_LONGHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(SndLongHit)),
            Grobal2.SM_HERO_LONGHIT or Grobal2.SM_HERO_LONGHIT2 => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.File("Wav\\longsword-hit.wav")),
            Grobal2.SM_SQUHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.File("Wav\\squarehit.wav")),
            Grobal2.SM_CRSHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(SndCrsHit)),
            Grobal2.SM_TWNHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(SndTwinHit)),
            Grobal2.SM_WIDEHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(SndWideHit)),
            Grobal2.SM_FIREHIT => LegacyActorSoundCueSet.Two(
                LegacyActorSoundCue.Id(weaponSoundId),
                magicFireLevel > MaxMagicLv ? LegacyActorSoundCue.File("Wav\\M34-1.wav") : LegacyActorSoundCue.Id(SndFireHit)),
            Grobal2.SM_PURSUEHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.Id(180 + sex)),
            Grobal2.SM_SMITEHIT => LegacyActorSoundCueSet.Two(
                LegacyActorSoundCue.Id(weaponSoundId),
                LegacyActorSoundCue.File(sex == 0 ? "Wav\\cboZs1_start_m.wav" : "Wav\\cboZs1_start_w.wav")),
            Grobal2.SM_SMITELONGHIT or Grobal2.SM_SMITELONGHIT2 or Grobal2.SM_SMITELONGHIT3 or Grobal2.SM_SMITEWIDEHIT2 =>
                LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.File(smiteLongFile)),
            Grobal2.SM_SMITEWIDEHIT => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(weaponSoundId), LegacyActorSoundCue.File("Wav\\cboZs4_start.wav")),
            Grobal2.SM_RUSHEX => LegacyActorSoundCueSet.One(LegacyActorSoundCue.File("Wav\\cboZs2_start.wav")),
            Grobal2.SM_WWJATTACK => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(WwjAttackFrameSound), LegacyActorSoundCue.Id(WwjAttackFrame2Sound)),
            Grobal2.SM_WSJATTACK => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(WsjAttackSound), LegacyActorSoundCue.Id(WsjAttackSound)),
            Grobal2.SM_WTJATTACK => LegacyActorSoundCueSet.Two(LegacyActorSoundCue.Id(WtjAttackSound), LegacyActorSoundCue.Id(WtjAttackSound)),

            _ => LegacyActorSoundCueSet.Empty
        };
    }

    private static int ClampFrame(long elapsedMs, int frames, int frameTimeMs)
    {
        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame < 0)
            return 0;
        return frame >= frames ? frames - 1 : frame;
    }

    public static LegacyActorSoundCueSet ResolveHumanStruckSoundCues(
        int defenderDress,
        int defenderSex,
        int hiterRace,
        int hiterWeapon,
        int magicStruckSound)
    {
        int screamSoundId = defenderSex == 0 ? SndManStruck : SndWomanStruck;
        if (magicStruckSound >= 1 || hiterRace != 0)
        {
            int fallbackWeaponSoundId = hiterRace == 0 ? ResolveHumanStruckWeaponSoundId(hiterWeapon) : -1;
            return new LegacyActorSoundCueSet(
                fallbackWeaponSoundId >= 0 ? LegacyActorSoundCue.Id(fallbackWeaponSoundId) : LegacyActorSoundCue.Empty,
                LegacyActorSoundCue.Id(SndStruckBodyLongstick),
                LegacyActorSoundCue.Id(screamSoundId));
        }

        int struckWeaponSoundId = ResolveHumanStruckWeaponSoundId(hiterWeapon);
        int bodyOrArmorSoundId = ResolveHumanBodyOrArmorStruckSoundId(defenderDress, hiterWeapon);

        return new LegacyActorSoundCueSet(
            struckWeaponSoundId >= 0 ? LegacyActorSoundCue.Id(struckWeaponSoundId) : LegacyActorSoundCue.Empty,
            bodyOrArmorSoundId >= 0 ? LegacyActorSoundCue.Id(bodyOrArmorSoundId) : LegacyActorSoundCue.Empty,
            LegacyActorSoundCue.Id(screamSoundId));
    }

    public static LegacyActorSoundCueSet ResolveMonsterStruckSoundCues(
        int monsterAppearance,
        int hiterRace,
        int hiterWeapon,
        int magicStruckSound)
    {
        int screamSoundId = ResolveMonsterSoundBaseId(monsterAppearance) + 4;
        if (magicStruckSound >= 1)
        {
            int fallbackWeaponSoundId = hiterRace == 0 ? ResolveHumanStruckWeaponSoundId(hiterWeapon) : -1;
            return new LegacyActorSoundCueSet(
                fallbackWeaponSoundId >= 0 ? LegacyActorSoundCue.Id(fallbackWeaponSoundId) : LegacyActorSoundCue.Empty,
                LegacyActorSoundCue.Id(SndStruckBodyLongstick),
                LegacyActorSoundCue.Id(screamSoundId));
        }

        int struckWeaponSoundId = ResolveHumanStruckWeaponSoundId(hiterWeapon);
        int bodySoundId = hiterRace >= 0 ? ResolveMonsterBodyStruckSoundId(hiterWeapon) : SndStruckBodyLongstick;

        return new LegacyActorSoundCueSet(
            hiterRace == 0 && struckWeaponSoundId >= 0 ? LegacyActorSoundCue.Id(struckWeaponSoundId) : LegacyActorSoundCue.Empty,
            LegacyActorSoundCue.Id(bodySoundId),
            LegacyActorSoundCue.Id(screamSoundId));
    }

    public static LegacyActorSoundCueSet ResolveMerchantStruckSoundCues(
        int hiterRace,
        int hiterWeapon,
        int magicStruckSound)
    {
        int struckWeaponSoundId = hiterRace == 0 ? ResolveHumanStruckWeaponSoundId(hiterWeapon) : -1;
        int bodySoundId = magicStruckSound < 1 && hiterRace >= 0
            ? ResolveMonsterBodyStruckSoundId(hiterWeapon)
            : SndStruckBodyLongstick;

        return LegacyActorSoundCueSet.Two(
            struckWeaponSoundId >= 0 ? LegacyActorSoundCue.Id(struckWeaponSoundId) : LegacyActorSoundCue.Empty,
            LegacyActorSoundCue.Id(bodySoundId));
    }

    public static int ResolveHumanStruckWeaponSoundId(int hiterWeapon)
    {
        int attackWeapon = hiterWeapon / 2;
        return (attackWeapon / 2) switch
        {
            6 or 20 => SndStruckShort,
            1 => SndStruckWooden,
            2 or 13 or 9 or 5 or 14 or 22 => SndStruckSword,
            4 or 17 or 10 or 15 or 16 or 23 => SndStruckDo,
            3 or 7 or 11 => SndStruckAxe,
            24 => SndStruckClub,
            8 or 12 or 18 or 21 => SndStruckWooden,
            _ => -1
        };
    }

    public static int ResolveHumanBodyOrArmorStruckSoundId(int defenderDress, int hiterWeapon)
    {
        int attackWeapon = hiterWeapon / 2;
        bool armor = defenderDress / 2 == 3;

        return attackWeapon switch
        {
            6 or 1 or 2 or 4 or 5 or 9 or 10 or 13 or 14 or 15 or 16 or 17 =>
                armor ? SndStruckArmorSword : SndStruckBodySword,
            3 or 7 or 11 => armor ? SndStruckArmorAxe : SndStruckBodyAxe,
            8 or 12 or 18 => armor ? SndStruckArmorLongstick : SndStruckBodyLongstick,
            _ => armor ? SndStruckArmorFist : SndStruckBodyFist
        };
    }

    public static int ResolveMonsterBodyStruckSoundId(int hiterWeapon)
    {
        int attackWeapon = hiterWeapon / 2;
        return attackWeapon switch
        {
            6 or 1 or 2 or 4 or 5 or 9 or 10 or 13 or 14 or 15 or 16 or 17 => SndStruckBodySword,
            3 or 11 => SndStruckBodyAxe,
            8 or 12 or 18 => SndStruckBodyLongstick,
            _ => SndStruckBodyFist
        };
    }
}

public readonly record struct LegacyActorSoundCue(int SoundId, string? FileName)
{
    public bool IsEmpty => SoundId < 0 && string.IsNullOrEmpty(FileName);
    public bool IsFile => !string.IsNullOrEmpty(FileName);

    public static LegacyActorSoundCue Empty { get; } = new(-1, null);

    public static LegacyActorSoundCue Id(int soundId) => new(soundId, null);

    public static LegacyActorSoundCue File(string fileName) => new(-1, fileName);
}

public readonly record struct LegacyActorSoundCueSet(LegacyActorSoundCue First, LegacyActorSoundCue Second, LegacyActorSoundCue Third)
{
    public bool IsEmpty => First.IsEmpty && Second.IsEmpty && Third.IsEmpty;

    public static LegacyActorSoundCueSet Empty { get; } = new(LegacyActorSoundCue.Empty, LegacyActorSoundCue.Empty, LegacyActorSoundCue.Empty);

    public static LegacyActorSoundCueSet One(LegacyActorSoundCue first) => new(first, LegacyActorSoundCue.Empty, LegacyActorSoundCue.Empty);

    public static LegacyActorSoundCueSet Two(LegacyActorSoundCue first, LegacyActorSoundCue second) => new(first, second, LegacyActorSoundCue.Empty);
}
