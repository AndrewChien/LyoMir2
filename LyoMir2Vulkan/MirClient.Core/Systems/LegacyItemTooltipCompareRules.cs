using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public readonly record struct LegacyItemTooltipAnchor(
    int X,
    int Y,
    bool DrawLeft,
    byte ManagerId);

public readonly record struct LegacyItemTooltipComparisonLayout(
    LegacyItemTooltipAnchor Primary,
    IReadOnlyList<LegacyItemTooltipAnchor> Comparisons);

public static class LegacyItemTooltipCompareRules
{
    public const int MaxItemBoxWidth = 177;
    public const int Spacing = MaxItemBoxWidth + 5;
    public const int LeftDrawRightEdgeOffset = 36 + 3;
    public const int MaxComparisonCount = 2;

    public static LegacyItemTooltipComparisonLayout ResolveLayout(
        int anchorX,
        int anchorY,
        int screenWidth,
        int comparisonCount)
    {
        int count = Math.Clamp(comparisonCount, 0, MaxComparisonCount);
        int safeScreenWidth = Math.Max(1, screenWidth);

        if (count == 0)
        {
            return new LegacyItemTooltipComparisonLayout(
                new LegacyItemTooltipAnchor(anchorX, anchorY, DrawLeft: false, ManagerId: 1),
                Array.Empty<LegacyItemTooltipAnchor>());
        }

        bool overflowRight = anchorX + Spacing * (1 + count) > safeScreenWidth;
        if (overflowRight && count == 1)
        {
            int rightEdgeX = anchorX - LeftDrawRightEdgeOffset;
            return new LegacyItemTooltipComparisonLayout(
                new LegacyItemTooltipAnchor(rightEdgeX, anchorY, DrawLeft: true, ManagerId: 1),
                [
                    new LegacyItemTooltipAnchor(rightEdgeX - Spacing, anchorY, DrawLeft: true, ManagerId: 2)
                ]);
        }

        int baseX = overflowRight
            ? Math.Max(0, safeScreenWidth - Spacing * (1 + count) + 2)
            : anchorX;

        var comparisons = new LegacyItemTooltipAnchor[count];
        for (int i = 0; i < count; i++)
        {
            comparisons[i] = new LegacyItemTooltipAnchor(
                baseX + Spacing * (i + 1),
                anchorY,
                DrawLeft: false,
                ManagerId: (byte)(i + 2));
        }

        return new LegacyItemTooltipComparisonLayout(
            new LegacyItemTooltipAnchor(baseX, anchorY, DrawLeft: false, ManagerId: 1),
            comparisons);
    }

    public static IReadOnlyList<int> ResolveEquippedComparisonSlots(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return Array.Empty<int>();

        return item.S.StdMode switch
        {
            22 or 23 => CollectExistingSlots(useItems, Grobal2.U_RINGL, Grobal2.U_RINGR),
            24 or 26 => CollectExistingSlots(useItems, Grobal2.U_ARMRINGL, Grobal2.U_ARMRINGR),
            25 => CollectExistingSlots(useItems, Grobal2.U_BUJUK, Grobal2.U_ARMRINGL),
            _ => ResolveSingleSlot(item, useItems)
        };
    }

    public static bool IsTakeOnCandidate(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        bool takeOnPosToggle = false;
        return EquipSlotResolver.TryResolveTakeOnSlot(item, useItems, ref takeOnPosToggle, out _);
    }

    private static IReadOnlyList<int> ResolveSingleSlot(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems)
    {
        bool takeOnPosToggle = false;
        if (!EquipSlotResolver.TryResolveTakeOnSlot(item, useItems, ref takeOnPosToggle, out int slot))
            return Array.Empty<int>();

        return HasEquippedItem(useItems, slot)
            ? [slot]
            : Array.Empty<int>();
    }

    private static IReadOnlyList<int> CollectExistingSlots(
        IReadOnlyDictionary<int, ClientItem> useItems,
        int first,
        int second)
    {
        bool hasFirst = HasEquippedItem(useItems, first);
        bool hasSecond = HasEquippedItem(useItems, second);

        return (hasFirst, hasSecond) switch
        {
            (true, true) => [first, second],
            (true, false) => [first],
            (false, true) => [second],
            _ => Array.Empty<int>()
        };
    }

    private static bool HasEquippedItem(
        IReadOnlyDictionary<int, ClientItem> useItems,
        int slot)
    {
        return useItems.TryGetValue(slot, out ClientItem equipped) &&
               equipped.MakeIndex != 0 &&
               !string.IsNullOrWhiteSpace(equipped.NameString);
    }
}
