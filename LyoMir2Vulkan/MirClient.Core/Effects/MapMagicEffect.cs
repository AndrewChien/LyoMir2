namespace MirClient.Core.Effects;

public enum LegacyMapMagicDrawLayer
{
    Ground = 0,
    ActorFront = 1,
    Top = 2
}

public readonly record struct MapMagicEffect(
    int EffectNumber,
    int EffectType,
    int X,
    int Y,
    long StartMs,
    int FromX = 0,
    int FromY = 0,
    byte Dir16 = 0,
    int OwnerActorId = 0,
    int VariantIndex = 0,
    int MagicLevel = 0,
    int Poison = 0,
    LegacyMapMagicDrawLayer DrawLayer = LegacyMapMagicDrawLayer.Top)
{
    public const int DefaultFrames = 10;
    public const int DefaultFrameTimeMs = 50;
    public const int DefaultDurationMs = DefaultFrames * DefaultFrameTimeMs;

    public static LegacyMapMagicDrawLayer ResolveDefaultDrawLayer(int effectType)
    {
        return (MagicType)effectType switch
        {
            MagicType.GroundEffect or
            MagicType.BujaukGroundEffect or
            MagicType.RedGroundThunder or
            MagicType.Lava or
            MagicType.Spurt => LegacyMapMagicDrawLayer.Ground,

            MagicType.Thunder or
            MagicType.LightingThunder or
            MagicType.ThunderEx or
            MagicType.RedThunder => LegacyMapMagicDrawLayer.ActorFront,

            _ => LegacyMapMagicDrawLayer.Top
        };
    }
}
