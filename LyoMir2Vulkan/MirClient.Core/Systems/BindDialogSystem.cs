using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class BindDialogSystem
{
    private const long LegacyNpcClickIntervalMs = 500;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _nextActionAllowedMs;

    public BindDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public int MerchantId { get; private set; }
    public bool Unbind { get; private set; }
    public ClientItem SelectedItem { get; private set; }
    public int SelectedMakeIndex => SelectedItem.MakeIndex;
    public bool Waiting { get; private set; }
    public ClientItem WaitingItem { get; private set; }
    public long LastSendMs { get; private set; }

    public void Open(int merchantId, bool unbind, bool logUi)
    {
        Close(restoreSelectedItem: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;
        Unbind = unbind;
        SelectedItem = default;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;

        if (logUi)
        {
            _log?.Invoke(unbind
                ? $"[ui] unbind dialog opened merchant={merchantId}"
                : $"[ui] bind dialog opened merchant={merchantId}");
        }
    }

    public void Close(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
        {
            RestoreSelectedToBag();
            RestoreWaitingToBag();
        }
        else
        {
            SelectedItem = default;
            WaitingItem = default;
        }

        Visible = false;
        MerchantId = 0;
        Unbind = false;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Waiting = false;

        if (logUi)
            _log?.Invoke("[ui] bind dialog closed");
    }

    public void Reset()
    {
        Visible = false;
        MerchantId = 0;
        Unbind = false;
        SelectedItem = default;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Waiting = false;
        WaitingItem = default;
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

    public bool TryTakeSlotItem(out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible || Waiting)
            return false;

        item = SelectedItem;
        if (item.MakeIndex == 0)
            return false;

        SelectedItem = default;

        if (logUi)
            _log?.Invoke($"[bind] picked slot makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool TryPlaceDraggedItem(ClientItem dragged, out ClientItem displaced, bool logUi)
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
        SelectedItem = selected;
        LastSendMs = 0;

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[bind] swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[bind] placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public bool TryPlaceDraggedStackItem(ClientItem dragged, int count, out ClientItem remainder, out ClientItem displaced, bool logUi)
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
        SelectedItem = selected;
        LastSendMs = 0;

        if (remainder.MakeIndex != 0)
            _world.RestoreBagItem(remainder);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[bind] stacked swap count={count} in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[bind] stacked place makeIndex={selected.MakeIndex} count={count} remainder={remainder.Dura}");
        }

        return true;
    }

    public void RestoreDraggedItem(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        if (!Visible || Waiting || SelectedItem.MakeIndex != 0)
        {
            _world.RestoreBagItem(item);
            if (logUi)
                _log?.Invoke($"[bind] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SelectedItem = item;
        LastSendMs = 0;

        if (logUi)
            _log?.Invoke($"[bind] dragged item restored to slot makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible)
            return false;

        if (Waiting)
            return true;

        if (clicked.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex != 0 && SelectedItem.MakeIndex == clicked.MakeIndex)
            return true;

        RestoreSelectedToBag();

        ClientItem selected = clicked;
        if (_world.TryRemoveBagItemByMakeIndex(clicked.MakeIndex, out ClientItem removed))
            selected = removed;

        SelectedItem = selected;
        LastSendMs = 0;

        if (logUi)
            _log?.Invoke($"[bind] selected slot={slotIndex} makeIndex={SelectedItem.MakeIndex} '{SelectedItem.NameString}'");

        return true;
    }

    public bool TrySendSelect(CancellationToken token)
    {
        return TrySendSelect(Environment.TickCount64, token);
    }

    public bool TrySendSelect(long nowMs, CancellationToken token)
    {
        if (!Visible)
            return false;

        if (MerchantId <= 0)
        {
            _log?.Invoke("[bind] send ignored: merchant not set");
            return false;
        }

        if (Waiting)
        {
            _log?.Invoke("[bind] send ignored: waiting server");
            return false;
        }

        if (SelectedItem.MakeIndex == 0)
        {
            _log?.Invoke("[bind] send ignored: no item selected");
            return false;
        }

        if (nowMs < _nextActionAllowedMs)
            return false;

        _nextActionAllowedMs = nowMs + LegacyNpcClickIntervalMs;
        LastSendMs = nowMs;

        ClientItem selected = SelectedItem;
        SelectedItem = default;

        Waiting = true;
        WaitingItem = selected;

        int makeIndex = selected.MakeIndex;
        ushort lo = unchecked((ushort)(makeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((makeIndex >> 16) & 0xFFFF));
        ushort idx = (ushort)(Unbind ? 1 : 0);
        string name = selected.NameString;

        _ = _session.SendClientStringAsync(Grobal2.CM_QUERYBINDITEM, MerchantId, lo, hi, idx, name, token)
            .ContinueWith(
                t => _log?.Invoke($"[bind] CM_QUERYBINDITEM send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke(Unbind
            ? $"[bind] CM_QUERYBINDITEM(unbind) merchant={MerchantId} makeIndex={makeIndex} '{name}'"
            : $"[bind] CM_QUERYBINDITEM(bind) merchant={MerchantId} makeIndex={makeIndex} '{name}'");
        return true;
    }

    public void HandleServerResult(int code, bool logUi)
    {
        if (!Waiting || WaitingItem.MakeIndex == 0)
            return;

        ClientItem item = WaitingItem;
        Waiting = false;
        WaitingItem = default;
        LastSendMs = 0;

        if (code >= 0)
            item.S.Binded = (byte)(code != 0 ? 1 : 0);

        _world.RestoreBagItem(item);

        if (logUi)
            _log?.Invoke($"[bind] result code={code} restored makeIndex={item.MakeIndex} bound={(item.S.Binded != 0 ? 1 : 0)}");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == item.MakeIndex)
        {
            SelectedItem = item;
            if (logUi)
                _log?.Invoke($"[bind] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[bind] waiting item updated makeIndex={item.MakeIndex} '{item.NameString}'");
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
            LastSendMs = 0;
            if (logUi)
                _log?.Invoke($"[bind] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            WaitingItem = default;
            Waiting = false;
            LastSendMs = 0;
            if (logUi)
                _log?.Invoke($"[bind] waiting item removed makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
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
                _log?.Invoke($"[bind] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        if (WaitingItem.MakeIndex == makeIndex)
        {
            ClientItem item = WaitingItem;
            item.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[bind] waiting item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        return false;
    }
}
