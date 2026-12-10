using System.Globalization;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class StorageSystem
{
    public readonly record struct TakeBackCountPrompt(string Title, string Prompt, string InitialValue);
    public readonly record struct TakeBackCountDecision(bool ShouldSend, ushort Count);

    private const long LegacyNpcClickIntervalMs = 500;
    private const int StoragePartialSuccessCode = 3;
    public const string TakeBackCountPromptTitle = "仓库";

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _nextActionAllowedMs;
    private int _selectedSourceSlot = -1;
    private int _waitingSourceSlot = -1;

    public StorageSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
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
    public long LastSendMs { get; private set; }
    public long NextActionAllowedMs => _nextActionAllowedMs;
    public string Status { get; private set; } = string.Empty;

    public static bool ShouldPromptTakeBackCount(ClientItem item) =>
        item.S.Overlap > 0 && item.Dura > 1;

    public static TakeBackCountPrompt BuildTakeBackCountPrompt(ClientItem item) =>
        new(
            TakeBackCountPromptTitle,
            $"你想取回多少 {item.NameString} ？",
            item.Dura.ToString(CultureInfo.InvariantCulture));

    public static TakeBackCountDecision ResolveTakeBackCount(ClientItem item, bool confirmed, string? value)
    {
        if (item.S.Overlap <= 0)
            return new TakeBackCountDecision(true, 0);

        if (item.Dura <= 1)
            return new TakeBackCountDecision(true, 1);

        if (!confirmed)
            return new TakeBackCountDecision(false, 0);

        int count = ParseLegacyDialogInt(value);
        if (count > item.Dura)
            count = item.Dura;

        if (count <= 0)
            return new TakeBackCountDecision(false, 0);

        return new TakeBackCountDecision(true, unchecked((ushort)count));
    }

    public void Open(int merchantId, bool logUi, bool forceReset = false)
    {
        bool sameDialog = !forceReset && Visible && MerchantId == merchantId;
        if (!sameDialog)
            Close(restoreSelectedItem: true, logUi: false);

        Visible = true;
        MerchantId = merchantId;

        if (!sameDialog)
        {
            SelectedItem = default;
            if (WaitingItem.MakeIndex == 0)
            {
                Waiting = false;
                LastSendMs = 0;
            }

            _nextActionAllowedMs = 0;
            _selectedSourceSlot = -1;
            Status = string.Empty;
        }

        if (logUi)
            _log?.Invoke($"[storage] dialog opened merchant={merchantId}");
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
        if (WaitingItem.MakeIndex == 0)
        {
            Waiting = false;
            LastSendMs = 0;
        }

        _nextActionAllowedMs = 0;
        _selectedSourceSlot = -1;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke("[storage] dialog closed");
    }

    public void Reset()
    {
        Visible = false;
        MerchantId = 0;
        SelectedItem = default;
        Waiting = false;
        WaitingItem = default;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        _selectedSourceSlot = -1;
        _waitingSourceSlot = -1;
        Status = string.Empty;
    }

    public bool HandleBagClick(int slotIndex, ClientItem clicked, bool logUi)
    {
        if (!Visible || Waiting)
            return false;

        if (clicked.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex != 0 && SelectedItem.MakeIndex == clicked.MakeIndex)
            return true;

        SelectItem(slotIndex, clicked, logUi ? $"bagSlot={slotIndex}" : null);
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
        LastSendMs = 0;
        _selectedSourceSlot = -1;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[storage] picked slot makeIndex={item.MakeIndex} '{item.NameString}'");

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
        SetSelectedItem(selected, sourceSlot: -1);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[storage] swapped in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[storage] placed makeIndex={selected.MakeIndex} '{selected.NameString}'");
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
        SetSelectedItem(selected, sourceSlot: -1);

        if (remainder.MakeIndex != 0)
            RestoreBagItemWithPreferredSlot(remainder, -1);

        if (logUi)
        {
            if (displaced.MakeIndex != 0)
                _log?.Invoke($"[storage] stacked swap count={count} in makeIndex={selected.MakeIndex} out makeIndex={displaced.MakeIndex}");
            else
                _log?.Invoke($"[storage] stacked place makeIndex={selected.MakeIndex} count={count} remainder={remainder.Dura}");
        }

        return true;
    }

    public void RestoreDraggedItem(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return;

        if (!Visible || Waiting || SelectedItem.MakeIndex != 0)
        {
            RestoreBagItemWithPreferredSlot(item, -1);
            if (logUi)
                _log?.Invoke($"[storage] dragged item restored to bag makeIndex={item.MakeIndex} '{item.NameString}'");
            return;
        }

        SetSelectedItem(item, sourceSlot: -1);

        if (logUi)
            _log?.Invoke($"[storage] dragged item restored to slot makeIndex={item.MakeIndex} '{item.NameString}'");
    }

    public bool TrySendStore(CancellationToken token)
    {
        return TrySendStore(Environment.TickCount64, token);
    }

    public bool TrySendStore(long nowMs, CancellationToken token)
    {
        if (!Visible)
            return false;

        if (Waiting)
            return false;

        if (MerchantId <= 0)
        {
            _log?.Invoke("[storage] store ignored: merchant not set");
            return false;
        }

        ClientItem item = SelectedItem;
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
        {
            _log?.Invoke("[storage] store ignored: no item selected");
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
        LastSendMs = nowMs;
        Status = string.Empty;

        ushort lo = unchecked((ushort)(item.MakeIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((item.MakeIndex >> 16) & 0xFFFF));
        ushort count = item.Dura;
        string name = item.NameString;

        _ = _session.SendClientStringAsync(Grobal2.CM_USERSTORAGEITEM, MerchantId, lo, hi, count, name, token)
            .ContinueWith(
                t =>
                {
                    RestoreWaitingToBag();
                    Waiting = false;
                    LastSendMs = 0;
                    Status = string.Empty;
                    _log?.Invoke($"[storage] CM_USERSTORAGEITEM send failed: {t.Exception?.GetBaseException().Message}");
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted,
                TaskScheduler.Default);

        _log?.Invoke($"[storage] CM_USERSTORAGEITEM merchant={MerchantId} makeIndex={item.MakeIndex} count={count} '{name}'");
        return true;
    }

    public async ValueTask TryTakeBackAsync(ClientItem item, int storageIndex, CancellationToken token)
    {
        ushort count = item.S.Overlap > 0 ? item.Dura : (ushort)0;
        await TryTakeBackAsync(item, storageIndex, count, token);
    }

    public async ValueTask TryTakeBackAsync(ClientItem item, int storageIndex, ushort count, CancellationToken token)
    {
        await TryTakeBackAsync(item, storageIndex, item.MakeIndex, count, token);
    }

    public async ValueTask TryTakeBackAsync(ClientItem item, int storageIndex, int itemServerIndex, ushort count, CancellationToken token)
    {
        if (!_world.MyselfRecogIdSet)
            return;

        long nowMs = Environment.TickCount64;
        if (nowMs < _nextActionAllowedMs)
            return;

        _nextActionAllowedMs = nowMs + LegacyNpcClickIntervalMs;

        int merchantId = _world.CurrentMerchantId;
        if (merchantId <= 0)
        {
            _log?.Invoke("[storage] takeback ignored: merchant not set");
            return;
        }

        ushort lo = unchecked((ushort)(itemServerIndex & 0xFFFF));
        ushort hi = unchecked((ushort)((itemServerIndex >> 16) & 0xFFFF));
        count = item.S.Overlap > 0 ? unchecked((ushort)Math.Clamp((int)count, 1, item.Dura)) : (ushort)0;

        try
        {
            await _session.SendClientStringAsync(
                Grobal2.CM_USERTAKEBACKSTORAGEITEM,
                merchantId,
                lo,
                hi,
                count,
                item.NameString,
                token);
            _log?.Invoke($"[storage] CM_USERTAKEBACKSTORAGEITEM merchant={merchantId} '{item.NameString}' makeIndex={itemServerIndex} count={count} idx={storageIndex}");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[storage] CM_USERTAKEBACKSTORAGEITEM send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    public void HandleStorageOk(bool logUi)
    {
        ClearWaitingAfterServerResult(logUi, "storage ok");
    }

    public void HandleStorageFull(bool logUi)
    {
        RestoreWaitingToBag();
        Waiting = false;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke("[storage] storage full, waiting item restored");
    }

    public void HandleStorageFail(int code, int storedCount, bool logUi)
    {
        ClientItem waiting = WaitingItem;
        if (waiting.MakeIndex != 0 && code == StoragePartialSuccessCode && storedCount > 0)
        {
            int remain = Math.Max(0, waiting.Dura - storedCount);
            if (remain > 0)
            {
                waiting.Dura = unchecked((ushort)Math.Clamp(remain, 0, ushort.MaxValue));
                waiting.DuraMax = waiting.S.Overlap > 0 ? waiting.Dura : waiting.DuraMax;
                RestoreBagItemWithPreferredSlot(waiting, _waitingSourceSlot);
            }

            WaitingItem = default;
            Waiting = false;
            LastSendMs = 0;
            _nextActionAllowedMs = 0;
            _waitingSourceSlot = -1;
            Status = string.Empty;

            if (logUi)
                _log?.Invoke($"[storage] partial storage success stored={storedCount} remain={remain}");
            return;
        }

        RestoreWaitingToBag();
        Waiting = false;
        LastSendMs = 0;
        _nextActionAllowedMs = 0;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[storage] storage failed code={code}, waiting item restored");
    }

    public bool HandleBagItemUpdated(ClientItem item, bool logUi)
    {
        if (item.MakeIndex == 0)
            return false;

        if (SelectedItem.MakeIndex == item.MakeIndex)
        {
            SelectedItem = item;
            if (logUi)
                _log?.Invoke($"[storage] selected item updated makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
        {
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[storage] waiting item updated makeIndex={item.MakeIndex} '{item.NameString}'");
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
            _selectedSourceSlot = -1;
            Status = string.Empty;
            if (logUi)
                _log?.Invoke($"[storage] selected item removed makeIndex={item.MakeIndex} '{item.NameString}'");
            return true;
        }

        if (WaitingItem.MakeIndex == item.MakeIndex)
            return ClearWaitingAfterServerResult(logUi, $"removed makeIndex={item.MakeIndex} '{item.NameString}'");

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
                _log?.Invoke($"[storage] selected item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        if (WaitingItem.MakeIndex == makeIndex)
        {
            ClientItem item = WaitingItem;
            item.Dura = unchecked((ushort)Math.Clamp(count, 0, ushort.MaxValue));
            WaitingItem = item;
            if (logUi)
                _log?.Invoke($"[storage] waiting item counter changed makeIndex={makeIndex} count={count} name='{name}'");
            return true;
        }

        return false;
    }

    private void SelectItem(int sourceSlot, ClientItem clicked, string? source)
    {
        RestoreSelectedToBag();

        ClientItem selected = clicked;
        if (_world.TryRemoveBagItemByMakeIndex(clicked.MakeIndex, out ClientItem removed))
            selected = removed;

        SetSelectedItem(selected, sourceSlot);
        _log?.Invoke(source == null
            ? $"[storage] selected makeIndex={selected.MakeIndex} '{selected.NameString}'"
            : $"[storage] selected {source} makeIndex={selected.MakeIndex} '{selected.NameString}'");
    }

    private void SetSelectedItem(ClientItem item, int sourceSlot)
    {
        SelectedItem = item;
        _selectedSourceSlot = sourceSlot;
        LastSendMs = 0;
        Status = string.Empty;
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
        _nextActionAllowedMs = 0;
        _waitingSourceSlot = -1;
        Status = string.Empty;

        if (logUi)
            _log?.Invoke($"[storage] waiting item cleared: {source}");

        return true;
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

    private static int ParseLegacyDialogInt(string? value)
    {
        string text = (value ?? string.Empty).TrimStart();
        int firstSpace = text.IndexOf(' ');
        string token = firstSpace >= 0 ? text[..firstSpace] : text;
        return int.TryParse(token.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed)
            ? parsed
            : 0;
    }
}
