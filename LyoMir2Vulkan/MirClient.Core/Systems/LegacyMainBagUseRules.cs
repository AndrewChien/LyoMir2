using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public enum LegacyMainBagUseBlockReason
{
    None,
    MissingItem,
    UnsupportedItem,
    NoLegacyUseAction,
    BeltDoubleClickItemType,
    StallOrUnidentified,
    NoActor,
    ActorDead,
    MapMoving,
    ServerChanging,
    ActionLocked,
    EatPending,
    UseItemPending,
    JobMismatch,
    LevelTooLow,
    AttackTooLow,
    MagicTooLow,
    TaoismTooLow,
    InnerPowerTooLow
}

public readonly record struct LegacyMainBagUseContext(
    bool HasActor,
    bool ActorDead,
    bool MapMoving,
    bool ServerChanging,
    bool ActionUnlocked,
    bool EatPendingActive,
    bool UseItemPendingActive,
    Ability Ability,
    int Job,
    int InnerPowerLevel,
    bool BuildAcusWindowAccepting = false);

public static class LegacyMainBagUseRules
{
    public static bool TryResolveSlotUse(
        LegacyBottomBeltUseTrigger trigger,
        int slotIndex,
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems,
        LegacyMainBagUseContext context,
        out LegacyBottomBeltUseDecision decision,
        out LegacyMainBagUseBlockReason blockReason)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        decision = default;

        if (slotIndex < 0 || !HasLegacyItemName(item))
        {
            blockReason = LegacyMainBagUseBlockReason.MissingItem;
            return false;
        }

        if (trigger == LegacyBottomBeltUseTrigger.MouseDoubleClick &&
            !LegacyBottomBeltUseRules.ShouldMouseDoubleClickInvokeEatItem(item))
        {
            blockReason = LegacyMainBagUseBlockReason.BeltDoubleClickItemType;
            return false;
        }

        if (item.S.NeedIdentify >= 4)
        {
            blockReason = LegacyMainBagUseBlockReason.StallOrUnidentified;
            return false;
        }

        LegacyBottomBeltUseAction action = ResolveMainBagSlotUseAction(
            item,
            useItems,
            context.BuildAcusWindowAccepting);
        if (action == LegacyBottomBeltUseAction.None)
        {
            blockReason = LegacyMainBagUseBlockReason.NoLegacyUseAction;
            return false;
        }

        if (!CanBeginUse(item, action, context, out blockReason))
            return false;

