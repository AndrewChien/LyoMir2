namespace MirClient.Core.Systems;

public enum LegacySettingsSpeedRateKind
{
    None = 0,
    Hit = 1,
    Magic = 2,
    Move = 3
}

public readonly record struct LegacySettingsSpeedRateSlider(
    LegacySettingsSpeedRateKind Kind,
    int Value,
    LegacyStateWindowRect TrackRect,
    LegacyStateWindowRect ThumbRect,
    LegacyStateWindowRect EditRect,
    string Text);

public static class LegacySettingsSpeedRateRules
{
    public const int MaxRate = 68;
    public const int SliderTop = 220;
    public const int SliderSlotLength = 64 + 4;
    public const int FirstSliderLeft = 35;
    public const int SliderStepX = 120;
    public const int EditLeftOffset = 72;
    public const int EditTopOffset = 1;
    public const int EditHeight = 16;

    public const int ThumbImageIndex = 297;
    public const int TrackImageIndex = 302;
    public const int FillImageIndex = 303;

    public static bool ShouldShow(bool speedRateEnabled, bool speedRateShow) =>
        speedRateEnabled && speedRateShow;

    public static int NormalizeRate(int value) =>
        Math.Clamp(value, 0, MaxRate);

    public static int GetSliderLeft(LegacySettingsSpeedRateKind kind) => kind switch
    {
        LegacySettingsSpeedRateKind.Hit => FirstSliderLeft,
        LegacySettingsSpeedRateKind.Magic => FirstSliderLeft + SliderStepX,
        LegacySettingsSpeedRateKind.Move => FirstSliderLeft + SliderStepX * 2,
        _ => FirstSliderLeft
    };

    public static int ResolveValue(
        LegacySettingsSpeedRateKind kind,
        int hitSpeedRate,
        int magSpeedRate,
        int moveSpeedRate) => kind switch
    {
        LegacySettingsSpeedRateKind.Hit => NormalizeRate(hitSpeedRate),
        LegacySettingsSpeedRateKind.Magic => NormalizeRate(magSpeedRate),
        LegacySettingsSpeedRateKind.Move => NormalizeRate(moveSpeedRate),
        _ => 0
    };

    public static LegacySettingsSpeedRateSlider BuildSlider(
        int ownerLeft,
        int ownerTop,
        LegacySettingsSpeedRateKind kind,
        int value,
        int thumbWidth,
        int thumbHeight,
        int trackWidth,
        int trackHeight)
    {
        int normalized = NormalizeRate(value);
        int left = GetSliderLeft(kind);
        int top = SliderTop;
        int thumbLeft = ownerLeft + left + LegacySoundOptionRules.ResolveMoveButtonThumbOffset(
            normalized,
            SliderSlotLength,
            thumbWidth,
            MaxRate);

        return new LegacySettingsSpeedRateSlider(
            kind,
            normalized,
            new LegacyStateWindowRect(ownerLeft + left, ownerTop + top, trackWidth, trackHeight),
            new LegacyStateWindowRect(thumbLeft, ownerTop + top, thumbWidth, thumbHeight),
            new LegacyStateWindowRect(ownerLeft + left + EditLeftOffset, ownerTop + top + EditTopOffset, 30, EditHeight),
            normalized.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    public static IReadOnlyList<LegacySettingsSpeedRateSlider> BuildVisibleSliders(
        int ownerLeft,
        int ownerTop,
        bool speedRateEnabled,
        bool speedRateShow,
        int hitSpeedRate,
        int magSpeedRate,
        int moveSpeedRate,
        int thumbWidth,
        int thumbHeight,
        int trackWidth,
        int trackHeight)
    {
        if (!ShouldShow(speedRateEnabled, speedRateShow))
            return Array.Empty<LegacySettingsSpeedRateSlider>();

        return
        [
            BuildSlider(ownerLeft, ownerTop, LegacySettingsSpeedRateKind.Hit, hitSpeedRate, thumbWidth, thumbHeight, trackWidth, trackHeight),
            BuildSlider(ownerLeft, ownerTop, LegacySettingsSpeedRateKind.Magic, magSpeedRate, thumbWidth, thumbHeight, trackWidth, trackHeight),
            BuildSlider(ownerLeft, ownerTop, LegacySettingsSpeedRateKind.Move, moveSpeedRate, thumbWidth, thumbHeight, trackWidth, trackHeight)
        ];
    }

    public static int ResolveRateFromDrag(
        LegacySettingsSpeedRateKind kind,
        int startThumbLeft,
        int startPointerX,
        int currentPointerX,
        int ownerLeft,
        int thumbWidth)
    {
        int trackLeft = ownerLeft + GetSliderLeft(kind);
        int nextThumbLeft = startThumbLeft + currentPointerX - startPointerX;
        return LegacySoundOptionRules.ResolveMoveButtonPositionFromThumbLeft(
            nextThumbLeft,
            trackLeft,
            SliderSlotLength,
            thumbWidth,
            MaxRate);
    }

    public static int ResolveFillWidth(int fillTextureWidth, int value)
    {
        if (fillTextureWidth <= 0)
            return 0;

        int normalized = NormalizeRate(value);
        return Math.Clamp((int)Math.Round(fillTextureWidth / (double)MaxRate * normalized, MidpointRounding.ToEven), 0, fillTextureWidth);
    }
}
