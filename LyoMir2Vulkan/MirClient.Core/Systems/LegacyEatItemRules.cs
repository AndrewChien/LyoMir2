using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyEatItemRules
{
    public static ClientItem CreatePendingItem(ClientItem item)
    {
        if (item.S.Overlap >= 1 && item.Dura > 1)
            item.Dura--;

        return item;
    }

    public static bool IsDirectMainMovingEatItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.StdMode <= 4 ||
         (item.S.StdMode == LegacyBottomBeltAutoSupplyRules.AutoUnbindPackageStdMode &&
          item.S.NeedIdentify < 4));

    private static bool HasLegacyItemName(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString);
}
