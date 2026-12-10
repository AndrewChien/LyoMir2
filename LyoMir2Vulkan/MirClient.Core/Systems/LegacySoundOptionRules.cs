namespace MirClient.Core.Systems;

public static class LegacySoundOptionRules
{
    public const int EffectSoundLevelMax = 68;
    public const int DefaultEffectSoundLevel = 68;
    public const int EffectSoundSliderLeft = 35 + (120 * 2) + (12 * 4) + 2;
    public const int EffectSoundSliderTop = 70 + (24 * 2) + 2;
    public const int EffectSoundSliderSlotLength = 64 + 4;

    public static int NormalizeEffectSoundLevel(int level) =>
        Math.Clamp(level, 0, EffectSoundLevelMax);

    public static int ResolveEffectSoundVolumePercent(int level) =>
        RoundLegacy(NormalizeEffectSoundLevel(level) / (double)EffectSoundLevelMax * 100d);

    public static float ResolveEffectSoundGain(int level) =>
        ResolveEffectSoundVolumePercent(level) / 100f;

    public static int ResolveEffectSoundSliderThumbLeft(int ownerLeft, int thumbWidth, int level) =>
        ownerLeft + EffectSoundSliderLeft + ResolveMoveButtonThumbOffset(
            level,
            EffectSoundSliderSlotLength,
            thumbWidth,
            EffectSoundLevelMax);

    public static int ResolveEffectSoundLevelFromDrag(
        int startThumbLeft,
        int startPointerX,
        int currentPointerX,
        int ownerLeft,
        int thumbWidth)
    {
        int trackLeft = ownerLeft + EffectSoundSliderLeft;
        int nextThumbLeft = startThumbLeft + currentPointerX - startPointerX;
        return ResolveMoveButtonPositionFromThumbLeft(
            nextThumbLeft,
            trackLeft,
            EffectSoundSliderSlotLength,
            thumbWidth,
            EffectSoundLevelMax);
    }

    public static int ResolveMoveButtonThumbOffset(int position, int slotLength, int thumbSize, int max)
    {
        if (max <= 0 || slotLength <= thumbSize)
            return 0;

        int normalized = Math.Clamp(position, 0, max);
        int travel = slotLength - thumbSize;
        return Math.Clamp(RoundLegacy(travel / (double)max * normalized), 0, travel);
    }

    public static int ResolveMoveButtonPositionFromThumbLeft(int thumbLeft, int trackLeft, int slotLength, int thumbSize, int max)
    {
        if (max <= 0 || slotLength <= thumbSize)
            return 0;

        int travel = slotLength - thumbSize;
        int clampedLeft = Math.Clamp(thumbLeft, trackLeft, trackLeft + travel);
        return Math.Clamp(RoundLegacy((clampedLeft - trackLeft) / (travel / (double)max)), 0, max);
    }

    public static int ResolveEffectSoundFillWidth(int fillTextureWidth, int level)
    {
        if (fillTextureWidth <= 0)
            return 0;

        int normalized = NormalizeEffectSoundLevel(level);
        return Math.Clamp(RoundLegacy(fillTextureWidth / (double)EffectSoundLevelMax * normalized), 0, fillTextureWidth);
    }

    private static int RoundLegacy(double value) =>
        (int)Math.Round(value, MidpointRounding.ToEven);
}
