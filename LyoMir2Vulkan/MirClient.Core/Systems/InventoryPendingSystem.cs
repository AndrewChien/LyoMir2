using System.Runtime.InteropServices;
using MirClient.Core.Messages;
using MirClient.Core.World;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class InventoryPendingSystem
{
    public const long DefaultTimeoutMs = 10_000;
    public const long EatPendingTimeoutMs = 5_000;

    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private bool _useItemPending;
    private long _useItemSinceMs;
    private int _useItemMakeIndex;
    private int _useItemWhere = -1;
    private bool _useItemHero;
    private bool _useItemTakeOff;
    private ClientItem _useItemItem;

    private bool _eatPending;
    private long _eatSinceMs;
    private bool _eatHero;
    private int _eatSlotIndex = -1;
    private bool _eatAutoSupply;
    private ClientItem _eatItem;

    private bool _dropPending;
    private long _dropSinceMs;
    private int _dropMakeIndex;
    private bool _dropHero;
    private ClientItem _dropItem;
    private int _dropSourceIndex;
    private bool _dropDropsEntireStack = true;

    private bool _heroBagExchangePending;
    private long _heroBagExchangeSinceMs;
    private bool _heroBagExchangeHeroToPlayer;
    private ClientItem _heroBagExchangeItem;

    private bool _itemSumCountPending;
    private long _itemSumCountSinceMs;
    private bool _itemSumCountHero;
    private int _itemSumCountOrgMakeIndex;
    private int _itemSumCountExMakeIndex;
    private ClientItem _itemSumCountItem;
    private bool _itemSumCountWaitDealDelOk;
    private bool _itemSumCountFailDeferredUntilDealDelOk;
    private bool _itemSumCountCounterChangeCompleted;

    public InventoryPendingSystem(MirWorldState world, Action<string>? log = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public int UseItemMakeIndex => _useItemMakeIndex;
    public int UseItemWhere => _useItemWhere;

    public bool IsUseItemPendingActive(long nowMs) =>
        _useItemPending && _useItemMakeIndex != 0 && nowMs - _useItemSinceMs < DefaultTimeoutMs;

    public MirEquipmentMessageHandlers.UseItemPending? GetUseItemPending()
    {
        if (!_useItemPending || _useItemItem.MakeIndex == 0 || _useItemWhere < 0)
            return null;

        return new MirEquipmentMessageHandlers.UseItemPending(true, _useItemHero, _useItemTakeOff, _useItemWhere, _useItemItem);
    }

    public void SetUseItemPending(bool hero, bool takeOff, ClientItem item, int where, long nowMs)
    {
        _useItemPending = true;
        _useItemSinceMs = nowMs;
        _useItemMakeIndex = item.MakeIndex;
        _useItemWhere = where;
        _useItemHero = hero;
        _useItemTakeOff = takeOff;
        _useItemItem = item;
    }

    public void ClearUseItemPending()
    {
        _useItemPending = false;
        _useItemSinceMs = 0;
        _useItemMakeIndex = 0;
        _useItemWhere = -1;
        _useItemHero = false;
        _useItemTakeOff = false;
        _useItemItem = default;
    }

    public int EatMakeIndex => _eatItem.MakeIndex;

    public bool IsEatPendingActive(long nowMs) =>
        _eatPending && _eatItem.MakeIndex != 0 && nowMs - _eatSinceMs <= EatPendingTimeoutMs;

    public MirEquipmentMessageHandlers.EatPending? GetEatPending()
    {
        if (!_eatPending || _eatItem.MakeIndex == 0)
            return null;

        return new MirEquipmentMessageHandlers.EatPending(true, _eatHero, _eatItem, _eatSlotIndex, _eatAutoSupply);
    }

    public void SetEatPending(bool hero, ClientItem item, int slotIndex, long nowMs, bool autoSupply = true)
    {
        _eatPending = true;
        _eatSinceMs = nowMs;
        _eatHero = hero;
        _eatSlotIndex = slotIndex;
        _eatAutoSupply = autoSupply;
        _eatItem = item;
    }

    public void DisableEatPendingAutoSupply()
    {
        if (_eatPending && !_eatHero)
            _eatAutoSupply = false;
    }

    public void ClearEatPending()
    {
        _eatPending = false;
        _eatSinceMs = 0;
        _eatHero = false;
        _eatSlotIndex = -1;
        _eatAutoSupply = false;
        _eatItem = default;
    }

    public void RestoreEatPendingToBag(ushort? updatedDura = null)
    {
        if (!_eatPending || _eatItem.MakeIndex == 0)
        {
            ClearEatPending();
            return;
        }

        ClientItem item = _eatItem;
        if (updatedDura is { } dura && dura > 0)
            item.Dura = dura;

        if (_eatHero)
            _world.RestoreHeroBagItem(item);
        else
            _world.RestoreBagItem(item, _eatSlotIndex);

        ClearEatPending();
    }

    public int DropMakeIndex => _dropMakeIndex;

    public bool IsDropPendingActive(long nowMs) =>
        _dropPending && _dropMakeIndex != 0 && nowMs - _dropSinceMs < DefaultTimeoutMs;

    public void SetDropPending(ClientItem item, bool hero, int sourceIndex, long nowMs, bool dropsEntireStack = true)
    {
        _dropPending = true;
        _dropSinceMs = nowMs;
        _dropMakeIndex = item.MakeIndex;
        _dropHero = hero;
        _dropItem = item;
        _dropSourceIndex = sourceIndex;
        _dropDropsEntireStack = dropsEntireStack;
    }

    public bool ShouldRemoveDropSuccessItem(int makeIndex, bool hero) =>
        !_dropPending ||
        _dropMakeIndex != makeIndex ||
        _dropHero != hero ||
        _dropDropsEntireStack;

    public void ClearDropPending()
    {
        _dropPending = false;
        _dropSinceMs = 0;
        _dropMakeIndex = 0;
        _dropHero = false;
        _dropItem = default;
        _dropSourceIndex = -1;
        _dropDropsEntireStack = true;
    }

    public void RestoreDropPendingToBag()
    {
        if (!_dropPending || _dropItem.MakeIndex == 0)
        {
            ClearDropPending();
            return;
        }

        if (_dropHero)
        {
            if (!_world.HeroBagItems.ContainsKey(_dropItem.MakeIndex))
                _ = _world.TryRestoreLegacyDraggedBagItem(_dropItem, _dropSourceIndex, hero: true);
        }
        else if (!_world.BagItems.ContainsKey(_dropItem.MakeIndex))
        {
            _ = _world.TryRestoreLegacyDraggedBagItem(_dropItem, _dropSourceIndex, hero: false);
        }

        ClearDropPending();
    }

    public int HeroBagExchangeMakeIndex => _heroBagExchangeItem.MakeIndex;
    public bool HeroBagExchangeHeroToPlayer => _heroBagExchangeHeroToPlayer;

    public string HeroBagExchangeDirectionLabel => _heroBagExchangeHeroToPlayer ? "HeroToPlayer" : "PlayerToHero";

    public bool IsHeroBagExchangePendingActive(long nowMs) =>
        _heroBagExchangePending && _heroBagExchangeItem.MakeIndex != 0 && nowMs - _heroBagExchangeSinceMs < DefaultTimeoutMs;

    public void SetHeroBagExchangePending(bool heroToPlayer, ClientItem item, long nowMs)
    {
        _heroBagExchangePending = true;
        _heroBagExchangeSinceMs = nowMs;
        _heroBagExchangeHeroToPlayer = heroToPlayer;
        _heroBagExchangeItem = item;
    }

    public void ClearHeroBagExchangePending()
    {
        _heroBagExchangePending = false;
        _heroBagExchangeSinceMs = 0;
        _heroBagExchangeHeroToPlayer = false;
        _heroBagExchangeItem = default;
    }

    public MirInventoryMessageHandlers.HeroBagExchangePending? GetHeroBagExchangePending()
    {
        if (!_heroBagExchangePending || _heroBagExchangeItem.MakeIndex == 0)
            return null;

        return new MirInventoryMessageHandlers.HeroBagExchangePending(true, _heroBagExchangeHeroToPlayer, _heroBagExchangeItem);
    }

    public int ItemSumCountMakeIndex => _itemSumCountItem.MakeIndex;

    public bool IsItemSumCountPendingActive(long nowMs) =>
        _itemSumCountPending &&
        _itemSumCountItem.MakeIndex != 0 &&
        (nowMs - _itemSumCountSinceMs < DefaultTimeoutMs ||
         (_itemSumCountWaitDealDelOk &&
          (_itemSumCountFailDeferredUntilDealDelOk || _itemSumCountCounterChangeCompleted)));

    public MirMerchantMessageHandlers.ItemSumCountPending? GetItemSumCountPending()
    {
        if (!_itemSumCountPending || _itemSumCountItem.MakeIndex == 0)
            return null;

        return new MirMerchantMessageHandlers.ItemSumCountPending(
            true,
            _itemSumCountHero,
            _itemSumCountOrgMakeIndex,
            _itemSumCountExMakeIndex,
            _itemSumCountItem,
            _itemSumCountWaitDealDelOk,
            _itemSumCountCounterChangeCompleted);
    }

    public void SetItemSumCountPending(bool hero, int orgMakeIndex, int exMakeIndex, ClientItem item, long nowMs, bool waitDealDelOk = false)
    {
        _itemSumCountPending = true;
        _itemSumCountSinceMs = nowMs;
        _itemSumCountHero = hero;
        _itemSumCountOrgMakeIndex = orgMakeIndex;
        _itemSumCountExMakeIndex = exMakeIndex;
        _itemSumCountItem = item;
        _itemSumCountWaitDealDelOk = waitDealDelOk;
        _itemSumCountFailDeferredUntilDealDelOk = false;
        _itemSumCountCounterChangeCompleted = false;
    }

    public void ClearItemSumCountPending()
    {
        _itemSumCountPending = false;
        _itemSumCountSinceMs = 0;
        _itemSumCountHero = false;
        _itemSumCountOrgMakeIndex = 0;
        _itemSumCountExMakeIndex = 0;
        _itemSumCountItem = default;
        _itemSumCountWaitDealDelOk = false;
        _itemSumCountFailDeferredUntilDealDelOk = false;
        _itemSumCountCounterChangeCompleted = false;
    }

    public void RestoreItemSumCountToBag()
    {
        if (!_itemSumCountPending || _itemSumCountItem.MakeIndex == 0)
        {
            ClearItemSumCountPending();
            return;
        }

        ClientItem item = _itemSumCountItem;
        if (_itemSumCountCounterChangeCompleted)
        {
            _log?.Invoke($"[item] pending item sum count restore skipped (counter change completed makeIndex={item.MakeIndex})");
            ClearItemSumCountPending();
            return;
        }

        if (_itemSumCountWaitDealDelOk)
        {
            _log?.Invoke($"[item] pending item sum count restore skipped (waiting deal del ok makeIndex={item.MakeIndex})");
            ClearItemSumCountPending();
            return;
        }

        if (_itemSumCountHero)
        {
            if (!_world.HeroBagItems.ContainsKey(item.MakeIndex))
                _ = _world.TryApplyHeroAddBagItem(EncodeClientItem(item), out _);
        }
        else
        {
            if (!_world.BagItems.ContainsKey(item.MakeIndex))
                _ = _world.TryApplyAddBagItem(EncodeClientItem(item), out _);
        }

        ClearItemSumCountPending();
    }

    public bool DeferItemSumCountFailUntilDealDelOk(int makeIndex, ushort? updatedDura = null)
    {
        if (!MatchesItemSumCountPendingMakeIndex(makeIndex) || !_itemSumCountWaitDealDelOk)
            return false;

        if (_itemSumCountCounterChangeCompleted)
        {
            _log?.Invoke($"[item] pending item sum count fail ignored (counter change completed makeIndex={makeIndex})");
            return true;
        }

        if (updatedDura is { } dura && dura > 0)
            _itemSumCountItem.Dura = dura;

        _itemSumCountFailDeferredUntilDealDelOk = true;
        _log?.Invoke($"[item] pending item sum count fail deferred until deal del ok makeIndex={makeIndex}");
        return true;
    }

    public bool CompleteItemSumCountCounterChange(int makeIndex)
    {
        if (!MatchesItemSumCountPendingMakeIndex(makeIndex))
            return false;

        if (!_itemSumCountWaitDealDelOk)
        {
            ClearItemSumCountPending();
            _log?.Invoke($"[item] pending item sum count cleared (counter change makeIndex={makeIndex})");
            return true;
        }

        _itemSumCountCounterChangeCompleted = true;
        _itemSumCountFailDeferredUntilDealDelOk = false;
        _log?.Invoke($"[item] pending item sum count counter change completed; waiting deal del ok makeIndex={makeIndex}");
        return true;
    }

    public bool ReleaseItemSumCountDealDelGate(int makeIndex)
    {
        if (!MatchesItemSumCountPendingMakeIndex(makeIndex) || !_itemSumCountWaitDealDelOk)
            return false;

        _itemSumCountWaitDealDelOk = false;
        if (_itemSumCountCounterChangeCompleted)
        {
            _log?.Invoke($"[item] pending item sum count cleared after deal del ok (counter change completed makeIndex={makeIndex})");
            ClearItemSumCountPending();
            return true;
        }

        if (!_itemSumCountFailDeferredUntilDealDelOk)
        {
            _log?.Invoke($"[item] pending item sum count deal del gate released makeIndex={makeIndex}");
            return false;
        }

        _log?.Invoke($"[item] pending item sum count fail restored after deal del ok makeIndex={makeIndex}");
        RestoreItemSumCountToBag();
        return true;
    }

    public bool ClearItemSumCountPendingForMakeIndex(int makeIndex)
    {
        if (!MatchesItemSumCountPendingMakeIndex(makeIndex))
            return false;

        ClearItemSumCountPending();
        _log?.Invoke($"[item] pending item sum count cleared (deal rollback makeIndex={makeIndex})");
        return true;
    }

    public void Tick(long nowMs)
    {
        if (_eatPending && _eatItem.MakeIndex != 0 && nowMs - _eatSinceMs > EatPendingTimeoutMs)
        {
            int makeIndex = _eatItem.MakeIndex;
            _log?.Invoke($"[item] pending eat cleared (timeout makeIndex={makeIndex} hero={_eatHero} slot={_eatSlotIndex})");
            ClearEatPending();
        }

        if (!_itemSumCountPending || _itemSumCountItem.MakeIndex == 0)
            return;

        if (nowMs - _itemSumCountSinceMs < DefaultTimeoutMs)
            return;

        if (_itemSumCountWaitDealDelOk &&
            (_itemSumCountFailDeferredUntilDealDelOk || _itemSumCountCounterChangeCompleted))
        {
            int deferredMakeIndex = _itemSumCountItem.MakeIndex;
            _log?.Invoke($"[item] pending item sum count cleared (timeout waiting deal del ok makeIndex={deferredMakeIndex})");
            ClearItemSumCountPending();
            return;
        }

        int itemSumMakeIndex = _itemSumCountItem.MakeIndex;
        _log?.Invoke($"[item] pending item sum count cleared (timeout makeIndex={itemSumMakeIndex})");
        RestoreItemSumCountToBag();
    }

    private bool MatchesItemSumCountPendingMakeIndex(int makeIndex)
    {
        if (!_itemSumCountPending || makeIndex == 0)
            return false;

        return _itemSumCountItem.MakeIndex == makeIndex ||
               _itemSumCountOrgMakeIndex == makeIndex ||
               _itemSumCountExMakeIndex == makeIndex;
    }

    private static string EncodeClientItem(ClientItem item)
    {
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref item, 1));
        return EdCode.EncodeBuffer(bytes);
    }
}
