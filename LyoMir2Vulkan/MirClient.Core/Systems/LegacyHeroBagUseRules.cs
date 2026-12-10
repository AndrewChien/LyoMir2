using MirClient.Core.World;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyHeroBagUseBlockReason
{
    None,
    MissingItem,
    OutOfRangeSlot,
    UnsupportedItem,
    NoLegacyUseAction,
    BlockedItemType,
    NoActor,
    NoHero,
    HeroDead,
    MapMoving,
    ServerChanging,
    ActionLocked,
    EatPending,
    UseItemPending
}

public readonly record struct LegacyHeroBagUseContext(
    bool HasActor,
    bool HasHero,
    bool HeroDead,
    bool MapMoving,
    bool ServerChanging,
    bool ActionUnlocked,
    bool EatPendingActive,
    bool UseItemPendingActive)
{
    public static LegacyHeroBagUseContext Ready { get; } = new(
        HasActor: true,
        HasHero: true,
        HeroDead: false,
        MapMoving: false,
        ServerChanging: false,
        ActionUnlocked: true,
        EatPendingActive: false,
        UseItemPendingActive: false);
}

public static class LegacyHeroBagUseRules
{
    public const int ReservedTailSlots = 6;
    public const int HeroSpecialEatStdMode = 42;

    public static int GetUsableHeroBagSlotLimit(int slotCount, int heroBagSize)
    {
        int limit = Math.Max(0, slotCount - ReservedTailSlots);
        if (heroBagSize >= 10)
            limit = Math.Min(heroBagSize, limit);

        return limit;
    }

    public static bool IsUsableHeroBagSlot(int slotIndex, int slotCount, int heroBagSize) =>
        (uint)slotIndex < (uint)GetUsableHeroBagSlotLimit(slotCount, heroBagSize);

    public static bool TryResolveHeroBagSlotUse(
        int slotIndex,
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> heroUseItems,
        int slotCount,
        int heroBagSize,
        out LegacyBottomBeltUseDecision decision)
    {
        return TryResolveHeroBagSlotUse(
            slotIndex,
            item,
            heroUseItems,
            slotCount,
            heroBagSize,
            LegacyHeroBagUseContext.Ready,
            out decision,
            out _);
    }

    public static bool TryResolveHeroBagSlotUse(
        int slotIndex,
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> heroUseItems,
        int slotCount,
        int heroBagSize,
        LegacyHeroBagUseContext context,
        out LegacyBottomBeltUseDecision decision,
        out LegacyHeroBagUseBlockReason blockReason)
    {
        ArgumentNullException.ThrowIfNull(heroUseItems);

        decision = default;

        if (!IsUsableHeroBagSlot(slotIndex, slotCount, heroBagSize))
        {
            blockReason = LegacyHeroBagUseBlockReason.OutOfRangeSlot;
            return false;
        }

        if (!HasLegacyItemName(item))
        {
            blockReason = LegacyHeroBagUseBlockReason.MissingItem;
            return false;
        }

        if (ShouldBlockHeroBagUseItemType(item))
        {
            blockReason = LegacyHeroBagUseBlockReason.BlockedItemType;
            return false;
        }

        LegacyBottomBeltUseAction action = ResolveHeroBagSlotUseAction(item, heroUseItems);
        if (action == LegacyBottomBeltUseAction.None)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoLegacyUseAction;
            return false;
        }

        if (!CanBeginHeroUse(action, context, out blockReason))
            return false;

