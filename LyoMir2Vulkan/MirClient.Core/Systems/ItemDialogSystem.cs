using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class ItemDialogSystem
{
    private const long LegacyNpcClickIntervalMs = 500;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _nextActionAllowedMs;

    public ItemDialogSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool Visible { get; private set; }
    public int MerchantId { get; private set; }
    public string Prompt { get; private set; } = string.Empty;
    public ClientItem SelectedItem { get; private set; }
    public int SelectedMakeIndex => SelectedItem.MakeIndex;
    public long LastSendMs { get; private set; }

    public void Open(int merchantId, string? prompt, bool logUi)
    {
        Close(restoreSelectedItem: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;
        Prompt = prompt ?? string.Empty;
        SelectedItem = default;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;

        if (logUi)
            _log?.Invoke($"[ui] item dialog opened merchant={merchantId} prompt='{Prompt}'");
    }

    public void Close(bool restoreSelectedItem, bool logUi)
    {
        if (restoreSelectedItem)
            RestoreSelectedToBag();
        else
            SelectedItem = default;

        Visible = false;
        MerchantId = 0;
        Prompt = string.Empty;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;

        if (logUi)
            _log?.Invoke("[ui] item dialog closed");
    }

    public void ClearSelectionWithoutRestore() => SelectedItem = default;

    public bool TryTakeSlotItem(out ClientItem item, bool logUi)
    {
        item = default;
        if (!Visible)
            return false;

        item = SelectedItem;
        if (item.MakeIndex == 0)
            return false;

        SelectedItem = default;
        LastSendMs = 0;

        if (logUi)
            _log?.Invoke($"[itemdlg] picked slot makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool TryPlaceDraggedItem(ClientItem dragged, out ClientItem displaced, bool logUi)
    {
        displaced = default;
        if (!Visible)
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
                _log?.Invoke($"[itemdlg] swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[itemdlg] placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
        }

        return true;
    }

    public bool TryPlaceDraggedStackItem(ClientItem dragged, int count, out ClientItem remainder, out ClientItem displaced, bool logUi)
    {
        remainder = default;
        displaced = default;

        if (!Visible)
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
                _log?.Invoke($"[itemdlg] stacked swap count={count} in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[itemdlg] stacked place makeIndex={selected.MakeIndex} count={count} remainder={remainder.Dura}");
        }

        return true;
    }

    public void RestoreDraggedItem(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        if (!Visible || SelectedItem.MakeIndex != 0)
        {
            _world.RestoreBagItem(item);
            if (logUi)
                _log?.Invoke($"[itemdlg] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SelectedItem = item;
        LastSendMs = 0;

        if (logUi)
            _log?.Invoke($"[itemdlg] dragged item restored to slot makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    private void RestoreSelectedToBag()
    {
        ClientItem selected = SelectedItem;
        if (selected.MakeIndex == 0)
            return;

        _world.RestoreBagItem(selected);
        SelectedItem = default;
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible)
            return false;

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
            _log?.Invoke($"[itemdlg] selected slot={slotIndex} makeIndex={SelectedItem.MakeIndex} '{SelectedItem.NameString}'");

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
            _log?.Invoke("[itemdlg] send ignored: merchant not set");
            return false;
        }

        if (SelectedItem.MakeIndex == 0)
        {
            _log?.Invoke("[itemdlg] send ignored: no item selected");
            return false;
        }

        if (nowMs < _nextActionAllowedMs)
            return false;

        _nextActionAllowedMs = nowMs + LegacyNpcClickIntervalMs;
        LastSendMs = nowMs;

        int makeIndex = SelectedItem.MakeIndex;
        ushort lo = unchecked((ushort)(makeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((makeIndex >> 16) & 0xFFFF));
        string name = SelectedItem.NameString;

        _ = _session.SendClientStringAsync(Grobal2.CM_ITEMDLGSELECT, MerchantId, lo, hi, 0, name, token)
            .ContinueWith(
                t => _log?.Invoke($"[itemdlg] CM_ITEMDLGSELECT send failed: {t.Exception?.GetBaseException().Message}"),
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke($"[itemdlg] CM_ITEMDLGSELECT merchant={MerchantId} makeIndex={makeIndex} '{name}'");
        return true;
    }

    public void HandleServerSelect(int recog, ushort param, bool logUi)
    {
        if (!Visible)
            return;

        if (param == 255)
            ClearSelectionWithoutRestore();

        if (recog == 0)
            Close(restoreSelectedItem: true, logUi: logUi);
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0 || SelectedItem.MakeIndex != item.MakeIndex)
            return false;

        SelectedItem = item;

        if (logUi)
            _log?.Invoke($"[itemdlg] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool HandleBagItemRemoved(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0 || SelectedItem.MakeIndex != item.MakeIndex)
            return false;

        SelectedItem = default;
        LastSendMs = 0;

        if (logUi)
            _log?.Invoke($"[itemdlg] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");

        return true;
    }

    public bool HandleCounterItemChanged(int makeIndex, int count, string name, bool logUi)
    {
        if (makeIndex == 0 || SelectedItem.MakeIndex != makeIndex)
            return false;

        ClientItem item = SelectedItem;
        item.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
        SelectedItem = item;

        if (logUi)
            _log?.Invoke($"[itemdlg] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");

        return true;
    }
}
