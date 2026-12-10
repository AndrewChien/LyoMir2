namespace MirClient.Core.Systems;

public enum LegacyRefineMovingItemAction
{
    None = 0,
    PlaceMainBagItem = 1,
    TakeOffPlayerUseItem = 2
}

public static class LegacyRefineRules
{
    public static LegacyRefineMovingItemAction ResolveMovingItemAction(
        int movingIndex,
        bool useItemPending)
    {
        if (useItemPending)
            return LegacyRefineMovingItemAction.None;

        if (movingIndex is LegacyMovingItemRules.DealGoldMovingIndex or LegacyMovingItemRules.BagGoldMovingIndex)
            return LegacyRefineMovingItemAction.None;

        if (LegacyMovingItemRules.IsMainBagMovingIndex(movingIndex))
            return LegacyRefineMovingItemAction.PlaceMainBagItem;

        return LegacyStateWindowRules.TryGetUseSlotFromMovingIndex(movingIndex, hero: false, out _)
            ? LegacyRefineMovingItemAction.TakeOffPlayerUseItem
            : LegacyRefineMovingItemAction.None;
    }
}
