using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public static class AutoPlayReturnTownRules
{
    public static readonly string[] ReturnItemNames =
    {
        "回城卷",
        "回城卷包",
        "盟重传送石",
        "比奇传送石"
    };

    public static AutoPlayReturnTownDecision Evaluate(
        ReadOnlySpan<ClientItem> bagSlots,
        bool returnWhenHpDrugEmpty,
        bool returnWhenMpDrugEmpty,
        bool returnWhenBujukEmpty,
        bool returnWhenBagFull)
    {
        if (returnWhenHpDrugEmpty && !HasHpDrug(bagSlots))
            return AutoPlayReturnTownDecision.Return(AutoPlayReturnTownReason.HpDrugEmpty);

        if (returnWhenMpDrugEmpty && !HasMpDrug(bagSlots))
            return AutoPlayReturnTownDecision.Return(AutoPlayReturnTownReason.MpDrugEmpty);

        if (returnWhenBagFull && IsLegacyBagFull(bagSlots))
            return AutoPlayReturnTownDecision.Return(AutoPlayReturnTownReason.BagFull);

        if (returnWhenBujukEmpty)
        {
            if (!HasStdMode25NameContaining(bagSlots, "符"))
                return AutoPlayReturnTownDecision.Return(AutoPlayReturnTownReason.BujukEmpty);

            if (!HasStdMode25NameContaining(bagSlots, "药"))
                return AutoPlayReturnTownDecision.Return(AutoPlayReturnTownReason.PoisonEmpty);
        }

        return AutoPlayReturnTownDecision.Continue;
    }

    public static bool TryFindReturnItem(ReadOnlySpan<ClientItem> bagSlots, out AutoPlayReturnTownItem result)
    {
        foreach (string itemName in ReturnItemNames)
        {
            for (int i = 0; i < bagSlots.Length; i++)
            {
                ClientItem item = bagSlots[i];
                if (item.MakeIndex == 0 || item.S.NeedIdentify >= 4)
                    continue;

                if (!string.Equals(item.NameString, itemName, StringComparison.Ordinal))
                    continue;

                result = new AutoPlayReturnTownItem(i, item, itemName);
                return true;
            }
        }

        result = default;
        return false;
    }

    private static bool HasHpDrug(ReadOnlySpan<ClientItem> bagSlots)
    {
        foreach (ClientItem item in bagSlots)
        {
            if (item.MakeIndex != 0 &&
                item.S.StdMode == 0 &&
                item.S.AC > 0 &&
                !string.IsNullOrWhiteSpace(item.NameString))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasMpDrug(ReadOnlySpan<ClientItem> bagSlots)
    {
        foreach (ClientItem item in bagSlots)
        {
            if (item.MakeIndex != 0 &&
                item.S.StdMode == 0 &&
                item.S.MAC > 0 &&
                !string.IsNullOrWhiteSpace(item.NameString))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsLegacyBagFull(ReadOnlySpan<ClientItem> bagSlots)
    {
        int limit = Math.Min(46, bagSlots.Length);
        for (int i = 0; i < limit; i++)
        {
            if (bagSlots[i].MakeIndex == 0 || string.IsNullOrWhiteSpace(bagSlots[i].NameString))
                return false;
        }

        return true;
    }

    private static bool HasStdMode25NameContaining(ReadOnlySpan<ClientItem> bagSlots, string needle)
    {
        foreach (ClientItem item in bagSlots)
        {
            string name = item.NameString;
            if (item.MakeIndex != 0 &&
                item.S.StdMode == 25 &&
                name.Length > 0 &&
                name.Contains(needle, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}

public enum AutoPlayReturnTownReason
{
    None = 0,
    HpDrugEmpty = 1,
    MpDrugEmpty = 2,
    BagFull = 3,
    BujukEmpty = 4,
    PoisonEmpty = 5
}

public readonly record struct AutoPlayReturnTownDecision(bool ShouldReturn, AutoPlayReturnTownReason Reason)
{
    public static AutoPlayReturnTownDecision Continue => new(false, AutoPlayReturnTownReason.None);

    public static AutoPlayReturnTownDecision Return(AutoPlayReturnTownReason reason) => new(true, reason);
}

public readonly record struct AutoPlayReturnTownItem(int SlotIndex, ClientItem Item, string Name);

public enum AutoPlayReturnTownPendingClearReason
{
    None = 0,
    EatOk = 1,
    EatFail = 2,
    Struck = 3,
    Death = 4,
    MapChange = 5,
    MoveFail = 6,
    Reconnect = 7
}

public readonly record struct AutoPlayReturnTownPending(int MakeIndex, int SlotIndex, string ItemName, long StartedMs);

public sealed class AutoPlayReturnTownPendingTracker
{
    private AutoPlayReturnTownPending _pending;

    public bool IsPending => _pending.MakeIndex != 0;

    public AutoPlayReturnTownPending Pending => _pending;

    public void Mark(AutoPlayReturnTownItem item, long nowMs)
    {
        if (item.Item.MakeIndex == 0)
            return;

        _pending = new AutoPlayReturnTownPending(
            item.Item.MakeIndex,
            item.SlotIndex,
            item.Name,
            nowMs);
    }

    public bool TryClear(AutoPlayReturnTownPendingClearReason reason, out AutoPlayReturnTownPending pending)
    {
        pending = default;
        if (!IsPending || reason == AutoPlayReturnTownPendingClearReason.None)
            return false;

        pending = _pending;
        _pending = default;
        return true;
    }

    public bool TryClearEatOk(bool hero, int recog, out AutoPlayReturnTownPending pending)
    {
        pending = default;
        if (hero || recog == 0 || !IsPending)
            return false;

        return TryClear(AutoPlayReturnTownPendingClearReason.EatOk, out pending);
    }

    public bool TryClearEatFail(bool hero, int recog, out AutoPlayReturnTownPending pending)
    {
        pending = default;
        if (hero || !IsPending || recog != _pending.MakeIndex)
            return false;

        return TryClear(AutoPlayReturnTownPendingClearReason.EatFail, out pending);
    }
}
