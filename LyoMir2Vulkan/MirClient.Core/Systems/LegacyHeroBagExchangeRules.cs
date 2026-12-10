using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyHeroBagExchangeRules
{
    public const int MainBagRightClickFirstSlot = 6;

    public static bool IsMainBagRightClickSlot(int slotIndex) =>
        slotIndex >= MainBagRightClickFirstSlot && slotIndex < Grobal2.MAXBAGITEM;

    public static ClientItem CreateMainBagRightClickPendingItem(ClientItem item)
    {
        item.S.NeedIdentify = 0;
        return item;
    }
}