        decision = new LegacyBottomBeltUseDecision(action, slotIndex);
        blockReason = LegacyMainBagUseBlockReason.None;
        return true;
    }

    public static bool TryResolveMovingUse(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems,
        LegacyMainBagUseContext context,
        out LegacyBottomBeltUseAction action,
        out LegacyMainBagUseBlockReason blockReason)
    {
        ArgumentNullException.ThrowIfNull(useItems);

        action = ResolveMainMovingUseAction(
            item,
            useItems,
            context.BuildAcusWindowAccepting);
        if (action == LegacyBottomBeltUseAction.None)
        {
            blockReason = HasLegacyItemName(item)
                ? LegacyMainBagUseBlockReason.NoLegacyUseAction
                : LegacyMainBagUseBlockReason.MissingItem;
            return false;
        }

        if (!CanBeginUse(item, action, context, out blockReason))
            return false;

        blockReason = LegacyMainBagUseBlockReason.None;
        return true;
    }

    public static bool CanBeginUse(
        ClientItem item,
        LegacyBottomBeltUseAction action,
        LegacyMainBagUseContext context,
        out LegacyMainBagUseBlockReason blockReason)
    {
        if (!HasLegacyItemName(item) || action == LegacyBottomBeltUseAction.None)
        {
            blockReason = LegacyMainBagUseBlockReason.MissingItem;
            return false;
        }

        if (!context.HasActor)
        {
            blockReason = LegacyMainBagUseBlockReason.NoActor;
            return false;
        }

        if (context.ActorDead)
        {
            blockReason = LegacyMainBagUseBlockReason.ActorDead;
            return false;
        }

        if (context.MapMoving)
        {
            blockReason = LegacyMainBagUseBlockReason.MapMoving;
            return false;
        }

        if (context.ServerChanging)
        {
            blockReason = LegacyMainBagUseBlockReason.ServerChanging;
            return false;
        }

        if (!context.ActionUnlocked)
        {
            blockReason = LegacyMainBagUseBlockReason.ActionLocked;
            return false;
        }

        if (context.EatPendingActive)
        {
            blockReason = LegacyMainBagUseBlockReason.EatPending;
            return false;
        }

        if (action == LegacyBottomBeltUseAction.TakeOn && context.UseItemPendingActive)
        {
            blockReason = LegacyMainBagUseBlockReason.UseItemPending;
            return false;
        }

        if (action != LegacyBottomBeltUseAction.AutoPlaceBuildAcus &&
            !CanSatisfyUseRequirements(item, context, out blockReason))
        {
            return false;
        }

        blockReason = LegacyMainBagUseBlockReason.None;
        return true;
    }

    public static bool CanSatisfyUseRequirements(
        ClientItem item,
        LegacyMainBagUseContext context,
        out LegacyMainBagUseBlockReason blockReason)
    {
        blockReason = LegacyMainBagUseBlockReason.None;

        if (!HasLegacyItemName(item))
        {
            blockReason = LegacyMainBagUseBlockReason.MissingItem;
            return false;
        }

        if (item.S.StdMode == 4)
            return CanSatisfyPracticeBookRequirement(item, context, out blockReason);

        if (!IsEquipmentRequirementCandidate(item.S.StdMode))
            return true;

        return item.S.Need switch
        {
            0 => CheckAtLeast(context.Ability.Level, item.S.NeedLevel, LegacyMainBagUseBlockReason.LevelTooLow, out blockReason),
            1 => CheckAtLeast(HiWord(context.Ability.DC), item.S.NeedLevel, LegacyMainBagUseBlockReason.AttackTooLow, out blockReason),
            2 => CheckAtLeast(HiWord(context.Ability.MC), item.S.NeedLevel, LegacyMainBagUseBlockReason.MagicTooLow, out blockReason),
            3 => CheckAtLeast(HiWord(context.Ability.SC), item.S.NeedLevel, LegacyMainBagUseBlockReason.TaoismTooLow, out blockReason),
            _ => true
        };
    }

    public static string FormatBlockReason(LegacyMainBagUseBlockReason reason) => reason switch
    {
        LegacyMainBagUseBlockReason.None => "none",
        LegacyMainBagUseBlockReason.MissingItem => "missing-item",
        LegacyMainBagUseBlockReason.UnsupportedItem => "unsupported-item",
        LegacyMainBagUseBlockReason.NoLegacyUseAction => "no-legacy-use-action",
        LegacyMainBagUseBlockReason.BeltDoubleClickItemType => "belt-double-click-item-type",
        LegacyMainBagUseBlockReason.StallOrUnidentified => "stall-or-unidentified",
        LegacyMainBagUseBlockReason.NoActor => "no-actor",
        LegacyMainBagUseBlockReason.ActorDead => "actor-dead",
        LegacyMainBagUseBlockReason.MapMoving => "map-moving",
        LegacyMainBagUseBlockReason.ServerChanging => "server-changing",
        LegacyMainBagUseBlockReason.ActionLocked => "action-locked",
        LegacyMainBagUseBlockReason.EatPending => "eat-pending",
        LegacyMainBagUseBlockReason.UseItemPending => "use-item-pending",
        LegacyMainBagUseBlockReason.JobMismatch => "job-mismatch",
        LegacyMainBagUseBlockReason.LevelTooLow => "level-too-low",
        LegacyMainBagUseBlockReason.AttackTooLow => "attack-too-low",
        LegacyMainBagUseBlockReason.MagicTooLow => "magic-too-low",
        LegacyMainBagUseBlockReason.TaoismTooLow => "taoism-too-low",
        LegacyMainBagUseBlockReason.InnerPowerTooLow => "inner-power-too-low",
        _ => reason.ToString()
    };

    private static LegacyBottomBeltUseAction ResolveMainBagSlotUseAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems,
        bool buildAcusWindowAccepting)
    {
        LegacyBottomBeltUseAction action = LegacyBottomBeltUseRules.ResolveEatItemAction(item, useItems);
        if (action != LegacyBottomBeltUseAction.None)
            return action;

        return buildAcusWindowAccepting && LegacyBuildAcusRules.CanDirectBagItemEnterBuildAcus(item)
            ? LegacyBottomBeltUseAction.AutoPlaceBuildAcus
            : LegacyBottomBeltUseAction.None;
    }

    private static LegacyBottomBeltUseAction ResolveMainMovingUseAction(
        ClientItem item,
        IReadOnlyDictionary<int, ClientItem> useItems,
        bool buildAcusWindowAccepting)
    {
        LegacyBottomBeltUseAction action = LegacyBottomBeltUseRules.ResolveMainMovingUseAction(item, useItems);
        if (action != LegacyBottomBeltUseAction.None)
            return action;

        return buildAcusWindowAccepting && LegacyBuildAcusRules.CanDirectBagItemEnterBuildAcus(item)
            ? LegacyBottomBeltUseAction.AutoPlaceBuildAcus
            : LegacyBottomBeltUseAction.None;
    }

    private static bool CanSatisfyPracticeBookRequirement(
        ClientItem item,
        LegacyMainBagUseContext context,
        out LegacyMainBagUseBlockReason blockReason)
    {
        int required = item.S.DuraMax;
        switch (item.S.Shape)
        {
            case 0:
            case 1:
            case 2:
                if (context.Job != item.S.Shape)
                {
                    blockReason = LegacyMainBagUseBlockReason.JobMismatch;
                    return false;
                }

                return CheckAtLeast(context.Ability.Level, required, LegacyMainBagUseBlockReason.LevelTooLow, out blockReason);

            case 3:
                blockReason = LegacyMainBagUseBlockReason.JobMismatch;
                return false;

            case 4:
                return CheckAtLeast(context.InnerPowerLevel, required, LegacyMainBagUseBlockReason.InnerPowerTooLow, out blockReason);

            case 99:
                return item.S.AniCount == 1
                    ? CheckAtLeast(context.InnerPowerLevel, required, LegacyMainBagUseBlockReason.InnerPowerTooLow, out blockReason)
                    : CheckAtLeast(context.Ability.Level, required, LegacyMainBagUseBlockReason.LevelTooLow, out blockReason);

            default:
                blockReason = LegacyMainBagUseBlockReason.None;
                return true;
        }
    }

    private static bool CheckAtLeast(
        int current,
        int required,
        LegacyMainBagUseBlockReason reason,
        out LegacyMainBagUseBlockReason blockReason)
    {
        if (current >= required)
        {
            blockReason = LegacyMainBagUseBlockReason.None;
            return true;
        }

        blockReason = reason;
        return false;
    }

    private static bool IsEquipmentRequirementCandidate(int stdMode) =>
        stdMode is 5 or 6 or >= 10 and <= 30 or >= 41 and <= 50 or 51 or 52 or 53 or 54 or 62 or 63 or 64;

    private static int HiWord(int value) => (value >> 16) & 0xFFFF;

    private static bool HasLegacyItemName(ClientItem item) =>
        item.MakeIndex != 0 &&
        !string.IsNullOrWhiteSpace(item.NameString);
}
