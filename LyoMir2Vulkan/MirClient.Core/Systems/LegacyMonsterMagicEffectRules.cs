using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMonsterMagicEffectDecision(
    bool ShouldCreateEffect,
    byte EffectNumber,
    byte EffectType,
    int ServerMagicId,
    bool Recusion,
    int AniTime,
    int MagicLevel,
    int MagicExplosionSoundId)
{
    public static LegacyMonsterMagicEffectDecision None { get; } = new(
        false,
        0,
        0,
        0,
        false,
        0,
        0,
        -1);
}

public readonly record struct LegacyMonsterMapMagicEffectDecision(
    bool ShouldCreateEffect,
    byte EffectNumber,
    byte EffectType,
    int ServerMagicId,
    bool Recusion,
    int AniTime,
    int MagicLevel,
    int VariantIndex,
    bool UseSourceCell,
    int SpawnSoundId)
{
    public static LegacyMonsterMapMagicEffectDecision None { get; } = new(
        false,
        0,
        0,
        0,
        false,
        0,
        0,
        0,
        false,
        -1);
}

public readonly record struct LegacyFireDragonSoulLightningEffect(
    byte EffectNumber,
    byte EffectType,
    int ServerMagicId,
    bool Recusion,
    int AniTime,
    int TargetX,
    int TargetY);

public static class LegacyMonsterMagicEffectRules
{
    public const int BanyaGuardMagicRace = 101;
    public const byte BanyaGuardMagicEffectNumber = 1;
    public const byte BanyaGuardMagicEffectType = (byte)MagicType.Fly;
    public const int BanyaGuardMagicServerMagicId = 1;
    public const int BanyaGuardMagicAniTime = 20;
    public const int BanyaGuardMagicTriggerFrame = 4;

    public const int FrostTigerRace = 103;
    public const byte FrostTigerEffectNumber = 39;
    public const byte FrostTigerEffectType = (byte)MagicType.Fly;
    public const int FrostTigerServerMagicId = 1;
    public const int FrostTigerAniTime = 30;
    public const int FrostTigerTriggerFrame = 0;

    public const int BanyaGuardSideStoneRace = 117;
    public const byte BanyaGuardSideStoneEffectNumber = 111;
    public const byte BanyaGuardSideStoneEffectType = (byte)MagicType.GroundEffect;
    public const int BanyaGuardSideStoneServerMagicId = 111;
    public const int BanyaGuardSideStoneAniTime = 30;
    public const int BanyaGuardSideStoneTriggerFrame = 1;

    public const int BanyaGuardFoxMagicRace = 114;
    public const byte BanyaGuardFoxThunderEffectNumber = 100;
    public const byte BanyaGuardFoxFireEffectNumber = 101;
    public const byte BanyaGuardFoxThunderEffectType = (byte)MagicType.Thunder;
    public const int BanyaGuardFoxAniTime = 30;
    public const int BanyaGuardFoxTriggerFrame = 4;

    public const int BanyaGuardFoxBujaukRace = 115;
    public const byte BanyaGuardFoxFire2EffectNumber = 102;
    public const byte BanyaGuardFoxCurseEffectNumber = 103;
    public const byte BanyaGuardFoxBujaukEffectType = (byte)MagicType.ExploBujauk;
    public const int BanyaGuardFoxBujaukServerMagicId = 255;
    public const int BanyaGuardFoxBujaukAniTime = 30;
    public const int BanyaGuardFoxBujaukTriggerFrame = 4;
    public const int BanyaGuardFoxFire2ExplosionSoundId = 3426;
    public const int BanyaGuardFoxCurseExplosionSoundId = 3427;

    public const int RedThunderZumaRace = 104;
    public const byte RedThunderZumaEffectNumber = (byte)MapMagicEffectAtlas.RedThunderEffectNumber;
    public const byte RedThunderZumaEffectType = (byte)MagicType.RedThunder;
    public const int RedThunderZumaServerMagicId = 80;
    public const int RedThunderZumaAniTime = 30;
    public const int RedThunderZumaTriggerFrame = 2;
    public const int RedThunderZumaVariantCount = MapMagicEffectAtlas.RedThunderVariantCount;
    public const byte DragonStatueEffectNumber = 90;
    public const byte DragonStatueEffectType = (byte)MagicType.Explosion;
    public const int DragonStatueServerMagicId = 90;
    public const int DragonStatueAniTime = 30;
    public const int DragonStatueTriggerFrame = 4;
    public const int DragonStatueSpawnSoundId = 8208;

