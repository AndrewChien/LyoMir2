namespace MirClient.Core.Effects;

public static class MagicEffFlightAtlas
{
    public const int BanyaGuardFoxFire2EffectNumber = 102;
    public const int BanyaGuardFoxCurseEffectNumber = 103;
    public const int BanyaGuardFoxBujaukFlightStartIndex = 1160;
    public const int BanyaGuardFoxBujaukFlightFrames = 3;
    public const int BanyaGuardFoxBujaukFlightFrameTimeMs = 50;

    public static bool TryGetInfo(
        int effectNumber,
        int effectType,
        byte dir16,
        out MagicEffectArchiveRef archive,
        out int startIndex,
        out int frames,
        out int frameTimeMs)
    {
        archive = default;
        startIndex = 0;
        frames = 0;
        frameTimeMs = 0;

        if (effectNumber is BanyaGuardFoxFire2EffectNumber or BanyaGuardFoxCurseEffectNumber &&
            (MagicType)effectType == MagicType.ExploBujauk)
        {
            // Delphi: TExploBujaukEffect.Create(1160, ...) draws flight frames from g_WMagicImages
            // as EffectBase + Dir16 * 10 + curframe, with frame=3 and NextFrameTime=50.
            archive = new MagicEffectArchiveRef(MagicEffectArchiveKind.Magic);
            startIndex = BanyaGuardFoxBujaukFlightStartIndex + (dir16 * 10);
            frames = BanyaGuardFoxBujaukFlightFrames;
            frameTimeMs = BanyaGuardFoxBujaukFlightFrameTimeMs;
            return true;
        }

        return false;
    }
}
