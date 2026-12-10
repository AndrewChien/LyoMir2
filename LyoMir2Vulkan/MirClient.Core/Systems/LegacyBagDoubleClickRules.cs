using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class LegacyBagDoubleClickRules
{
    public const int MainBagGridFirstSlot = 6;

    public static bool IsMainBagGridDoubleClickSlot(int slotIndex) =>
        slotIndex >= MainBagGridFirstSlot && slotIndex < Grobal2.MAXBAGITEM;

    public static bool IsHeroBagGridDoubleClickSlot(int slotIndex, int slotCount, int heroBagSize) =>
        LegacyHeroBagUseRules.IsUsableHeroBagSlot(slotIndex, slotCount, heroBagSize);

    public static bool ShouldBlockHeroBagGridDoubleClickUse(ClientItem item) =>
        LegacyHeroBagUseRules.ShouldBlockHeroBagUseItemType(item);

    public static bool IsBlockedStdMode3HeroUse(ClientItem item) =>
        LegacyHeroBagUseRules.IsBlockedStdMode3HeroUse(item);

    public static bool IsBlockedStdMode31HeroUse(ClientItem item) =>
        LegacyHeroBagUseRules.IsBlockedStdMode31HeroUse(item);
}