    public const int FireDragonSoulRace = 120;
    public const byte FireDragonSoulGroundEffectNumber = 104;
    public const byte FireDragonSoulGroundEffectType = (byte)MagicType.GroundEffect;
    public const byte FireDragonSoulThunderAtt2EffectNumber = 105;
    public const byte FireDragonSoulThunderEffectType = (byte)MagicType.Thunder;
    public const int FireDragonSoulAniTime = 30;
    public const int FireDragonSoulTriggerFrame = 1;
    public const int FireDragonSoulLightningTimerInitialIntervalMs = 10;
    public const int FireDragonSoulLightningTimerIntervalStepMs = 100;
    public const int FireDragonSoulLightningTimerLastTag = 7;
    public const int FireDragonSoulLightningRandomXExclusive = 7;
    public const int FireDragonSoulLightningRandomYExclusive = 5;

    public static bool IsBanyaGuardNewMagicCandidate(int race, ushort action) =>
        race == BanyaGuardMagicRace && action == Grobal2.SM_LIGHTING;

    public static bool IsFrostTigerNewMagicCandidate(int race, ushort action) =>
        race == FrostTigerRace && action == Grobal2.SM_LIGHTING;

    public static bool IsBanyaGuardSideStoneNewMagicCandidate(int race, ushort action) =>
        race == BanyaGuardSideStoneRace && action == Grobal2.SM_LIGHTING;

    public static bool IsBanyaGuardFoxNewMagicCandidate(int race, ushort action) =>
        race == BanyaGuardFoxMagicRace && action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1;

    public static bool IsBanyaGuardFoxBujaukNewMagicCandidate(int race, ushort action) =>
        race == BanyaGuardFoxBujaukRace && action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1;

    public static bool IsRedThunderZumaNewMagicCandidate(int race, ushort action) =>
        race == RedThunderZumaRace && action == Grobal2.SM_LIGHTING;

    public static bool IsDragonStatueNewMagicCandidate(int race, ushort action) =>
        race is 84 or 87 && action == Grobal2.SM_LIGHTING;

    public static bool IsFireDragonSoulNewMagicCandidate(int race, ushort action) =>
        race == FireDragonSoulRace &&
        action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1 or Grobal2.SM_LIGHTING_2;

    public static bool IsTargetBodyAction(ushort action) =>
        action is Grobal2.SM_LIGHTING or Grobal2.SM_LIGHTING_1 or Grobal2.SM_LIGHTING_2 or Grobal2.SM_LIGHTING_3;

    public static bool IsFrameNewMagicCandidate(int race, ushort action) =>
        IsBanyaGuardNewMagicCandidate(race, action) ||
        IsBanyaGuardSideStoneNewMagicCandidate(race, action) ||
        IsBanyaGuardFoxNewMagicCandidate(race, action) ||
        IsBanyaGuardFoxBujaukNewMagicCandidate(race, action) ||
        IsFrostTigerNewMagicCandidate(race, action) ||
        IsRedThunderZumaNewMagicCandidate(race, action) ||
        IsDragonStatueNewMagicCandidate(race, action) ||
        IsFireDragonSoulNewMagicCandidate(race, action);

    public static bool ShouldSpawnFrameMagicAsMapEffect(LegacyMonsterMagicEffectDecision decision) =>
        decision.ShouldCreateEffect &&
        !MagicEffTimeline.Get(decision.EffectType).HasFlight;

    public static LegacyMonsterMagicEffectDecision ResolveFrameMagicEffect(
        ushort action,
        int race,
        int frame,
        int magicSerial)
    {
        if (race == FireDragonSoulRace && action == Grobal2.SM_LIGHTING && frame == FireDragonSoulTriggerFrame)
        {
            return new LegacyMonsterMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: FireDragonSoulGroundEffectNumber,
                EffectType: FireDragonSoulGroundEffectType,
                ServerMagicId: FireDragonSoulGroundEffectNumber,
                Recusion: false,
                AniTime: FireDragonSoulAniTime,
                MagicLevel: 0,
                MagicExplosionSoundId: -1);
        }

