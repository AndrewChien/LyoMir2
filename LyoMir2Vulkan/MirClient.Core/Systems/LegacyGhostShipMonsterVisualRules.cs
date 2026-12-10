using MirClient.Core.Effects;
using MirClient.Protocol;

namespace MirClient.Core.Systems;

public static class LegacyGhostShipMonsterVisualRules
{
    public const int GhostShipRace = 123;
    public const int GhostShipDefaultSpellFrames = 6;
    public const int GhostShipAppearance812SpellFrames = 10;
    public const int GhostShipAppearance825SpellFrames = 9;
    public const int GhostShipSpellFrameTimeMs = 120;
    public const int GhostShipAppearance812ShadowOffset = 320;
    public const int GhostShipAppearanceDefaultShadowOffset = 400;
    public const int GhostShipAppearanceGhostShadowOffset = 480;
    public const int GhostShipAppearanceLongShadowOffset = 560;
    public const int GhostShipLightingEffectStartIndex = 1391;
    public const int GhostShipLightingEffectFrames = 14;
    public const int GhostShipLightingEffectFrameTimeMs = 75;

    public static MagicEffectArchiveRef GhostShipLightingEffectArchive { get; } = new(MagicEffectArchiveKind.Magic2);

    public static bool TryGetShadowOffset(int appearance, out int shadowOffset)
    {
        shadowOffset = appearance switch
        {
            812 => GhostShipAppearance812ShadowOffset,
            825 or 827 => GhostShipAppearanceLongShadowOffset,
            351 or 354 or 356 or 359 or 813 or 815 or 818 or 819 or 820 or 821 or 822 =>
                GhostShipAppearanceGhostShadowOffset,
            _ => 0
        };

        return shadowOffset != 0;
    }

    public static bool TryResolveHitEffectBaseIndex(int appearance, out int baseIndex)
    {
        baseIndex = appearance switch
        {
            354 => 103,
            815 => 303,
            _ => 0
        };

        return baseIndex != 0;
    }

    public static bool TryResolveHitEffectImageIndex(
        int appearance,
        long elapsedMs,
        int frames,
        int frameTimeMs,
        out int imageIndex)
    {
        imageIndex = 0;
        if (!TryResolveHitEffectBaseIndex(appearance, out int baseIndex))
            return false;

        if (frames <= 0 || frameTimeMs <= 0)
            return false;

        if (elapsedMs < 0)
            elapsedMs = 0;

        int frame = (int)(elapsedMs / frameTimeMs);
        if (frame >= frames)
            frame = frames - 1;
        if (frame < 0)
            frame = 0;

        imageIndex = baseIndex + frame;
        return true;
    }

    public static bool IsLightingEffectCandidate(int race, int appearance, ushort action) =>
        race == GhostShipRace && action == Grobal2.SM_LIGHTING && appearance is 354 or 815;

    public static bool IsGhostShipRace(int race) => race == GhostShipRace;

    public static bool UsesSpellCriticalFrames(int race, int magicSerial) =>
        IsGhostShipRace(race) && magicSerial == 23;

    public static bool TryResolveSpellTimeline(
        int race,
        int appearance,
        int magicSerial,
        out int frames,
        out int frameTimeMs)
    {
        frames = 0;
        frameTimeMs = 0;

        if (!IsGhostShipRace(race))
            return false;

        _ = magicSerial;
        frames = appearance switch
        {
            812 => GhostShipAppearance812SpellFrames,
            825 => GhostShipAppearance825SpellFrames,
            _ => GhostShipDefaultSpellFrames
        };
        frameTimeMs = GhostShipSpellFrameTimeMs;
        return true;
    }

    public static bool TryResolveLightingEffect(
        int race,
        int appearance,
        ushort action,
        int frame,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs,
        out bool blend)
    {
        archive = default;
        startIndex = 0;
        frames = 0;
        frameTimeMs = 0;
        blend = false;

        if (!IsLightingEffectCandidate(race, appearance, action) || frame != 5)
            return false;

        archive = GhostShipLightingEffectArchive;
        startIndex = GhostShipLightingEffectStartIndex;
        frames = GhostShipLightingEffectFrames;
        frameTimeMs = GhostShipLightingEffectFrameTimeMs;
        blend = true;
        return true;
    }
}
