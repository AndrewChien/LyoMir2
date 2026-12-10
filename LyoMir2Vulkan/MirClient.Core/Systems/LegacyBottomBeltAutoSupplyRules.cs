using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyBottomBeltAutoSupplyRules
{
    public const int BeltSlotCount = 6;
    public const int RestBagStartIndex = 6;
    public const int AutoUnbindRequiredEmptySlots = 5;
    public const int AutoUnbindPackageStdMode = 31;

    private static readonly HashSet<string> UnbindItemNames = new(StringComparer.Ordinal)
    {
        "万年雪霜",
        "疗伤药",
        "强效太阳水",
        "强效金创药",
        "强效魔法药",
        "金创药(小量)",
        "魔法药(小量)",
        "金创药(中量)",
        "魔法药(中量)",
        "地牢逃脱卷",
        "随机传送卷",
        "回城卷",
        "行会回城卷"
    };

    public static bool IsBeltSlot(int slotIndex) =>
        (uint)slotIndex < BeltSlotCount;

    public static bool ShouldAutoSupplyBeltItem(int slotIndex, string itemName, ClientItem targetSlot) =>
        IsBeltSlot(slotIndex) &&
        !string.IsNullOrWhiteSpace(itemName) &&
        IsLegacyEmptySlot(targetSlot);

    public static bool TryFindBeltReplacement(
        ReadOnlySpan<ClientItem> bagSlots,
        int slotIndex,
        string itemName,
        out int sourceIndex)
    {
        sourceIndex = -1;

        if ((uint)slotIndex >= (uint)bagSlots.Length ||
            !ShouldAutoSupplyBeltItem(slotIndex, itemName, bagSlots[slotIndex]))
        {
            return false;
        }

        for (int i = bagSlots.Length - 1; i >= RestBagStartIndex; i--)
        {
            if (!IsSameLegacyItemName(bagSlots[i], itemName))
                continue;

            sourceIndex = i;
            return true;
        }

        return false;
    }

    public static bool HasSameNameInRestBagSlots(ReadOnlySpan<ClientItem> bagSlots, string itemName)
    {
        if (string.IsNullOrWhiteSpace(itemName))
            return false;

        for (int i = bagSlots.Length - 1; i >= RestBagStartIndex; i--)
        {
            if (IsSameLegacyItemName(bagSlots[i], itemName))
                return true;
        }

        return false;
    }

    public static bool IsAutoUnbindItemName(string itemName) =>
        !string.IsNullOrWhiteSpace(itemName) && UnbindItemNames.Contains(itemName);

    public static int CountAutoUnbindEmptySlots(ReadOnlySpan<ClientItem> bagSlots)
    {
        int count = 0;
        int endExclusive = Math.Max(0, bagSlots.Length - BeltSlotCount);
        for (int i = 0; i < endExclusive; i++)
        {
            if (IsLegacyEmptySlot(bagSlots[i]))
                count++;
        }

        return count;
    }

    public static bool CanAttemptAutoUnbind(int type, string itemName, int emptySlotCount) =>
        type != 0 &&
        IsAutoUnbindItemName(itemName) &&
        emptySlotCount >= AutoUnbindRequiredEmptySlots;

    public static bool TryFindAutoUnbindPackage(
        ReadOnlySpan<ClientItem> bagSlots,
        int type,
        out int sourceIndex,
        out ClientItem packageItem)
    {
        sourceIndex = -1;
        packageItem = default;

        if (type == 0)
            return false;

        for (int i = bagSlots.Length - 1; i >= RestBagStartIndex; i--)
        {
            ClientItem item = bagSlots[i];
            if (IsLegacyEmptySlot(item))
                continue;

            if (item.S.StdMode != AutoUnbindPackageStdMode || item.S.Shape != type)
                continue;

            sourceIndex = i;
            packageItem = item;
            return true;
        }

        return false;
    }

    private static bool IsSameLegacyItemName(ClientItem item, string itemName) =>
        !IsLegacyEmptySlot(item) &&
        string.Equals(item.NameString, itemName, StringComparison.Ordinal);

    private static bool IsLegacyEmptySlot(ClientItem item) =>
        string.IsNullOrWhiteSpace(item.NameString);
}
