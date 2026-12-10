namespace MirClient.Core.Systems;

public enum LegacyBottomBeltTextKind
{
    ItemCount
}

public readonly record struct LegacyBottomBeltSlotRect(
    int SlotIndex,
    int X,
    int Y,
    int Width,
    int Height)
{
    public int Left => X;
    public int Top => Y;
    public int Right => X + Width;
    public int Bottom => Y + Height;
}

public readonly record struct LegacyBottomBeltIconRect(
    int X,
    int Y,
    int Width,
    int Height);

public readonly record struct LegacyBottomBeltTextLine(
    LegacyBottomBeltTextKind Kind,
    string Text,
    int X,
    int Y,
    int ForegroundTColor,
    int BackgroundTColor,
    LegacyTextDrawMode DrawMode);

public readonly record struct LegacyBottomBeltHint(
    int SlotIndex,
    int X,
    int Y,
    int ColorTColor,
    bool DrawUp,
    bool DrawLeft,
    bool ShowItem,
    bool ItemWearing);

public static class LegacyBottomBeltTextRules
{
    public const int ClBlack = LegacyTextRenderingRules.ClBlack;
    public const int ClWhite = LegacyTextRenderingRules.ClWhite;
    public const int ClSilver = LegacyTextRenderingRules.ClSilver;

    public const int SlotCount = 6;
    public const int SlotWidth = 32;
    public const int SlotHeight = 29;
    public const int SlotStepX = 43;
    public const int FirstSlotCenterOffsetX = -115;
    public const int SlotTopFromBottomUi = 59;

    public const int CountRightOffsetFromIconLeft = 26;
    public const int CountTopOffsetFromIconTop = 20;
    public const bool SlotIndexTextEnabled = false;
    public const LegacyTextDrawMode CountDrawMode = LegacyTextDrawMode.BoldOutline;
    public const int HintYOffsetFromSlotTop = -10;
    public const int HintColorTColor = ClWhite;
    public const bool HintDrawUp = true;
    public const bool HintDrawLeft = false;
    public const bool HintShowItem = true;
    public const bool HintItemWearing = true;

    public static LegacyBottomBeltSlotRect GetSlotRect(int slotIndex, int screenWidth, int bottomTop)
    {
        if ((uint)slotIndex >= SlotCount)
            throw new ArgumentOutOfRangeException(nameof(slotIndex), slotIndex, "The legacy bottom belt only has slots 0..5.");

        return new(
            slotIndex,
            (screenWidth / 2) + FirstSlotCenterOffsetX + (slotIndex * SlotStepX),
            bottomTop + SlotTopFromBottomUi,
            SlotWidth,
            SlotHeight);
    }

    public static LegacyBottomBeltIconRect GetIconRect(
        LegacyBottomBeltSlotRect slot,
        int iconWidth,
        int iconHeight)
    {
        int safeWidth = Math.Max(0, iconWidth);
        int safeHeight = Math.Max(0, iconHeight);
        return new(
            slot.Left + ((slot.Width - safeWidth) / 2),
            slot.Top + ((slot.Height - safeHeight) / 2),
            safeWidth,
            safeHeight);
    }

    public static bool ShouldDrawSlotItem(string? itemName) =>
        !string.IsNullOrEmpty(itemName);

    public static bool ShouldShowItemHint(bool hasMyself, string? itemName) =>
        hasMyself && ShouldDrawSlotItem(itemName);

    public static bool TryBuildItemHint(
        int slotIndex,
        int screenWidth,
        int bottomTop,
        bool hasMyself,
        string? itemName,
        out LegacyBottomBeltHint hint)
    {
        if (!ShouldShowItemHint(hasMyself, itemName))
        {
            hint = default;
            return false;
        }

        LegacyBottomBeltSlotRect slot = GetSlotRect(slotIndex, screenWidth, bottomTop);
        hint = new(
            slotIndex,
            slot.Left,
            slot.Top + HintYOffsetFromSlotTop,
            HintColorTColor,
            HintDrawUp,
            HintDrawLeft,
            HintShowItem,
            HintItemWearing);
        return true;
    }

    public static bool ShouldDrawOverlapCount(int overlap) =>
        overlap > 0;

    public static LegacyBottomBeltTextLine BuildOverlapCountLine(
        int dura,
        LegacyBottomBeltIconRect icon,
        Func<string, int> fallbackMeasureTextWidth)
    {
        ArgumentNullException.ThrowIfNull(fallbackMeasureTextWidth);

        string text = FormatOverlapCount(dura);
        int textWidth = MeasureOverlapCountTextWidth(text, fallbackMeasureTextWidth);
        return new(
            LegacyBottomBeltTextKind.ItemCount,
            text,
            icon.X + CountRightOffsetFromIconLeft - textWidth,
            icon.Y + CountTopOffsetFromIconTop,
            ClSilver,
            ClBlack,
            CountDrawMode);
    }

    public static string FormatOverlapCount(int dura) =>
        Math.Max(0, dura).ToString(System.Globalization.CultureInfo.InvariantCulture);

    public static int MeasureOverlapCountTextWidth(
        string text,
        Func<string, int> fallbackMeasureTextWidth) =>
        LegacyTextRenderingRules.MeasureTextWidthA(
            text,
            bold: false,
            fontSize: LegacyTextRenderingRules.DefaultFontSize,
            fallbackMeasureTextWidth);
}
