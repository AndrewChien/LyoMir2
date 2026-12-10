using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public readonly record struct LegacyMonsterAttackEffectBurstDecision(
    bool ShouldCreateEffect,
    byte EffectNumber,
    byte EffectType,
    int ServerMagicId,
    bool Recusion,
    int AniTime,
    int SoundId,
    int RepeatCount,
    int TargetOffsetRandomExclusive);

public readonly record struct LegacyMonsterAttackEffectTarget(int X, int Y);

public static class LegacyMonsterAttackEffectRules
{
    public const int DragonBodyRace = 90;
    public const int FireDragonRace = 83;
    public const int FireDragonSoulRace = 120;
    public const int DragonRace = 122;

    public const byte RedThunderEffectNumber = (byte)MapMagicEffectAtlas.RedThunderEffectNumber;
    public const byte RedThunderEffectType = (byte)MagicType.RedThunder;
    public const int RedThunderServerMagicId = MapMagicEffectAtlas.RedThunderEffectNumber;
    public const int RedThunderAniTime = 30;
    public const int RedThunderSoundId = 8301;

    public const int DragonTargetOffsetRandomExclusive = 10;
    public const int FireDragonTargetOffsetRandomExclusive = 8;
    public const int DragonBodyTargetOffsetRandomExclusive = 8;

    public static bool IsActionStartCandidate(ushort action, int race) =>
        race == DragonBodyRace && action == Grobal2.SM_HIT;

    public static bool IsFrameAdvanceCandidate(ushort action, int race) =>
        race == DragonRace && action == Grobal2.SM_LIGHTING ||
        race == FireDragonRace && action == Grobal2.SM_HIT;

    public static bool IsCandidate(ushort action, int race, int frame) =>
        IsActionStartCandidate(action, race) && frame < 0 ||
        IsFrameAdvanceCandidate(action, race) && frame > 0;

    public static int ResolveRepeatRandomExclusive(ushort action, int race, int frame)
    {
        if (race == DragonRace && action == Grobal2.SM_LIGHTING && frame > 0)
            return 5;

        if (race == FireDragonRace && action == Grobal2.SM_HIT && frame > 0)
            return 4;

        if (race == DragonBodyRace && action == Grobal2.SM_HIT && frame < 0)
            return 5;

        return 0;
    }

    public static bool TryResolveBurst(
        ushort action,
        int race,
        int frame,
        int repeatRandomRoll,
        out LegacyMonsterAttackEffectBurstDecision decision)
    {
        decision = default;
        if (repeatRandomRoll < 0)
            return false;

        int repeatCount;
        int targetOffsetRandomExclusive;
        if (race == DragonRace && action == Grobal2.SM_LIGHTING && frame > 0)
        {
            repeatCount = repeatRandomRoll % 5 + 3;
            targetOffsetRandomExclusive = DragonTargetOffsetRandomExclusive;
        }
        else if (race == FireDragonRace && action == Grobal2.SM_HIT && frame > 0)
        {
            repeatCount = repeatRandomRoll % 4 + 1;
            targetOffsetRandomExclusive = FireDragonTargetOffsetRandomExclusive;
        }
        else if (race == DragonBodyRace && action == Grobal2.SM_HIT && frame < 0)
        {
            repeatCount = repeatRandomRoll % 5 + 1;
            targetOffsetRandomExclusive = DragonBodyTargetOffsetRandomExclusive;
        }
        else
        {
            return false;
        }

        decision = new LegacyMonsterAttackEffectBurstDecision(
            ShouldCreateEffect: true,
            EffectNumber: RedThunderEffectNumber,
            EffectType: RedThunderEffectType,
            ServerMagicId: RedThunderServerMagicId,
            Recusion: false,
            AniTime: RedThunderAniTime,
            SoundId: RedThunderSoundId,
            RepeatCount: repeatCount,
            TargetOffsetRandomExclusive: targetOffsetRandomExclusive);
        return true;
    }

    public static LegacyMonsterAttackEffectTarget ResolveRedThunderTarget(
        int sourceX,
        int sourceY,
        int branchRandomRoll,
        int offsetXRandomRoll,
        int offsetYRandomRoll)
    {
        int branch = branchRandomRoll < 0 ? 0 : branchRandomRoll % 4;
        int offsetX = Math.Max(0, offsetXRandomRoll);
        int offsetY = Math.Max(0, offsetYRandomRoll);

        return branch switch
        {
            0 => new LegacyMonsterAttackEffectTarget(sourceX - offsetX - 2, sourceY + offsetY + 1),
            1 => new LegacyMonsterAttackEffectTarget(sourceX - offsetX, sourceY + offsetY),
            2 => new LegacyMonsterAttackEffectTarget(sourceX - offsetX, sourceY + offsetY + 1),
            _ => new LegacyMonsterAttackEffectTarget(sourceX - offsetX - 2, sourceY + offsetY)
        };
    }
}
