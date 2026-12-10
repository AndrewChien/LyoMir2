using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class MerchantSellDialogSystem
{
    private const long QueryDelayMs = 500;
    private const long LegacyNpcClickIntervalMs = 500;
    private const string GoldName = "金币";

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _queryPendingAtMs;
    private long _nextActionAllowedMs;
    private int _lastQueriedMakeIndex;
    private int _selectedSourceSlot = -1;
    private int _waitingSourceSlot = -1;

    public MerchantSellDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public int MerchantId { get; private set; }
    public MirMerchantMode Mode { get; private set; }
    public ClientItem SelectedItem { get; private set; }
    public int SelectedMakeIndex => SelectedItem.MakeIndex;
    public bool Waiting { get; private set; }
    public ClientItem WaitingItem { get; private set; }
    public long LastQueryMs { get; private set; }
    public long LastSendMs { get; private set; }
    public long QueryPendingSinceMs => _queryPendingAtMs;
    public string Status { get; private set; } = string.Empty;

    public void Open(int merchantId, MirMerchantMode mode, bool logUi, bool forceReset = false)
    {
        if (mode is not MirMerchantMode.Sell and not MirMerchantMode.Repair and not MirMerchantMode.MaketSell)
            throw new ArgumentOutOfRangeException(nameof(mode), mode, "Only sell, repair, and market sell modes are supported.");

        bool sameDialog = !forceReset && Visible && MerchantId == merchantId && Mode == mode;
        if (!sameDialog)
            Close(restoreSelectedItem: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;
        Mode = mode;

        if (!sameDialog)
        {
            SelectedItem = default;
            LastQueryMs = 0;
            if (WaitingItem.MakeIndex == 0)
            {
                Waiting = false;
                LastSendMs = 0;
            }

            _queryPendingAtMs = 0;
            _lastQueriedMakeIndex = 0;
            _nextActionAllowedMs = 0;
            _selectedSourceSlot = -1;
            Status = string.Empty;
            ClearQuotes();
        }

        if (logUi)
            _log?.Invoke(mode switch
            {
                MirMerchantMode.Sell => $"[merchant-sell] dialog opened merchant={merchantId}",
                MirMerchantMode.Repair => $"[merchant-repair] dialog opened merchant={merchantId}",
                MirMerchantMode.MaketSell => $"[market] sell dialog opened merchant={merchantId}",
                _ => $"[merchant-sell] dialog opened merchant={merchantId}"
            });
    }

    public void Close(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
            RestoreSelectedToBag();
        else
        {
            SelectedItem = default;
            _selectedSourceSlot = -1;
        }

        Visible = false;
        MerchantId = 0;
        Mode = MirMerchantMode.None;
        LastQueryMs = 0;
        if (WaitingItem.MakeIndex == 0)
        {
            Waiting = false;
            LastSendMs = 0;
        }

        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _nextActionAllowedMs = 0;
        _selectedSourceSlot = -1;
        Status = string.Empty;
        ClearQuotes();

        if (logUi)
            _log?.Invoke("[merchant-sell] dialog closed");
    }

    public void Reset()
    {
        Visible = false;
        MerchantId = 0;
        Mode = MirMerchantMode.None;
        SelectedItem = default;
        Waiting = false;
        WaitingItem = default;
        LastQueryMs = 0;
        LastSendMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _nextActionAllowedMs = 0;
        Status = string.Empty;
        _selectedSourceSlot = -1;
        _waitingSourceSlot = -1;
        ClearQuotes();
    }

    public void ClearSelection(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
            RestoreSelectedToBag();
        else
        {
            SelectedItem = default;
            _selectedSourceSlot = -1;
        }

        LastQueryMs = 0;
        if (WaitingItem.MakeIndex == 0)
            LastSendMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _selectedSourceSlot = -1;
        Status = string.Empty;
        ClearQuotes();

        if (logUi)
            _log?.Invoke("[merchant-sell] selection cleared");
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi, long? nowMs = null)
    {
        if (!Visible || Waiting)
            return false;

        if (clicked.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex != 0 && SelectedItem.MakeIndex == clicked.MakeIndex)
            return true;

        SelectItem(slotIndex, clicked, logUi ? $"bagSlot={slotIndex}" : null, nowMs);
        return true;
    }

    public bool TryTakeSlotItem(out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible || Waiting)
            return false;

        item = SelectedItem;
        if (item.MakeIndex == 0)
            return false;

        SelectedItem = default;
        LastQueryMs = 0;
        LastSendMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _selectedSourceSlot = -1;
        Status = string.Empty;
        ClearQuotes();

        if (logUi)
            _log?.Invoke($"[merchant-sell] picked slot makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool TryPlaceDraggedItem(ClientItem dragged, out ClientItem displaced, bool logUi, long? nowMs = null)
    {
        displaced = default;
        if (!Visible || Waiting)
            return false;

        if (dragged.MakeIndex == 0)
            return false;

        ClientItem selected = dragged;
        if (_world.TryRemoveBagItemByMakeIndex(dragged.MakeIndex, out ClientItem removed))
            selected = removed;

        displaced = SelectedItem;
        SetSelectedItem(selected, sourceSlot: -1, nowMs);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[merchant-sell] swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[merchant-sell] placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public bool TryPlaceDraggedStackItem(ClientItem dragged, int count, out ClientItem remainder, out ClientItem displaced, bool logUi, long? nowMs = null)
    {
        remainder = default;
        displaced = default;

        if (!Visible || Waiting)
            return false;

        if (dragged.MakeIndex == 0 || dragged.S.Overlap <= 0 || dragged.Dura <= 0)
            return false;

        count = Math.Clamp(count, 0, dragged.Dura);
        if (count <= 0)
            return false;

        ClientItem source = dragged;
        if (_world.TryRemoveBagItemByMakeIndex(dragged.MakeIndex, out ClientItem removed))
            source = removed;

        if (count > source.Dura)
            count = source.Dura;

        ClientItem selected = source;
        selected.Dura = unchecked((ushort)count);
        selected.DuraMax = selected.Dura;

        if (source.Dura > count)
        {
            remainder = source;
            remainder.Dura = unchecked((ushort)(source.Dura - count));
            remainder.DuraMax = remainder.Dura;
        }

        displaced = SelectedItem;
        SetSelectedItem(selected, sourceSlot: -1, nowMs);

        if (remainder.MakeIndex != 0)
            RestoreBagItemWithPreferredSlot(remainder, -1);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[merchant-sell] stacked swap count={count} in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[merchant-sell] stacked place makeIndex={selected.MakeIndex} count={count} remainder={remainder.Dura}");
        }

        return true;
    }

    public void RestoreDraggedItem(ClientItem item, bool logUi, long? nowMs = null)
    {
        if (item.MakeIndex == 0)
            return;

        if (!Visible || Waiting || SelectedItem.MakeIndex != 0)
        {
            RestoreBagItemWithPreferredSlot(item, -1);
            if (logUi)
                _log?.Invoke($"[merchant-sell] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SetSelectedItem(item, sourceSlot: -1, nowMs);

        if (logUi)
            _log?.Invoke($"[merchant-sell] dragged item restored to slot makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public void Tick(long nowMs, CancellationToken token)
    {
        if (!Visible || Waiting || SelectedItem.MakeIndex == 0 || Mode == MirMerchantMode.MaketSell)
            return;

        if (_lastQueriedMakeIndex == SelectedItem.MakeIndex)
            return;

        if (_queryPendingAtMs <= 0 || nowMs - _queryPendingAtMs <= QueryDelayMs)
            return;

        SendQuery(nowMs, token);
    }

    public bool TrySend(CancellationToken token)
    {
        return TrySend(Environment.TickCount64, token);
    }

    public bool TrySend(long nowMs, CancellationToken token)
    {
        if (!Visible)
            return false;

        if (Mode == MirMerchantMode.MaketSell)
            return false;

        if (Waiting)
            return false;

        if (MerchantId <= 0)
        {
            _log?.Invoke("[merchant-sell] send ignored: merchant not set");
            return false;
        }

        ClientItem item = SelectedItem;
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
        {
            _log?.Invoke("[merchant-sell] send ignored: no item selected");
            return false;
        }

        if (nowMs < _nextActionAllowedMs)
            return false;

        _nextActionAllowedMs = nowMs + LegacyNpcClickIntervalMs;
        SelectedItem = default;
        Waiting = true;
        WaitingItem = item;
        _waitingSourceSlot = _selectedSourceSlot;
        _selectedSourceSlot = -1;
        LastQueryMs = 0;
        LastSendMs = nowMs;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        Status = string.Empty;
        ClearQuotes();

        ushort lo = unchecked((ushort)(item.MakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((item.MakeIndex >> 16) & 0xFFFF));
        ushort ident = Mode == MirMerchantMode.Repair ? Grobal2.CM_USERREPAIRITEM : Grobal2.CM_USERSELLITEM;
        ushort count = Mode == MirMerchantMode.Sell ? item.Dura : (ushort)0;
        string name = item.NameString;

        _ = _session.SendClientStringAsync(ident, MerchantId, lo, hi, count, name, token)
            .ContinueWith(
                t =>
                {
                    RestoreWaitingToBag();
                    Waiting = false;
                    LastSendMs = 0;
                    Status = string.Empty;
                    _log?.Invoke($"[merchant-sell] send failed: {t.Exception?.GetBaseException().Message}");
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke(Mode == MirMerchantMode.Repair
            ? $"[merchant-repair] CM_USERREPAIRITEM merchant={MerchantId} makeIndex={item.MakeIndex} '{name}'"
            : $"[merchant-sell] CM_USERSELLITEM merchant={MerchantId} makeIndex={item.MakeIndex} count={count} '{name}'");
        return true;
    }

    public void HandleSellPriceQuote(int price, bool logUi)
    {
        if (!Visible || Mode != MirMerchantMode.Sell || SelectedItem.MakeIndex == 0)
            return;

        Status = price > 0
            ? (SelectedItem.S.Overlap > 0
                ? $"{price * Math.Max(1, (int)SelectedItem.Dura)}{GoldName}"
                : $"{price}{GoldName}")
            : $"???? {GoldName}";
        _world.ApplySellPriceQuote(price);

        if (logUi)
            _log?.Invoke($"[merchant-sell] price quote={price}");
    }

    public void HandleRepairCostQuote(int cost, bool logUi)
    {
        if (!Visible || Mode != MirMerchantMode.Repair || SelectedItem.MakeIndex == 0)
            return;

        Status = cost >= 0 ? $"{cost} {GoldName}" : $"???? {GoldName}";
        _world.ApplyRepairCostQuote(cost);

        if (logUi)
            _log?.Invoke($"[merchant-repair] cost quote={cost}");
    }

    public void HandleSellOk(int goldAfter, bool logUi)
    {
        ClearWaitingAfterServerResult(logUi, $"sell ok gold={goldAfter}");
    }

    public void HandleSellFail(bool logUi)
    {
        RestoreWaitingToBag();
        Waiting = false;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke("[merchant-sell] sell failed, waiting item restored");
    }

    public void HandleSellCountOk(int remain, int sellCount, bool logUi)
    {
        ClientItem waiting = WaitingItem;
        if (waiting.MakeIndex == 0)
            return;

        if (waiting.S.Overlap > 0 && remain > 0)
        {
            ClientItem remaining = waiting;
            remaining.Dura = unchecked((ushort)Math.Clamp(remain, 0, ushort.MaxValue));
            remaining.DuraMax = remaining.Dura;
            if (!_world.TryApplyCounterItemChange(waiting.MakeIndex, remain, msgNum: 0, waiting.NameString, allowDealItems: false, out _))
                RestoreBagItemWithPreferredSlot(remaining, _waitingSourceSlot);
        }
        else if (waiting.S.Overlap > 0 && remain <= 0)
        {
            _ = _world.TryApplyCounterItemChange(waiting.MakeIndex, 0, msgNum: 0, waiting.NameString, allowDealItems: false, out _);
        }

        ClearWaitingAfterServerResult(logUi, $"sell count ok remain={remain} sellCount={sellCount}");
    }

    public void HandleSellCountFail(bool logUi)
    {
        HandleSellFail(logUi);
    }

    public void HandleRepairOk(int dura, int duraMax, bool logUi)
    {
        ClientItem waiting = WaitingItem;
        if (waiting.MakeIndex == 0)
            return;

        waiting.Dura = unchecked((ushort)Math.Clamp(dura, 0, ushort.MaxValue));
        waiting.DuraMax = unchecked((ushort)Math.Clamp(duraMax, 0, ushort.MaxValue));
        RestoreBagItemWithPreferredSlot(waiting, _waitingSourceSlot);
        ClearWaitingAfterServerResult(logUi, $"repair ok dura={dura}/{duraMax}");
    }

    public void HandleRepairFail(bool logUi)
    {
        RestoreWaitingToBag();
        Waiting = false;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke("[merchant-repair] repair failed, waiting item restored");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == item.MakeIndex)
        {
            SelectedItem = item;
            if (logUi)
                _log?.Invoke($"[merchant-sell] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[merchant-sell] waiting item updated makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        return false;
    }

    public bool HandleBagItemRemoved(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == item.MakeIndex)
        {
            SelectedItem = default;
            LastQueryMs = 0;
            LastSendMs = 0;
            _queryPendingAtMs = 0;
            _lastQueriedMakeIndex = 0;
            _selectedSourceSlot = -1;
            Status = string.Empty;
            ClearQuotes();
            if (logUi)
                _log?.Invoke($"[merchant-sell] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            return ClearWaitingAfterServerResult(logUi, $"removed makeIndex={item.MakeIndex} '{item.NameString}'");
        }

        return false;
    }

    public bool HandleCounterItemChanged(int makeIndex, int count, string name, bool logUi)
    {
        if (makeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == makeIndex)
        {
            ClientItem item = SelectedItem;
            item.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
            SelectedItem = item;
            if (logUi)
                _log?.Invoke($"[merchant-sell] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        if (WaitingItem.MakeIndex == makeIndex)
        {
            ClientItem item = WaitingItem;
            item.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[merchant-sell] waiting item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        return false;
    }

    private void SelectItem(int sourceSlot, ClientItem clicked, string? source, long? nowMs)
    {
        RestoreSelectedToBag();

        ClientItem selected = clicked;
        if (_world.TryRemoveBagItemByMakeIndex(clicked.MakeIndex, out ClientItem removed))
            selected = removed;

        SetSelectedItem(selected, sourceSlot, nowMs);
        _log?.Invoke(source == null
            ? $"[merchant-sell] selected makeIndex={selected.MakeIndex} '{selected.NameString}'"
            : $"[merchant-sell] selected {source} makeIndex={selected.MakeIndex} '{selected.NameString}'");
    }

    private void SetSelectedItem(ClientItem item, int sourceSlot, long? nowMs)
    {
        SelectedItem = item;
        _selectedSourceSlot = sourceSlot;
        LastQueryMs = 0;
        LastSendMs = 0;
        _queryPendingAtMs = nowMs ?? Environment.TickCount64;
        _lastQueriedMakeIndex = 0;
        Status = string.Empty;
        ClearQuotes();
    }

    private void SendQuery(long nowMs, CancellationToken token)
    {
        ClientItem item = SelectedItem;
        if (MerchantId <= 0 || item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return;

        LastQueryMs = nowMs;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = item.MakeIndex;

        ushort lo = unchecked((ushort)(item.MakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((item.MakeIndex >> 16) & 0xFFFF));
        ushort ident = Mode == MirMerchantMode.Repair
            ? Grobal2.CM_MERCHANTQUERYREPAIRCOST
            : Grobal2.CM_MERCHANTQUERYSELLPRICE;

        _ = _session.SendClientStringAsync(ident, MerchantId, lo, hi, 0, item.NameString, token)
            .ContinueWith(
                t => _log?.Invoke($"[merchant-sell] query send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke(Mode == MirMerchantMode.Repair
            ? $"[merchant-repair] CM_MERCHANTQUERYREPAIRCOST merchant={MerchantId} makeIndex={item.MakeIndex} '{item.NameString}'"
            : $"[merchant-sell] CM_MERCHANTQUERYSELLPRICE merchant={MerchantId} makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    private void RestoreSelectedToBag()
    {
        ClientItem selected = SelectedItem;
        if (selected.MakeIndex == 0)
            return;

        RestoreBagItemWithPreferredSlot(selected, _selectedSourceSlot);
        SelectedItem = default;
        _selectedSourceSlot = -1;
    }

    private void RestoreWaitingToBag()
    {
        ClientItem waiting = WaitingItem;
        if (waiting.MakeIndex == 0)
            return;

        RestoreBagItemWithPreferredSlot(waiting, _waitingSourceSlot);
        WaitingItem = default;
        _waitingSourceSlot = -1;
    }

    private bool ClearWaitingAfterServerResult(bool logUi, string source)
    {
        WaitingItem = default;
        Waiting = false;
        LastSendMs = 0;
        LastQueryMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _nextActionAllowedMs = 0;
        _waitingSourceSlot = -1;
        Status = string.Empty;
        ClearQuotes();

        if (logUi)
            _log?.Invoke($"[merchant-sell] waiting item cleared: {source}");

        return true;
    }

    private void ClearQuotes()
    {
        _world.ApplySellPriceQuote(0);
        _world.ApplyRepairCostQuote(0);
    }

    private void RestoreBagItemWithPreferredSlot(ClientItem item, int preferredSlot)
    {
        if (preferredSlot >= 0)
        {
            _world.RestoreBagItem(item, preferredSlot);
            return;
        }

        _world.RestoreBagItem(item);
    }
}
