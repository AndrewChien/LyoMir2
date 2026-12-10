using MirClient.Core.LegacyUi;
using MirClient.Core.World;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyBottomBeltUseTrigger
{
    KeyboardShortcut,
    MouseDoubleClick
}

public enum LegacyBottomBeltUseAction
{
    None,
    Eat,
    DismantleOne,
    TakeOn,
    OpenBox,
    AutoPlaceBuildAcus
}

public enum LegacyBottomBeltClickAction
{
    None,
    PickUp,
    PlaceOrSwapMainBag,
    SendHeroBagToMasterBag
}

public readonly record struct LegacyBottomBeltUseDecision(
    LegacyBottomBeltUseAction Action,
    int SlotIndex);

public static class LegacyBottomBeltUseRules
{
    public const long ButtonClickInvMs = MirLegacyButton.DefaultClickThrottleMs;
    public const long MouseDoubleClickWindowMs = 450;

    public const int UnknownMovingIndex = int.MinValue;
    public const int HeroBagMovingIndexOffset = LegacyStateWindowRules.HeroMovingIndexOffset;
    public const int StorageMovingIndexOffset = HeroBagMovingIndexOffset + 500;
    public const int StallMovingIndexOffset = StorageMovingIndexOffset + 50;
    public const int StallMovingIndexCount = 10;
    public const int DetectMovingIndex = StallMovingIndexOffset + StallMovingIndexCount + 1;
    public const int YbDealDiamondMovingIndex = -97;
    public const int YbDealGoldMovingIndex = -98;

    public static bool IsBeltSlot(int slotIndex) =>
        (uint)slotIndex < LegacyBottomBeltTextRules.SlotCount;

    public static bool IsButtonClickThrottled(long clickInvMs, long nowMs) =>
        nowMs - clickInvMs <= ButtonClickInvMs;

    public static bool ShouldKeepCapturedSlotPressed(int capturedSlot, int hitSlot) =>
        IsBeltSlot(capturedSlot) && capturedSlot == hitSlot;

    public static bool ShouldTriggerCapturedSlot(int capturedSlot, int pressedSlot, int releaseSlot) =>
        IsBeltSlot(capturedSlot) &&
        pressedSlot == capturedSlot &&
        releaseSlot == capturedSlot;

    public static bool ShouldTreatAsDoubleClick(int slotIndex, int lastSlotIndex, long lastClickMs, long nowMs) =>
        IsBeltSlot(slotIndex) &&
        slotIndex == lastSlotIndex &&
        nowMs - lastClickMs <= MouseDoubleClickWindowMs;

    public static int GetBagMovingIndex(int bagSlotIndex, bool hero) =>
        hero ? bagSlotIndex + HeroBagMovingIndexOffset : bagSlotIndex;

    public static LegacyBottomBeltClickAction ResolveSingleClickAction(
        int slotIndex,
        bool movingActive,
        bool targetHasItem,
        int movingIndex,
        ClientItem movingItem,
        bool hasLiveHero)
    {
        if (!IsBeltSlot(slotIndex))
            return LegacyBottomBeltClickAction.None;

        if (!movingActive)
            return targetHasItem ? LegacyBottomBeltClickAction.PickUp : LegacyBottomBeltClickAction.None;

        if (!CanMovingItemEnterBottomBelt(movingIndex, movingItem))
            return LegacyBottomBeltClickAction.None;

        if (IsHeroBagMovingIndex(movingIndex))
            return hasLiveHero
                ? LegacyBottomBeltClickAction.SendHeroBagToMasterBag
                : LegacyBottomBeltClickAction.None;

        return LegacyBottomBeltClickAction.PlaceOrSwapMainBag;
    }

    public static bool CanMovingItemEnterBottomBelt(int movingIndex, ClientItem movingItem) =>
        HasLegacyItemName(movingItem) &&
        movingItem.S.StdMode <= 3 &&
        !IsBlockedMovingSourceForBottomBelt(movingIndex);