        if (IsBanyaGuardSideStoneNewMagicCandidate(race, action) && frame == BanyaGuardSideStoneTriggerFrame)
        {
            return new LegacyMonsterMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: BanyaGuardSideStoneEffectNumber,
                EffectType: BanyaGuardSideStoneEffectType,
                ServerMagicId: BanyaGuardSideStoneServerMagicId,
                Recusion: false,
                AniTime: BanyaGuardSideStoneAniTime,
                MagicLevel: 0,
                MagicExplosionSoundId: -1);
        }

        if (IsBanyaGuardFoxBujaukNewMagicCandidate(race, action) && frame == BanyaGuardFoxBujaukTriggerFrame)
        {
            bool isFire2 = action == Grobal2.SM_LIGHTING;
            return new LegacyMonsterMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: isFire2 ? BanyaGuardFoxFire2EffectNumber : BanyaGuardFoxCurseEffectNumber,
                EffectType: BanyaGuardFoxBujaukEffectType,
                ServerMagicId: BanyaGuardFoxBujaukServerMagicId,
                Recusion: false,
                AniTime: BanyaGuardFoxBujaukAniTime,
                MagicLevel: 0,
                MagicExplosionSoundId: isFire2 ? BanyaGuardFoxFire2ExplosionSoundId : BanyaGuardFoxCurseExplosionSoundId);
        }

        if (magicSerial <= 0)
            return LegacyMonsterMagicEffectDecision.None;

        int magicExplosionSoundId = 10000 + (magicSerial * 10) + 2;

        if (IsBanyaGuardNewMagicCandidate(race, action) && frame == BanyaGuardMagicTriggerFrame)
        {
            return new LegacyMonsterMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: BanyaGuardMagicEffectNumber,
                EffectType: BanyaGuardMagicEffectType,
                ServerMagicId: BanyaGuardMagicServerMagicId,
                Recusion: true,
                AniTime: BanyaGuardMagicAniTime,
                MagicLevel: 0,
                MagicExplosionSoundId: magicExplosionSoundId);
        }

        if (IsFrostTigerNewMagicCandidate(race, action) && frame == FrostTigerTriggerFrame)
        {
            return new LegacyMonsterMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: FrostTigerEffectNumber,
                EffectType: FrostTigerEffectType,
                ServerMagicId: FrostTigerServerMagicId,
                Recusion: false,
                AniTime: FrostTigerAniTime,
                MagicLevel: 0,
                MagicExplosionSoundId: magicExplosionSoundId);
        }

        return LegacyMonsterMagicEffectDecision.None;
    }

    public static LegacyMonsterMapMagicEffectDecision ResolveFrameMapMagicEffect(
        ushort action,
        int race,
        int frame,
        int redThunderVariantIndex = 0)
    {
        if (race == FireDragonSoulRace && action == Grobal2.SM_LIGHTING_1 && frame == FireDragonSoulTriggerFrame)
        {
            return new LegacyMonsterMapMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: FireDragonSoulThunderAtt2EffectNumber,
                EffectType: FireDragonSoulThunderEffectType,
                ServerMagicId: FireDragonSoulThunderAtt2EffectNumber,
                Recusion: false,
                AniTime: FireDragonSoulAniTime,
                MagicLevel: 0,
                VariantIndex: 0,
                UseSourceCell: false,
                SpawnSoundId: -1);
        }

        if (IsBanyaGuardFoxNewMagicCandidate(race, action) && frame == BanyaGuardFoxTriggerFrame)
        {
            byte effectNumber = action == Grobal2.SM_LIGHTING
                ? BanyaGuardFoxThunderEffectNumber
                : BanyaGuardFoxFireEffectNumber;

            return new LegacyMonsterMapMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: effectNumber,
                EffectType: BanyaGuardFoxThunderEffectType,
                ServerMagicId: effectNumber,
                Recusion: false,
                AniTime: BanyaGuardFoxAniTime,
                MagicLevel: 0,
                VariantIndex: 0,
                UseSourceCell: false,
                SpawnSoundId: -1);
        }

        if (IsRedThunderZumaNewMagicCandidate(race, action) && frame == RedThunderZumaTriggerFrame)
        {
            int variantIndex = Math.Clamp(redThunderVariantIndex, 0, RedThunderZumaVariantCount - 1);
            return new LegacyMonsterMapMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: RedThunderZumaEffectNumber,
                EffectType: RedThunderZumaEffectType,
                ServerMagicId: RedThunderZumaServerMagicId,
                Recusion: false,
                AniTime: RedThunderZumaAniTime,
                MagicLevel: 0,
                VariantIndex: variantIndex,
                UseSourceCell: false,
                SpawnSoundId: -1);
        }

        if (IsDragonStatueNewMagicCandidate(race, action) && frame == DragonStatueTriggerFrame)
        {
            return new LegacyMonsterMapMagicEffectDecision(
                ShouldCreateEffect: true,
                EffectNumber: DragonStatueEffectNumber,
                EffectType: DragonStatueEffectType,
                ServerMagicId: DragonStatueServerMagicId,
                Recusion: false,
                AniTime: DragonStatueAniTime,
                MagicLevel: 0,
                VariantIndex: 0,
                UseSourceCell: true,
                SpawnSoundId: DragonStatueSpawnSoundId);
        }

        return LegacyMonsterMapMagicEffectDecision.None;
    }

    public static bool ShouldStartFireDragonSoulLightningTimer(ushort action, int race, int frame) =>
        race == FireDragonSoulRace && action == Grobal2.SM_LIGHTING_2 && frame == FireDragonSoulTriggerFrame;

    public static bool IsFireDragonSoulLightningStartSound(ushort action, int race, int frame) =>
        ShouldStartFireDragonSoulLightningTimer(action, race, frame);

    public static bool ShouldKeepFireDragonSoulLightningTimerForRace(int race) =>
        race == FireDragonSoulRace;

    public static bool ShouldStopFireDragonSoulLightningTimer(int tag) =>
        tag > FireDragonSoulLightningTimerLastTag;

    public static IReadOnlyList<LegacyFireDragonSoulLightningEffect> ResolveFireDragonSoulLightningTimerEffects(
        int tag,
        int targetX,
        int targetY,
        int branchRandomRoll,
        int offsetXRandomRoll,
        int offsetYRandomRoll)
    {
        if (tag <= 0 || tag > FireDragonSoulLightningTimerLastTag)
            return Array.Empty<LegacyFireDragonSoulLightningEffect>();

        int kx = Math.Max(0, offsetXRandomRoll);
        int ky = Math.Max(0, offsetYRandomRoll);
        _ = branchRandomRoll;

        var effects = new List<LegacyFireDragonSoulLightningEffect>(tag == 2 ? 10 : 6);

        if (tag == 2)
        {
            AddThunder(effects, 106, targetX - 2, targetY - 2);
            AddThunder(effects, 107, targetX + 2, targetY - 2);
            AddThunder(effects, 108, targetX + kx, targetY);
            AddThunder(effects, 109, targetX - kx, targetY);
        }

        AddThunder(effects, 110, targetX + kx, targetY - ky);
        AddThunder(effects, 106, targetX - kx - 2, targetY + ky);
        AddThunder(effects, 107, targetX - kx, targetY - ky);
        AddThunder(effects, 108, targetX + kx + 2, targetY + ky);
        AddThunder(effects, 109, targetX + kx, targetY);
        AddThunder(effects, 110, targetX - kx, targetY);
        return effects;
    }

    private static void AddThunder(List<LegacyFireDragonSoulLightningEffect> effects, byte effectNumber, int targetX, int targetY)
    {
        effects.Add(new LegacyFireDragonSoulLightningEffect(
            EffectNumber: effectNumber,
            EffectType: FireDragonSoulThunderEffectType,
            ServerMagicId: effectNumber,
            Recusion: false,
            AniTime: FireDragonSoulAniTime,
            TargetX: targetX,
            TargetY: targetY));
    }
}
