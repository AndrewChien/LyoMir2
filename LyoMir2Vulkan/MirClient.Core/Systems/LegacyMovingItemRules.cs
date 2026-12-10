using MirClient.Protocol;

namespace MirClient.Core.Systems;

public enum LegacyMovingItemCancelRestoreTarget
{
    None = 0,
    Deal = 1,
    YbDealPost = 2,
    PlayerUseItem = 3,
    HeroUseItem = 4,
    Detect = 5,
    Stall = 6,
    Bag = 7,
    HeroBag = 8
}

public readonly record struct LegacyMovingItemCancelRestoreDecision(
    LegacyMovingItemCancelRestoreTarget Target,
    int SlotIndex);

public static class LegacyMovingItemRules
{
    public const int UnknownMovingIndex = int.MinValue;
    public const int HeroMovingIndexOffset = LegacyStateWindowRules.HeroMovingIndexOffset;
    public const int StorageMovingIndexOffset = HeroMovingIndexOffset + 500;
    public const int StorageMovingIndexCount = 46;
    public const int StallMovingIndexOffset = StorageMovingIndexOffset + 50;
    public const int StallMovingIndexCount = 10;
    public const int DetectMovingItemIndex = StallMovingIndexOffset + StallMovingIndexCount + 1;

    public const int DealMovingIndexBase = -20;
    public const int DealMovingIndexCount = 10;
    public const int YbDealPostMovingIndexBase = -30;
    public const int YbDealPostMovingIndexCount = 9;
    public const int DealGoldMovingIndex = -97;
    public const int BagGoldMovingIndex = -98;

    public static bool ShouldCancelOnRightMouseDown(bool rightButton, bool itemMoving) =>
        rightButton && itemMoving;

    public static int GetBagMovingIndex(int bagSlotIndex, bool hero) =>
        hero ? bagSlotIndex + HeroMovingIndexOffset : bagSlotIndex;

    public static int GetUseMovingIndex(int useSlotIndex, bool hero) =>
        LegacyStateWindowRules.GetUseMovingIndex(useSlotIndex, hero);

    public static int GetDealMovingIndex(int slotIndex) =>
        (uint)slotIndex < DealMovingIndexCount ? DealMovingIndexBase - slotIndex : UnknownMovingIndex;

    public static int GetYbDealPostMovingIndex(int slotIndex) =>
        (uint)slotIndex < YbDealPostMovingIndexCount ? YbDealPostMovingIndexBase - slotIndex : UnknownMovingIndex;

    public static int GetStallMovingIndex(int slotIndex) =>
        (uint)slotIndex < StallMovingIndexCount ? StallMovingIndexOffset + slotIndex : UnknownMovingIndex;

    public static bool TryGetDealSlotFromMovingIndex(int movingIndex, out int slotIndex)
    {
        if (movingIndex <= DealMovingIndexBase &&
            movingIndex > DealMovingIndexBase - DealMovingIndexCount)
        {
            slotIndex = -movingIndex + DealMovingIndexBase;
            return (uint)slotIndex < DealMovingIndexCount;
        }

        slotIndex = -1;
        return false;
    }

    public static bool TryGetYbDealPostSlotFromMovingIndex(int movingIndex, out int slotIndex)
    {
        if (movingIndex <= YbDealPostMovingIndexBase &&
            movingIndex > YbDealPostMovingIndexBase - YbDealPostMovingIndexCount)
        {
            slotIndex = -movingIndex + YbDealPostMovingIndexBase;
            return (uint)slotIndex < YbDealPostMovingIndexCount;
        }

        slotIndex = -1;
        return false;
    }

    public static bool TryGetStallSlotFromMovingIndex(int movingIndex, out int slotIndex)
    {
        slotIndex = movingIndex - StallMovingIndexOffset;
        if ((uint)slotIndex < StallMovingIndexCount)
            return true;

        slotIndex = -1;
        return false;
    }

    public static bool TryGetHeroBagSlotFromMovingIndex(int movingIndex, int heroBagSize, out int slotIndex)
    {
        slotIndex = movingIndex - HeroMovingIndexOffset;
        if ((uint)slotIndex < (uint)GetHeroBagMovingLimit(heroBagSize))
            return true;

        slotIndex = -1;
        return false;
    }

    public static bool IsMainBagMovingIndex(int movingIndex) =>
        (uint)movingIndex < Grobal2.MAXBAGITEM;

    public static bool IsHeroBagMovingIndex(int movingIndex) =>
        TryGetHeroBagSlotFromMovingIndex(movingIndex, heroBagSize: 0, out _);

    public static bool IsStallMovingIndex(int movingIndex) =>
        TryGetStallSlotFromMovingIndex(movingIndex, out _);

    public static bool IsDetectMovingIndex(int movingIndex) =>
        movingIndex == DetectMovingItemIndex;

    public static LegacyMovingItemCancelRestoreDecision ResolveCancelRestore(
        int movingIndex,
        int heroBagSize = 0)
    {
        if (TryGetDealSlotFromMovingIndex(movingIndex, out int dealSlot))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.Deal, dealSlot);

        if (TryGetYbDealPostSlotFromMovingIndex(movingIndex, out int ybDealPostSlot))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.YbDealPost, ybDealPostSlot);

        if (movingIndex < 0)
        {
            if (LegacyStateWindowRules.TryGetUseSlotFromMovingIndex(movingIndex, hero: false, out int useSlot))
                return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.PlayerUseItem, useSlot);

            if (LegacyStateWindowRules.TryGetUseSlotFromMovingIndex(movingIndex, hero: true, out int heroUseSlot))
                return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.HeroUseItem, heroUseSlot);

            return default;
        }

        if (IsDetectMovingIndex(movingIndex))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.Detect, 0);

        if (TryGetStallSlotFromMovingIndex(movingIndex, out int stallSlot))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.Stall, stallSlot);

        if (IsMainBagMovingIndex(movingIndex))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.Bag, movingIndex);

        if (TryGetHeroBagSlotFromMovingIndex(movingIndex, heroBagSize, out int heroBagSlot))
            return new LegacyMovingItemCancelRestoreDecision(LegacyMovingItemCancelRestoreTarget.HeroBag, heroBagSlot);

        return default;
    }

    private static int GetHeroBagMovingLimit(int heroBagSize)
    {
        int fallbackLimit = Math.Max(0, Grobal2.MAXBAGITEM - 6);
        return heroBagSize >= 10
            ? Math.Min(heroBagSize, fallbackLimit)
            : fallbackLimit;
    }
}