        decision = new LegacyBottomBeltUseDecision(action, slotIndex);
        blockReason = LegacyHeroBagUseBlockReason.None;
        return true;
    }

    public static bool TryResolveHeroMovingUse(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> heroUseItems,
        LegacyHeroBagUseContext context,
        out LegacyBottomBeltUseAction action,
        out LegacyHeroBagUseBlockReason blockReason)
    {
        ArgumentNullException.ThrowIfNull(heroUseItems);

        action = LegacyBottomBeltUseAction.None;
        if (!HasLegacyItemName(item))
        {
            blockReason = LegacyHeroBagUseBlockReason.MissingItem;
            return false;
        }

        if (ShouldBlockHeroBagUseItemType(item))
        {
            blockReason = LegacyHeroBagUseBlockReason.BlockedItemType;
            return false;
        }

        action = ResolveHeroMovingUseAction(item, heroUseItems);
        if (action == LegacyBottomBeltUseAction.None)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoLegacyUseAction;
            return false;
        }

        if (!CanBeginHeroUse(action, context, out blockReason))
            return false;

        blockReason = LegacyHeroBagUseBlockReason.None;
        return true;
    }

    public static bool CanInteractWithHeroBag(
        LegacyHeroBagUseContext context,
        out LegacyHeroBagUseBlockReason blockReason)
    {
        if (!context.HasActor)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoActor;
            return false;
        }

        if (!context.HasHero)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoHero;
            return false;
        }

        if (context.HeroDead)
        {
            blockReason = LegacyHeroBagUseBlockReason.HeroDead;
            return false;
        }

        blockReason = LegacyHeroBagUseBlockReason.None;
        return true;
    }

    public static LegacyBottomBeltUseAction ResolveHeroBagSlotUseAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> heroUseItems)
    {
        ArgumentNullException.ThrowIfNull(heroUseItems);

        if (!HasLegacyItemName(item))
            return LegacyBottomBeltUseAction.None;

        if (IsDirectHeroBagEatItem(item))
            return LegacyBottomBeltUseAction.Eat;

        bool takeOnPosToggle = true;
        if (EquipSlotResolver.TryResolveTakeOnSlot(item, heroUseItems, ref takeOnPosToggle, out _))
            return LegacyBottomBeltUseAction.TakeOn;

        return LegacyBottomBeltUseRules.ShouldDismantleOne(item)
            ? LegacyBottomBeltUseAction.DismantleOne
            : LegacyBottomBeltUseAction.None;
    }

    public static LegacyBottomBeltUseAction ResolveHeroMovingUseAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> heroUseItems)
    {
        ArgumentNullException.ThrowIfNull(heroUseItems);

        if (!HasLegacyItemName(item))
            return LegacyBottomBeltUseAction.None;

        if (IsDirectHeroMovingEatItem(item))
            return LegacyBottomBeltUseAction.Eat;

        bool takeOnPosToggle = true;
        if (EquipSlotResolver.TryResolveTakeOnSlot(item, heroUseItems, ref takeOnPosToggle, out _))
            return LegacyBottomBeltUseAction.TakeOn;

        return LegacyBottomBeltUseRules.ShouldDismantleOne(item)
            ? LegacyBottomBeltUseAction.DismantleOne
            : LegacyBottomBeltUseAction.None;
    }

    public static bool IsDirectHeroBagEatItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.StdMode <= 3 || item.S.StdMode == LegacyBottomBeltAutoSupplyRules.AutoUnbindPackageStdMode);

    public static bool IsDirectHeroMovingEatItem(ClientItem item) =>
        HasLegacyItemName(item) &&
        (item.S.StdMode <= 4 ||
         item.S.StdMode == LegacyBottomBeltAutoSupplyRules.AutoUnbindPackageStdMode ||
         item.S.StdMode == HeroSpecialEatStdMode);

    public static bool ShouldBlockHeroBagUseItemType(ClientItem item)
    {
        if (!HasLegacyItemName(item))
            return false;

        return IsBlockedStdMode3HeroUse(item) || IsBlockedStdMode31HeroUse(item);
    }

    public static bool IsBlockedStdMode3HeroUse(ClientItem item) =>
        item.S.StdMode == 3 && item.S.Shape is 1 or 2 or 3 or 5 or 11;

    public static bool IsBlockedStdMode31HeroUse(ClientItem item) =>
        item.S.StdMode == LegacyBottomBeltAutoSupplyRules.AutoUnbindPackageStdMode &&
        item.S.AniCount > 3;

    public static bool NeedsHeroPracticeBookConfirm(ClientItem item) =>
        HasLegacyItemName(item) &&
        item.S.StdMode == 4 &&
        item.S.Shape < 50;

    public static string FormatHeroPracticeBookConfirm(string heroName, string itemName) =>
        $"英雄[{heroName}]是否确认开始练习 \"{itemName}\"？";

    public static ushort GetHeroEatParam(ClientItem item) =>
        item.S.StdMode == HeroSpecialEatStdMode ? (ushort)1 : (ushort)0;

    public static bool CanBeginHeroUse(
        LegacyBottomBeltUseAction action,
        LegacyHeroBagUseContext context,
        out LegacyHeroBagUseBlockReason blockReason)
    {
        if (action == LegacyBottomBeltUseAction.None)
        {
            blockReason = LegacyHeroBagUseBlockReason.MissingItem;
            return false;
        }

        if (!context.HasActor)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoActor;
            return false;
        }

        if (!context.HasHero)
        {
            blockReason = LegacyHeroBagUseBlockReason.NoHero;
            return false;
        }

        if (context.HeroDead)
        {
            blockReason = LegacyHeroBagUseBlockReason.HeroDead;
            return false;
        }

        if (context.MapMoving)
        {
            blockReason = LegacyHeroBagUseBlockReason.MapMoving;
            return false;
        }

        if (context.ServerChanging)
        {
            blockReason = LegacyHeroBagUseBlockReason.ServerChanging;
            return false;
        }

        if (!context.ActionUnlocked)
        {
            blockReason = LegacyHeroBagUseBlockReason.ActionLocked;
            return false;
        }

        if (context.EatPendingActive)
        {
            blockReason = LegacyHeroBagUseBlockReason.EatPending;
            return false;
        }

        if (action == LegacyBottomBeltUseAction.TakeOn && context.UseItemPendingActive)
        {
            blockReason = LegacyHeroBagUseBlockReason.UseItemPending;
            return false;
        }

        blockReason = LegacyHeroBagUseBlockReason.None;
        return true;
    }

    public static string FormatBlockReason(LegacyHeroBagUseBlockReason reason) => reason switch
    {
        LegacyHeroBagUseBlockReason.None => "none",
        LegacyHeroBagUseBlockReason.MissingItem => "missing-item",
        LegacyHeroBagUseBlockReason.OutOfRangeSlot => "out-of-range-slot",
        LegacyHeroBagUseBlockReason.UnsupportedItem => "unsupported-item",
        LegacyHeroBagUseBlockReason.NoLegacyUseAction => "no-legacy-use-action",
        LegacyHeroBagUseBlockReason.BlockedItemType => "blocked-item-type",
        LegacyHeroBagUseBlockReason.NoActor => "no-actor",
        LegacyHeroBagUseBlockReason.NoHero => "no-hero",
        LegacyHeroBagUseBlockReason.HeroDead => "hero-dead",
        LegacyHeroBagUseBlockReason.MapMoving => "map-moving",
        LegacyHeroBagUseBlockReason.ServerChanging => "server-changing",
        LegacyHeroBagUseBlockReason.ActionLocked => "action-locked",
        LegacyHeroBagUseBlockReason.EatPending => "eat-pending",
        LegacyHeroBagUseBlockReason.UseItemPending => "use-item-pending",
        _ => reason.ToString()
    };

    private static bool HasLegacyItemName(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString);
}
