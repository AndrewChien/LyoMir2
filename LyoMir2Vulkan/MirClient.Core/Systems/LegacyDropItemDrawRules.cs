using MirClient.Core.World;

namespace MirClient.Core.Systems;

public static class LegacyDropItemDrawRules
{
    public const int NoFocusedItemId = 0;
    public const bool UsesWhiteRectangleHoverOverlay = false;
    public const bool UsesFocusedItemBrightEffect = true;
    public const bool FocusRequiresMouseCellMatch = true;
    public const int BrightColorEffectOrdinal = 2;
    public const uint BrightTransparentArgb = 0x80B4B4B4;

    public static bool IsFocusedDropItem(DropItemMarker drop, int focusedItemId) =>
        focusedItemId != NoFocusedItemId && drop.Id == focusedItemId;

    public static bool TryResolveMouseCellFocus(
        IEnumerable<DropItemMarker> drops,
        int mouseMapX,
        int mouseMapY,
        out DropItemMarker focused)
    {
        foreach (DropItemMarker drop in drops)
        {
            if (drop.X == mouseMapX && drop.Y == mouseMapY)
            {
                focused = drop;
                return true;
            }
        }

        focused = default;
        return false;
    }
}
