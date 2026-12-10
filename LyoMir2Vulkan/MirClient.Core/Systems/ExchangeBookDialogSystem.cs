using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class ExchangeBookDialogSystem
{
    private const long QueryDelayMs = 500;
    private const long ActionCooldownMs = 250;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;
    private long _queryPendingAtMs;
    private int _lastQueriedMakeIndex;

    public ExchangeBookDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public int MerchantId { get; private set; }
    public ClientItem SelectedItem { get; private set; }
    public int SelectedMakeIndex => SelectedItem.MakeIndex;
    public bool Waiting { get; private set; }
    public ClientItem WaitingItem { get; private set; }
    public long LastQueryMs { get; private set; }
    public long LastSendMs { get; private set; }
    public long QueryPendingSinceMs => _queryPendingAtMs;
    public string Status { get; private set; } = string.Empty;

    public void Open(int merchantId, bool logUi)
    {
        Close(restoreSelectedItem: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;
        SelectedItem = default;
        Waiting = WaitingItem.MakeIndex != 0;
        LastQueryMs = 0;
        if (!Waiting)
            LastSendMs = 0;
        Status = "请放上装备";
        _lastActionMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        if (logUi)
            _log?.Invoke($"[exbook] dialog opened merchant={merchantId}");
    }

    public void Close(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
            RestoreSelectedToBag();
        else
            SelectedItem = default;

        Visible = false;
        MerchantId = 0;
        LastQueryMs = 0;
        if (WaitingItem.MakeIndex == 0)
        {
            Waiting = false;
            LastSendMs = 0;
        }
        Status = string.Empty;
        _lastActionMs = 0;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        if (logUi)
            _log?.Invoke("[exbook] dialog closed");
    }

    public void ClearSelection(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
            RestoreSelectedToBag();
        else
            SelectedItem = default;

        Waiting = WaitingItem.MakeIndex != 0;
        LastQueryMs = 0;
        if (!Waiting)
            LastSendMs = 0;
        Status = "请放上装备";
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        if (logUi)
            _log?.Invoke("[exbook] selection cleared");
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi, long? nowMs = null)
    {
        if (!Visible || Waiting)
            return false;

        if (clicked.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex != 0 && SelectedItem.MakeIndex == clicked.MakeIndex)
            return true;

        SelectItem(clicked, logUi ? $"bagSlot={slotIndex}" : null, nowMs);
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
        Status = "请放上装备";
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        if (logUi)
            _log?.Invoke($"[exbook] picked slot makeIndex={item.MakeIndex} '{item.NameString}'");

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
        SetSelectedItem(selected, nowMs);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[exbook] swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[exbook] placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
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
        SetSelectedItem(selected, nowMs);

        if (remainder.MakeIndex != 0)
            _world.RestoreBagItem(remainder);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[exbook] stacked swap count={count} in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[exbook] stacked place makeIndex={selected.MakeIndex} count={count} remainder={remainder.Dura}");
        }

        return true;
    }

    public void RestoreDraggedItem(ClientItem item, bool logUi, long? nowMs = null)
    {
        if (item.MakeIndex == 0)
            return;

        if (!Visible || Waiting || SelectedItem.MakeIndex != 0)
        {
            _world.RestoreBagItem(item);
            if (logUi)
                _log?.Invoke($"[exbook] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SetSelectedItem(item, nowMs);

        if (logUi)
            _log?.Invoke($"[exbook] dragged item restored to slot makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public void Tick(long nowMs, CancellationToken token)
    {
        if (!Visible || Waiting || SelectedItem.MakeIndex == 0)
            return;

        if (_lastQueriedMakeIndex == SelectedItem.MakeIndex)
            return;

        if (_queryPendingAtMs <= 0 || nowMs - _queryPendingAtMs <= QueryDelayMs)
            return;

        SendQuery(nowMs, token);
    }

    public void TrySendExchange(CancellationToken token)
    {
        if (!Visible)
            return;

        if (Waiting)
            return;

        if (MerchantId <= 0)
        {
            Status = "商人不存在。";
            _log?.Invoke("[exbook] send ignored: merchant not set");
            return;
        }

        ClientItem item = SelectedItem;
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
        {
            Status = "请放上装备";
            _log?.Invoke("[exbook] send ignored: no item selected");
            return;
        }

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return;

        _lastActionMs = nowMs;
        SelectedItem = default;
        Waiting = true;
        WaitingItem = item;
        LastQueryMs = 0;
        LastSendMs = nowMs;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        ushort lo = unchecked((ushort)(item.MakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((item.MakeIndex >> 16) & 0xFFFF));

        _ = _session.SendClientStringAsync(Grobal2.CM_ExchangeBook, MerchantId, lo, hi, item.Dura, item.NameString, token)
            .ContinueWith(
                t =>
                {
                    RestoreWaitingToBag();
                    Waiting = false;
                    LastSendMs = 0;
                    Status = "装备兑换发送失败。";
                    _log?.Invoke($"[exbook] CM_ExchangeBook send failed: {t.Exception?.GetBaseException().Message}");
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        Status = "已发送：装备兑换卷轴碎片";
        _log?.Invoke($"[exbook] CM_ExchangeBook merchant={MerchantId} makeIndex={item.MakeIndex} count={item.Dura} '{item.NameString}'");
    }

    public void HandleExchangeFail(int code, bool logUi)
    {
        RestoreWaitingToBag();
        Waiting = false;
        LastSendMs = 0;
        Status = DescribeExchangeFail(code);

        if (logUi)
            _log?.Invoke($"[exbook] exchange failed code={code}");
    }

    public void HandleBookCountQuote(int bookCount, bool logUi)
    {
        if (!Visible || SelectedItem.MakeIndex == 0)
            return;

        Status = DescribeBookCountQuote(bookCount, SelectedItem);

        if (logUi)
            _log?.Invoke($"[exbook] book count quote={bookCount}");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == item.MakeIndex)
        {
            SelectedItem = item;

            if (logUi)
                _log?.Invoke($"[exbook] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");

            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            WaitingItem = item;

            if (logUi)
                _log?.Invoke($"[exbook] waiting item updated makeIndex={item.MakeIndex} '{item.NameString}'");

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
            Status = "请放上装备";
            _queryPendingAtMs = 0;
            _lastQueriedMakeIndex = 0;
            _world.ApplyBookCountQuote(0);

            if (WaitingItem.MakeIndex == 0)
                Waiting = false;

            if (logUi)
                _log?.Invoke($"[exbook] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");

            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            return ClearWaitingAfterServerConsume(logUi, $"removed makeIndex={item.MakeIndex} '{item.NameString}'");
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
                _log?.Invoke($"[exbook] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");

            return true;
        }

        if (WaitingItem.MakeIndex == makeIndex)
        {
            if (!string.IsNullOrWhiteSpace(name) &&
                !string.Equals(WaitingItem.NameString, name, StringComparison.Ordinal))
            {
                return false;
            }

            if (count > 0 && !BagContainsMatchingItem(makeIndex, name))
                return false;

            return ClearWaitingAfterServerConsume(logUi, $"counter changed makeIndex={makeIndex} count={count} name='{name}'");
        }

        return false;
    }

    private void SelectItem(ClientItem clicked, string? source, long? nowMs)
    {
        RestoreSelectedToBag();

        ClientItem selected = clicked;
        if (_world.TryRemoveBagItemByMakeIndex(clicked.MakeIndex, out ClientItem removed))
            selected = removed;

        SetSelectedItem(selected, nowMs);
        _log?.Invoke(source == null
            ? $"[exbook] selected makeIndex={selected.MakeIndex} '{selected.NameString}'"
            : $"[exbook] selected {source} makeIndex={selected.MakeIndex} '{selected.NameString}'");
    }

    private void RestoreSelectedToBag()
    {
        ClientItem selected = SelectedItem;
        if (selected.MakeIndex == 0)
            return;

        _world.RestoreBagItem(selected);
        SelectedItem = default;
    }

    private void RestoreWaitingToBag()
    {
        ClientItem waiting = WaitingItem;
        if (waiting.MakeIndex == 0)
            return;

        _world.RestoreBagItem(waiting);
        WaitingItem = default;
    }

    private bool BagContainsMatchingItem(int makeIndex, string name)
    {
        bool requireName = !string.IsNullOrWhiteSpace(name);
        ReadOnlySpan<ClientItem> slots = _world.BagSlots;
        for (int i = 0; i < slots.Length; i++)
        {
            ClientItem item = slots[i];
            if (item.MakeIndex != makeIndex)
                continue;

            if (requireName && !string.Equals(item.NameString, name, StringComparison.Ordinal))
                continue;

            return true;
        }

        return false;
    }

    private bool ClearWaitingAfterServerConsume(bool logUi, string source)
    {
        WaitingItem = default;
        Waiting = false;
        LastSendMs = 0;
        LastQueryMs = 0;
        Status = Visible ? "请放上装备" : string.Empty;
        _queryPendingAtMs = 0;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);

        if (logUi)
            _log?.Invoke($"[exbook] waiting item consumed by server {source}");

        return true;
    }

    private void SetSelectedItem(ClientItem item, long? nowMs = null)
    {
        SelectedItem = item;
        Waiting = false;
        LastQueryMs = 0;
        LastSendMs = 0;
        Status = string.Empty;
        _queryPendingAtMs = nowMs ?? Environment.TickCount64;
        _lastQueriedMakeIndex = 0;
        _world.ApplyBookCountQuote(0);
    }

    private static string DescribeBookCountQuote(int bookCount, ClientItem item)
    {
        if (bookCount > 0)
        {
            int count = item.S.Overlap > 0
                ? bookCount * Math.Max(1, (int)item.Dura)
                : bookCount;
            return $"换: {count}卷轴碎片";
        }

        return bookCount switch
        {
            0 => "不可以兑换",
            -1 => "不是装备类",
            -2 => "装备级别太低",
            -3 => "装备级别太高",
            _ => "不可以兑换"
        };
    }

    private static string DescribeExchangeFail(int code) => code switch
    {
        -1 => "[失败] 摆摊中，不能操作",
        -2 => "[失败] 物品已经绑定他人",
        -3 => "[失败] 禁止出售的物品，也不能更换卷轴碎片",
        -4 => "[失败] 更换卷轴碎片失败",
        -5 => "[失败] 该不是装备类",
        -6 => "[失败] 该装备级别太低",
        -7 => "[失败] 该装备级别太高",
        _ => code == 0 ? "[失败] 更换卷轴碎片失败" : $"[失败] 更换卷轴碎片失败({code})"
    };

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

        _ = _session.SendClientStringAsync(Grobal2.CM_MERCHANTQUERYEXCHGBOOK, MerchantId, lo, hi, 0, item.NameString, token)
            .ContinueWith(
                t => _log?.Invoke($"[exbook] CM_MERCHANTQUERYEXCHGBOOK send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke($"[exbook] CM_MERCHANTQUERYEXCHGBOOK merchant={MerchantId} makeIndex={item.MakeIndex} '{item.NameString}'");
    }
}