    public static bool IsBlockedMovingSourceForBottomBelt(int movingIndex) =>
        movingIndex == UnknownMovingIndex ||
        movingIndex == DetectMovingIndex ||
        IsStallMovingIndex(movingIndex) ||
        movingIndex is YbDealDiamondMovingIndex or YbDealGoldMovingIndex ||
        LegacyStateWindowRules.TryGetUseSlotFromMovingIndex(movingIndex, hero: true, out _);

    public static bool IsHeroBagMovingIndex(int movingIndex) =>
        movingIndex >= HeroBagMovingIndexOffset &&
        movingIndex < StorageMovingIndexOffset;

    public static bool IsStallMovingIndex(int movingIndex) =>
        movingIndex >= StallMovingIndexOffset &&
        movingIndex < StallMovingIndexOffset + StallMovingIndexCount;

    public static bool ShouldMouseDoubleClickInvokeEatItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.StdMode <= 4 || item.S.StdMode == 31);

    public static bool IsDirectMainMovingEatItem(ClientItem item) =>
        LegacyEatItemRules.IsDirectMainMovingEatItem(item);

    public static LegacyBottomBeltUseAction ResolveMainMovingUseAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        if (!HasLegacyItemName(item))
            return LegacyBottomBeltUseAction.None;

        if (IsDirectMainMovingEatItem(item))
            return LegacyBottomBeltUseAction.Eat;

        if (ShouldDismantleOne(item))
            return LegacyBottomBeltUseAction.DismantleOne;

        if (IsLegacyBoxItem(item))
            return LegacyBottomBeltUseAction.OpenBox;

        bool takeOnPosToggle = true;
        return EquipSlotResolver.TryResolveTakeOnSlot(item, useItems, ref takeOnPosToggle, out _)
            ? LegacyBottomBeltUseAction.TakeOn
            : LegacyBottomBeltUseAction.None;
    }

    public static bool TryResolveItemUse(
        LegacyBottomBeltUseTrigger trigger,
        int slotIndex,
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems,
        out LegacyBottomBeltUseDecision decision)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        decision = default;

        if (!IsBeltSlot(slotIndex) || !HasLegacyItemName(item))
            return false;

        if (trigger == LegacyBottomBeltUseTrigger.MouseDoubleClick &&
            !ShouldMouseDoubleClickInvokeEatItem(item))
        {
            return false;
        }

        if (item.S.NeedIdentify >= 4)
            return false;

        LegacyBottomBeltUseAction action = ResolveEatItemAction(item, useItems);
        if (action == LegacyBottomBeltUseAction.None)
            return false;

        decision = new LegacyBottomBeltUseDecision(action, slotIndex);
        return true;
    }

    public static LegacyBottomBeltUseAction ResolveEatItemAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        if (!HasLegacyItemName(item) || item.S.NeedIdentify >= 4)
            return LegacyBottomBeltUseAction.None;

        if (IsDirectMainBagEatItem(item))
            return LegacyBottomBeltUseAction.Eat;

        if (ShouldDismantleOne(item))
            return LegacyBottomBeltUseAction.DismantleOne;

        if (IsLegacyBoxItem(item))
            return LegacyBottomBeltUseAction.OpenBox;

        bool takeOnPosToggle = true;
        return EquipSlotResolver.TryResolveTakeOnSlot(item, useItems, ref takeOnPosToggle, out _)
            ? LegacyBottomBeltUseAction.TakeOn
            : LegacyBottomBeltUseAction.None;
    }

    public static bool IsDirectMainBagEatItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.StdMode <= 3 || item.S.StdMode == 31);

    public static bool NeedsMainPracticeBookConfirm(ClientItem item) =>
        HasLegacyItemName(item) &&
        item.S.StdMode == 4 &&
        item.S.Shape < 50;

    public static string FormatMainPracticeBookConfirm(string itemName) =>
        $"是否确认开始练习 \"{itemName}\"？";

    public static bool ShouldDismantleOne(ClientItem item) =>
        HasLegacyItemName(item) &&
        item.S.Overlap >= 1 &&
        item.Dura > 1;

    public static bool IsLegacyBoxItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        item.S.StdMode == 46 &&
        item.S.Shape is >= 2 and <= 6;

    private static bool HasLegacyItemName(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString);
}
