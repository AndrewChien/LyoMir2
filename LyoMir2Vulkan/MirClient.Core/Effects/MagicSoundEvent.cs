namespace MirClient.Core.Effects;

public readonly record struct MagicSoundEvent(
    int SoundId,
    int X,
    int Y,
    int OwnerActorId,
    int EffectNumber,
    byte EffectType,
    int Frame,
    bool IsFlightFireSound);
