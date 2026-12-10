using System.Diagnostics;
using System.Runtime.InteropServices;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class StallSystem
{
    private const long ActionCooldownMs = 120;
    private const long PendingTimeoutMs = 10_000;
    private const long PendingExpireMs = 15_000;

    private enum PendingAction
    {
        None = 0,
        Add = 1,
        Remove = 2
    }

    private readonly MaketSystem _maketSystem;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;

    private PendingAction _pendingAction;
    private int _pendingMakeIndex;
    private int _pendingSlotIndex = -1;
    private StallSlot _pendingSlot;
    private long _pendingSinceMs;

    private ClientItem _waitingStallItem;
    private int _waitingBagSlotIndex = -1;

    private readonly StallSlot[] _slots = new StallSlot[ClientStallItems.MaxStallItemCount];

    public bool WindowVisible { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public string Name { get; private set; } = string.Empty;

    public StallSlot[] Slots => _slots;
    public event Action<ClientItem>? ItemClickSoundRequested;

    public StallSystem(MaketSystem maketSystem, MirWorldState world, Action<string>? log = null)
    {
        _maketSystem = maketSystem ?? throw new ArgumentNullException(nameof(maketSystem));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public void ToggleWindow(bool logUi)
    {
        WindowVisible = !WindowVisible;
        SelectedIndex = -1;

        if (logUi)
            _log?.Invoke(WindowVisible ? "[ui] stall opened" : "[ui] stall closed");
    }

    public void CloseWindow(bool logUi)
    {
        WindowVisible = false;
        SelectedIndex = -1;

        if (logUi)
            _log?.Invoke("[ui] stall closed");
    }

    public void ClearState(bool resetBagFlags)
    {
        CancelWaitingStallItem(logUi: false);
        ClearPending();

        if (resetBagFlags)
            ResetBagStallFlags();

        Array.Clear(_slots);
        SelectedIndex = -1;
        Name = string.Empty;
    }

    public void SetNameFromUi(string name, bool logUi)
    {
        Name = name ?? string.Empty;

        if (logUi)
            _log?.Invoke($"[stall] name='{Name}'");
    }

    public void SelectSlot(int index, StallSlot slot, bool logUi)
    {
        if (!slot.HasItem)
            return;

        SelectedIndex = index;

        if (logUi)
            _log?.Invoke($"[stall] select idx={index} name='{slot.Item.NameString}' price={slot.Price} type={slot.GoldType}");
    }

    public bool TryBeginSlotDrag(int slotIndex, out StallSlot slot)
    {
        slot = default;

        if ((uint)slotIndex >= (uint)_slots.Length)
            return false;

        long nowMs = Environment.TickCount64;
        if (IsUpdatePending(nowMs, clearOnTimeout: true))
        {
            _log?.Invoke($"[stall] drag ignored (pending {_pendingAction} makeIndex={_pendingMakeIndex})");
            return false;
        }

        slot = _slots[slotIndex];
        if (!slot.HasItem)
            return false;

        ClearSlotItemName(slotIndex);
        if (SelectedIndex == slotIndex)
            SelectedIndex = -1;

        _log?.Invoke($"[stall] drag pick idx={slotIndex} name='{slot.Item.NameString}' makeIndex={slot.Item.MakeIndex}");
        return true;
    }

    public bool TryRestoreDraggedSlot(StallSlot slot, int sourceSlotIndex)
    {
        if (!slot.HasItem)
            return false;

        if (!TryRestoreToPreferredSlot(slot, sourceSlotIndex, out int restoredIndex) &&
            !TryAddOrReplaceSlot(slot, out restoredIndex))
        {
            _log?.Invoke($"[stall] drag restore failed source={sourceSlotIndex} makeIndex={slot.Item.MakeIndex}");
            return false;
        }

        SelectedIndex = restoredIndex;
        _log?.Invoke($"[stall] drag restored source={sourceSlotIndex} idx={restoredIndex} name='{slot.Item.NameString}' makeIndex={slot.Item.MakeIndex}");
        return true;
    }

    public bool TryRestoreLegacyCancelledSlotBySourceIndex(StallSlot slot, int movingIndex)
    {
        LegacyMovingItemCancelRestoreDecision decision = LegacyMovingItemRules.ResolveCancelRestore(movingIndex);
        return decision.Target == LegacyMovingItemCancelRestoreTarget.Stall &&
               TryRestoreDraggedSlot(slot, decision.SlotIndex);
    }

    public async ValueTask<bool> TryDropDraggedSlotToBagAsync(StallSlot slot, int sourceSlotIndex, CancellationToken token)
    {
        if (!slot.HasItem)
            return false;

        bool onSale = IsMyStallOnSale();
        if (!onSale)
        {
            _ = TryUpdateBagStallItem(slot.Item, needIdentify: 0);
            SelectedIndex = -1;
            _log?.Invoke($"[stall] drag drop bag source={sourceSlotIndex} name='{slot.Item.NameString}' sale=False");
            return true;
        }

        long nowMs = Environment.TickCount64;
        if (IsUpdatePending(nowMs, clearOnTimeout: true))
        {
            _log?.Invoke($"[stall] drag drop bag ignored (pending {_pendingAction} makeIndex={_pendingMakeIndex})");
            return false;
        }

        if (!TryBeginAction(nowMs))
            return false;

        _pendingAction = PendingAction.Remove;
        _pendingMakeIndex = slot.Item.MakeIndex;
        _pendingSlotIndex = sourceSlotIndex;
        _pendingSlot = slot;
        _pendingSinceMs = nowMs;

        if (!await _maketSystem.TrySendUpdateStallItemRemoveAsync(slot.Item.MakeIndex, token).ConfigureAwait(false))
        {
            ClearPending();
            return false;
        }

        SelectedIndex = -1;
        _log?.Invoke($"[stall] drag drop bag waiting server source={sourceSlotIndex} name='{slot.Item.NameString}' sale=True");
        return true;
    }

    public bool TryDetachInactiveBagStallItem(ClientItem item)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        if (item.S.NeedIdentify != 4)
            return false;

        if (!TryUpdateBagStallItem(item, needIdentify: 0))
        {
            _log?.Invoke($"[stall] bag detach failed (bag flag makeIndex={item.MakeIndex} name='{item.NameString}')");
            return false;
        }

        bool removed = RemoveSlotByItem(item);
        _log?.Invoke($"[stall] bag detach inactive makeIndex={item.MakeIndex} name='{item.NameString}' removed={removed}");
        return true;
    }

    public bool TryForgetInactiveBagStallItem(ClientItem item)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        if (item.S.NeedIdentify != 4)
            return false;

        bool removed = RemoveSlotByItem(item);
        _log?.Invoke($"[stall] bag detach inactive slot only makeIndex={item.MakeIndex} name='{item.NameString}' removed={removed}");
        return removed;
    }

    public bool TryForgetBagStallItemByIdentity(ClientItem item)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        bool removed = RemoveSlotByItem(item);
        if (removed)
            _log?.Invoke($"[stall] bag exchange removed stall slot makeIndex={item.MakeIndex} name='{item.NameString}'");

        return removed;
    }

    public int CountSlots()
    {
        int count = 0;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].HasItem)
                count++;
        }

        return count;
    }

    public bool TryBeginWaitingStallItem(ClientItem item, int bagSlotIndex)
    {
        if (!LegacyStallItemRules.HasLegacyPayloadItem(item))
            return false;

        if (bagSlotIndex < 6)
        {
            _log?.Invoke($"[stall] waiting ignored (belt slot={bagSlotIndex})");
            return false;
        }

        if (item.S.NeedIdentify >= 4)
        {
            _log?.Invoke($"[stall] waiting ignored (already stall makeIndex={item.MakeIndex} name='{item.NameString}')");
            return false;
        }

        if (StallHasItem(item.MakeIndex))
        {
            _log?.Invoke($"[stall] waiting ignored (duplicate makeIndex={item.MakeIndex} name='{item.NameString}')");
            return false;
        }

        if (!TryFindEmptySlot(out _))
        {
            _log?.Invoke("[stall] waiting ignored (stall full)");
            return false;
        }

        if (_waitingStallItem.MakeIndex != 0)
            CancelWaitingStallItem(logUi: false);

        _waitingStallItem = item;
        _waitingBagSlotIndex = bagSlotIndex;
        _ = TryUpdateBagStallItem(item, needIdentify: 0);
        _log?.Invoke($"[stall] waiting item slot={bagSlotIndex} makeIndex={item.MakeIndex} name='{item.NameString}'");
        return true;
    }

    public bool TryGetWaitingStallItem(out ClientItem item, out int bagSlotIndex)
    {
        item = _waitingStallItem;
        bagSlotIndex = _waitingBagSlotIndex;
        return LegacyStallItemRules.HasLegacyPayloadItem(item);
    }

    public void CancelWaitingStallItem(bool logUi)
    {
        if (_waitingStallItem.MakeIndex == 0)
            return;

        ClientItem item = _waitingStallItem;
        int bagSlotIndex = _waitingBagSlotIndex;
        _ = TryUpdateBagStallItem(item, needIdentify: 0);
        ClearWaitingStallItem();

        if (logUi)
            _log?.Invoke($"[stall] waiting item cancelled slot={bagSlotIndex} makeIndex={item.MakeIndex} name='{item.NameString}'");
    }

    public bool IsMyStallOnSale()
    {
        return _world.MyselfRecogIdSet &&
               _world.MyselfRecogId != 0 &&
               _world.Stalls.ContainsKey(_world.MyselfRecogId);
    }

    public bool TryBuildOpenRequest(out ClientStallItems stallItems, out int count)
    {
        stallItems = default;
        count = 0;
        int writeIndex = 0;

        stallItems.SetNameString(Name);

        for (int i = 0; i < _slots.Length; i++)
        {
            StallSlot slot = _slots[i];
            if (!slot.HasItem)
                continue;

            count++;
            if (!LegacyStallItemRules.HasLegacyPayloadItem(slot.Item))
                continue;

            if (writeIndex >= ClientStallItems.MaxStallItemCount)
                break;

            stallItems.SetItem(
                writeIndex,
                new ClientStall
                {
                    MakeIndex = slot.Item.MakeIndex,
                    Price = slot.Price,
                    GoldType = slot.GoldType
                });
            writeIndex++;
        }

        return count > 0;
    }

    public bool CanSendOpenRequest()
    {
        return TryPrepareOpenRequest(out _, out _);
    }

    public async ValueTask<bool> TrySendOpenAsync(CancellationToken token)
    {
        if (!TryPrepareOpenRequest(out ClientStallItems req, out int count))
            return false;

        long nowMs = Environment.TickCount64;
        if (!TryBeginAction(nowMs))
            return false;

        ApplyLegacyOpenDirection();

        if (await _maketSystem.TrySendOpenStallAsync(count, req, token))
        {
            SelectedIndex = -1;
            return true;
        }

        return false;
    }

    private bool TryPrepareOpenRequest(out ClientStallItems req, out int count)
    {
        req = default;
        count = 0;

        if (!WindowVisible || _world.MapMoving)
            return false;

        if (!_world.MyselfRecogIdSet || _world.MyselfRecogId == 0)
            return false;

        if (IsMyStallOnSale())
            return false;

        if (string.IsNullOrWhiteSpace(Name))
            return false;

        if (!_world.TryGetMyself(out ActorMarker myself))
            return false;

        if (myself.IsDead ||
            myself.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON ||
            (myself.MaxHp > 0 && myself.Hp <= 0))
        {
            return false;
        }

        if (myself.Action != Grobal2.SM_TURN)
            return false;

        if (!TryBuildOpenRequest(out req, out count))
            return false;

        return count > 0;
    }

    private void ApplyLegacyOpenDirection()
    {
        if (!_world.MyselfRecogIdSet || _world.MyselfRecogId == 0)
            return;

        if (!_world.TryGetMyself(out ActorMarker myself))
            return;

        byte normalized = LegacyStallWindowRules.NormalizeOpenDirection(myself.Dir);
        if (normalized == myself.Dir)
            return;

        _world.SetActor(_world.MyselfRecogId, myself with { Dir = normalized });
    }

    public async ValueTask TrySendCloseAsync(CancellationToken token)
    {
        if (!IsMyStallOnSale())
            return;

        long nowMs = Environment.TickCount64;
        if (!TryBeginAction(nowMs))
            return;

        await _maketSystem.TrySendCloseStallAsync(token);
    }

    public async ValueTask TryRemoveSelectedAsync(CancellationToken token)
    {
        if ((uint)SelectedIndex >= (uint)_slots.Length)
            return;

        StallSlot selected = _slots[SelectedIndex];
        if (!selected.HasItem)
            return;

        int makeIndex = selected.Item.MakeIndex;
        bool onSale = IsMyStallOnSale();

        long nowMs = Environment.TickCount64;
        if (!TryBeginAction(nowMs))
            return;

        if (onSale)
        {
            if (IsUpdatePending(nowMs, clearOnTimeout: true))
            {
                _log?.Invoke($"[stall] remove ignored (pending {_pendingAction} makeIndex={_pendingMakeIndex})");
                return;
            }

            _pendingAction = PendingAction.Remove;
            _pendingMakeIndex = makeIndex;
            _pendingSlotIndex = SelectedIndex;
            _pendingSlot = selected;
            _pendingSinceMs = nowMs;

            if (!await _maketSystem.TrySendUpdateStallItemRemoveAsync(makeIndex, token))
            {
                ClearPending();
                return;
            }
        }

        ClearSlotItemName(SelectedIndex);
        SelectedIndex = -1;
        _ = TryUpdateBagStallItem(selected.Item, needIdentify: 0);
    }

    public async ValueTask TryAddItemAsync(ClientItem item, int price, byte goldType, int bagSlotIndex, CancellationToken token)
    {
        if (!TryBeginWaitingStallItem(item, bagSlotIndex))
            return;

        await TryAddWaitingItemAsync(price, goldType, token).ConfigureAwait(false);
    }

    public async ValueTask<bool> TryAddWaitingItemAsync(int price, byte goldType, CancellationToken token)
    {
        if (_waitingStallItem.MakeIndex == 0)
            return false;

        if (goldType is not 4 and not 5)
        {
            _log?.Invoke($"[stall] add ignored (invalid gold type={goldType})");
            return false;
        }

        ClientItem item = _waitingStallItem;
        int bagSlotIndex = _waitingBagSlotIndex;

        if (!LegacyStallItemRules.HasLegacyPayloadItem(item))
            return false;

        if (item.S.NeedIdentify >= 4)
        {
            _log?.Invoke($"[stall] add ignored (already stall makeIndex={item.MakeIndex} name='{item.NameString}')");
            return false;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].HasItem && _slots[i].Item.MakeIndex == item.MakeIndex)
            {
                _log?.Invoke($"[stall] add ignored (duplicate makeIndex={item.MakeIndex} name='{item.NameString}')");
                return false;
            }
        }

        if (!TryFindEmptySlot(out int emptyIndex))
        {
            _log?.Invoke("[stall] add ignored (stall full)");
            return false;
        }

        item.S.NeedIdentify = goldType;
        item.S.Price = price;

        bool onSale = IsMyStallOnSale();
        long nowMs = Environment.TickCount64;

        if (onSale)
        {
            if (IsUpdatePending(nowMs, clearOnTimeout: true))
            {
                _log?.Invoke($"[stall] add ignored (pending {_pendingAction} makeIndex={_pendingMakeIndex})");
                return false;
            }

            if (!TryBeginAction(nowMs))
                return false;
        }

        var slot = new StallSlot { Item = item, Price = price, GoldType = goldType };

        if (!onSale)
        {
            _slots[emptyIndex] = slot;
            SelectedIndex = emptyIndex;
            _ = TryUpdateBagStallItem(item, needIdentify: 4);
            RequestItemClickSound(item);
            ClearWaitingStallItem();
            _log?.Invoke($"[stall] add idx={emptyIndex} slot={bagSlotIndex} name='{item.NameString}' price={price} type={goldType} sale=False");
            return true;
        }

        _pendingAction = PendingAction.Add;
        _pendingMakeIndex = item.MakeIndex;
        _pendingSlotIndex = emptyIndex;
        _pendingSlot = slot;
        _pendingSinceMs = nowMs;
        ClearWaitingStallItem();

        if (!await _maketSystem.TrySendUpdateStallItemAddAsync(item.MakeIndex, price, goldType, token))
        {
            _ = TryUpdateBagStallItem(item, needIdentify: 0);
            ClearPending();
            return false;
        }

        _log?.Invoke($"[stall] add waiting server idx={emptyIndex} slot={bagSlotIndex} name='{item.NameString}' price={price} type={goldType} sale=True");
        return true;
    }

    public void HandleServerOpenStall(int actorId, StallActorMarker stall)
    {
        if (!_world.MyselfRecogIdSet || _world.MyselfRecogId == 0)
            return;

        if (actorId != _world.MyselfRecogId)
            return;

        if (stall.Open)
        {
            if (!string.IsNullOrWhiteSpace(stall.Name))
                Name = stall.Name.Trim();

            for (int i = 0; i < _slots.Length; i++)
            {
                ClientItem item = _slots[i].Item;
                if (LegacyStallItemRules.HasLegacyPayloadItem(item))
                    _ = TryUpdateBagStallItem(item, needIdentify: 5);
            }

            return;
        }

        ClearState(resetBagFlags: true);
        RestoreOwnStallStandState();
        WindowVisible = false;
        SelectedIndex = -1;
    }

    public void HandleServerOpenStallFailure(int code, string? text)
    {
        if (code < 0)
            RestoreOwnStallStandState();
    }

    public void HandleUpdateStallItemResult(int code, string? text)
    {
        if (_pendingAction == PendingAction.None)
        {
            _log?.Invoke(string.IsNullOrWhiteSpace(text)
                ? $"[stall] SM_UPDATESTALLITEM code={code}"
                : $"[stall] SM_UPDATESTALLITEM code={code} '{text}'");
            return;
        }

        if (!IsMyStallOnSale())
        {
            _log?.Invoke($"[stall] update ignored (stall not on sale, pending={_pendingAction} makeIndex={_pendingMakeIndex} code={code})");
            ClearPending();
            return;
        }

        long nowMs = Environment.TickCount64;
        if (nowMs - _pendingSinceMs >= PendingExpireMs)
        {
            _log?.Invoke($"[stall] update ignored (pending expired action={_pendingAction} makeIndex={_pendingMakeIndex} code={code})");
            ClearPending();
            return;
        }

        PendingAction action = _pendingAction;
        int makeIndex = _pendingMakeIndex;
        int slotIndex = _pendingSlotIndex;
        StallSlot slot = _pendingSlot;

        if (code < 0)
        {
            if (action == PendingAction.Add)
            {
                RemoveSlotByMakeIndex(makeIndex);
                if (LegacyStallItemRules.HasLegacyPayloadItem(slot.Item))
                    _ = TryUpdateBagStallItem(slot.Item, needIdentify: 0);
                _log?.Invoke(string.IsNullOrWhiteSpace(text)
                    ? $"[stall] update failed (add reverted makeIndex={makeIndex} code={code})"
                    : $"[stall] update failed (add reverted makeIndex={makeIndex} code={code} '{text}')");
            }
            else if (action == PendingAction.Remove)
            {
                if (slot.HasItem)
                {
                    if (!StallHasItem(makeIndex))
                    {
                        if ((uint)slotIndex < (uint)_slots.Length && !_slots[slotIndex].HasItem)
                            _slots[slotIndex] = slot;
                        else if (TryFindEmptySlot(out int empty))
                            _slots[empty] = slot;
                    }

                    _ = TryUpdateBagStallItem(slot.Item, needIdentify: 5);
                }

                _log?.Invoke(string.IsNullOrWhiteSpace(text)
                    ? $"[stall] update failed (remove reverted makeIndex={makeIndex} code={code})"
                    : $"[stall] update failed (remove reverted makeIndex={makeIndex} code={code} '{text}')");
            }

            ClearPending();
            return;
        }

        if (action == PendingAction.Add)
        {
            if (code == 2)
            {
                RemoveSlotByMakeIndex(makeIndex);
                if (LegacyStallItemRules.HasLegacyPayloadItem(slot.Item))
                    _ = TryUpdateBagStallItem(slot.Item, needIdentify: 0);

                _log?.Invoke(string.IsNullOrWhiteSpace(text)
                    ? $"[stall] update ok (add consumed makeIndex={makeIndex} code={code})"
                    : $"[stall] update ok (add consumed makeIndex={makeIndex} code={code} '{text}')");
                ClearPending();
                return;
            }

            bool added = slot.HasItem && TryAddOrReplaceSlot(slot, out _);
            if (added)
            {
                _ = TryUpdateBagStallItem(slot.Item, needIdentify: 5);
                RequestItemClickSound(slot.Item);
            }
            else if (LegacyStallItemRules.HasLegacyPayloadItem(slot.Item))
            {
                _ = TryUpdateBagStallItem(slot.Item, needIdentify: 0);
            }

            _log?.Invoke(string.IsNullOrWhiteSpace(text)
                ? $"[stall] update ok (add makeIndex={makeIndex} code={code} restored={added})"
                : $"[stall] update ok (add makeIndex={makeIndex} code={code} restored={added} '{text}')");
        }
        else if (action == PendingAction.Remove)
        {
            RemoveSlotByMakeIndex(makeIndex);
            if (LegacyStallItemRules.HasLegacyPayloadItem(slot.Item))
                _ = TryUpdateBagStallItem(slot.Item, needIdentify: 0);
            _log?.Invoke(string.IsNullOrWhiteSpace(text)
                ? $"[stall] update ok (remove makeIndex={makeIndex} code={code})"
                : $"[stall] update ok (remove makeIndex={makeIndex} code={code} '{text}')");
        }

        ClearPending();
    }

    public void HandleBuyStallItemResult(int code, string? text)
    {
        _log?.Invoke(string.IsNullOrWhiteSpace(text) ? $"[stall] SM_BUYSTALLITEM code={code}" : $"[stall] SM_BUYSTALLITEM code={code} '{text}'");
    }

    private void ClearPending()
    {
        _pendingAction = PendingAction.None;
        _pendingMakeIndex = 0;
        _pendingSlotIndex = -1;
        _pendingSlot = default;
        _pendingSinceMs = 0;
    }

    private void ClearWaitingStallItem()
    {
        _waitingStallItem = default;
        _waitingBagSlotIndex = -1;
    }

    private void RestoreOwnStallStandState()
    {
        if (!_world.TryGetMyself(out ActorMarker myself))
            return;

        if (myself.IsDead ||
            myself.Action is Grobal2.SM_DEATH or Grobal2.SM_NOWDEATH or Grobal2.SM_SKELETON ||
            (myself.MaxHp > 0 && myself.Hp <= 0))
        {
            return;
        }

        if (myself.Action == Grobal2.SM_TURN)
            return;

        _world.SetActor(_world.MyselfRecogId, myself with
        {
            Action = Grobal2.SM_TURN,
            ActionStartTimestamp = Stopwatch.GetTimestamp(),
            FromX = myself.X,
            FromY = myself.Y,
            FromDir = myself.Dir,
            DeleteAfterActionFinished = false
        });
    }

    private void RequestItemClickSound(ClientItem item)
    {
        if (LegacyStallItemRules.HasLegacyItemName(item))
            ItemClickSoundRequested?.Invoke(item);
    }

    private bool TryBeginAction(long nowMs)
    {
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;
        return true;
    }

    private bool IsUpdatePending(long nowMs, bool clearOnTimeout)
    {
        if (_pendingAction == PendingAction.None)
            return false;

        if (nowMs - _pendingSinceMs < PendingTimeoutMs)
            return true;

        if (clearOnTimeout)
        {
            _log?.Invoke($"[stall] pending cleared (timeout action={_pendingAction} makeIndex={_pendingMakeIndex})");
            ClearPending();
        }

        return false;
    }

    private bool StallHasItem(int makeIndex)
    {
        if (makeIndex == 0)
            return false;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].HasItem && _slots[i].Item.MakeIndex == makeIndex)
                return true;
        }

        return false;
    }

    private void RemoveSlotByMakeIndex(int makeIndex)
    {
        if (makeIndex == 0)
            return;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].HasItem || _slots[i].Item.MakeIndex != makeIndex)
                continue;

            ClearSlotItemName(i);
            if (SelectedIndex == i)
                SelectedIndex = -1;
            return;
        }
    }

    private bool RemoveSlotByItem(ClientItem item)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        bool removed = false;
        for (int i = 0; i < _slots.Length; i++)
        {
            ClientItem slotItem = _slots[i].Item;
            if (slotItem.MakeIndex != item.MakeIndex)
                continue;

            if (!string.Equals(slotItem.NameString, item.NameString, StringComparison.Ordinal))
                continue;

            ClearSlotItemName(i);
            if (SelectedIndex == i)
                SelectedIndex = -1;

            removed = true;
        }

        return removed;
    }

    private void ClearSlotItemName(int slotIndex)
    {
        StallSlot cleared = _slots[slotIndex];
        LegacyStallItemRules.ClearLegacyItemName(ref cleared.Item);
        _slots[slotIndex] = cleared;
    }

    private bool TryFindEmptySlot(out int emptyIndex)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].HasItem)
            {
                emptyIndex = i;
                return true;
            }
        }

        emptyIndex = -1;
        return false;
    }

    private bool TryAddOrReplaceSlot(StallSlot slot, out int slotIndex)
    {
        slotIndex = -1;
        if (!slot.HasItem)
            return false;

        int makeIndex = slot.Item.MakeIndex;
        for (int i = 0; i < _slots.Length; i++)
        {
            if (!_slots[i].HasItem || _slots[i].Item.MakeIndex != makeIndex)
                continue;

            _slots[i] = slot;
            slotIndex = i;
            return true;
        }

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].HasItem)
                continue;

            _slots[i] = slot;
            slotIndex = i;
            return true;
        }

        return false;
    }

    private bool TryRestoreToPreferredSlot(StallSlot slot, int sourceSlotIndex, out int slotIndex)
    {
        slotIndex = -1;
        if (!slot.HasItem || (uint)sourceSlotIndex >= (uint)_slots.Length)
            return false;

        if (_slots[sourceSlotIndex].HasItem)
            return false;

        _slots[sourceSlotIndex] = slot;
        slotIndex = sourceSlotIndex;
        return true;
    }

    private void ResetBagStallFlags()
    {
        ReadOnlySpan<ClientItem> bagSlots = _world.BagSlots;
        for (int i = 0; i < bagSlots.Length; i++)
        {
            ClientItem item = bagSlots[i];
            if (item.MakeIndex == 0)
                continue;

            if (item.S.NeedIdentify < 4)
                continue;

            ClientItem updated = item;
            updated.S.NeedIdentify = 0;
            _ = _world.TryApplyUpdateBagItem(EncodeClientItem(updated), out _);
        }
    }

    private bool TryUpdateBagStallItem(ClientItem referenceItem, byte needIdentify)
    {
        if (referenceItem.MakeIndex == 0 || string.IsNullOrWhiteSpace(referenceItem.NameString))
            return false;

        ReadOnlySpan<ClientItem> bagSlots = _world.BagSlots;
        for (int i = bagSlots.Length - 1; i >= 6; i--)
        {
            ClientItem item = bagSlots[i];
            if (item.MakeIndex != referenceItem.MakeIndex)
                continue;

            if (!string.Equals(item.NameString, referenceItem.NameString, StringComparison.Ordinal))
                continue;

            ClientItem updated = item;
            updated.S.NeedIdentify = needIdentify;
            return _world.TryApplyUpdateBagItem(EncodeClientItem(updated), out _);
        }

        return false;
    }

    private static string EncodeClientItem(ClientItem item)
    {
        ReadOnlySpan<byte> bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(ref item, 1));
        return EdCode.EncodeBuffer(bytes);
    }
}
