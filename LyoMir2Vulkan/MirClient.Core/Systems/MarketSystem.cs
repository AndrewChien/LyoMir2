using MirClient.Core.World;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class MarketSystem
{
    private readonly MaketSystem _maketSystem;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;
    private ClientItem _waitingSellItem;
    private int _waitingSellSlotIndex = -1;
    private int _waitingSellMerchantId;
    private int _waitingSellPrice;

    public bool Visible { get; private set; }
    public int TopIndex { get; private set; }
    public int SelectedIndex { get; private set; } = -1;
    public string FindText { get; private set; } = string.Empty;
    public string MemoCharId { get; private set; } = string.Empty;
    public int SelectedSellState { get; private set; }
    public bool SellWaiting => _waitingSellItem.MakeIndex != 0;
    public ClientItem WaitingSellItem => _waitingSellItem;

    public MarketSystem(MaketSystem maketSystem, MirWorldState world, Action<string>? log = null)
    {
        _maketSystem = maketSystem ?? throw new ArgumentNullException(nameof(maketSystem));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public void HandleServerList(bool first)
    {
        Visible = true;

        if (first)
        {
            TopIndex = 0;
            ClearSelection();
            return;
        }

        SyncLoadedSelectionAfterServerList(logUi: false);
    }

    public void Reset(bool clearWorld)
    {
        Visible = false;
        TopIndex = 0;
        FindText = string.Empty;
        ClearSelection();

        if (!clearWorld)
            ClearWaitingSellItem(logUi: false, "reset");

        if (clearWorld)
            _world.ClearMarket();
    }

    public bool TryBeginAction()
    {
        long nowMs = Environment.TickCount64;
        if (IsActionThrottled(nowMs))
            return false;

        _lastActionMs = nowMs;
        return true;
    }

    public bool IsActionThrottled() => IsActionThrottled(Environment.TickCount64);

    public async ValueTask TryCloseAsync(CancellationToken token)
    {
        await _maketSystem.TrySendMarketCloseAsync(token);
        Reset(clearWorld: true);
    }

    public async ValueTask TryRefreshAsync(int merchantId, CancellationToken token)
    {
        if (!TryBeginAction())
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[market] refresh ignored: merchant not set");
            return;
        }

        TopIndex = 0;
        FindText = string.Empty;
        ClearSelection();
        _world.ClearMerchantMenuTopLine();

        await _maketSystem.TrySendMarketListAsync(merchantId, 0, string.Empty, token);
    }

    public async ValueTask TryFindAsync(int merchantId, string? findInput, CancellationToken token)
    {
        if (!TryBeginAction())
            return;

        if (_world.MarketUserMode != 1)
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[market] find ignored: merchant not set");
            return;
        }

        string find = LegacyMarketWindowRules.NormalizeFindText(findInput);
        if (find.Length == 0)
            return;

        TopIndex = 0;
        FindText = find;
        ClearSelection();

        await _maketSystem.TrySendMarketListAsync(merchantId, 2, find, token);
    }

    public bool TryPrev(bool logUi = false)
    {
        if (!TryBeginAction())
            return false;

        TopIndex = LegacyMarketWindowRules.ApplyPrevTop(TopIndex);
        SelectTopRowAfterPage(logUi);
        return true;
    }

    public bool TrySelectPrevious(bool logUi)
    {
        if (!LegacyMarketWindowRules.TryGetKeyboardSelectionIndex(
                SelectedIndex,
                TopIndex,
                _world.MarketItems.Count,
                previous: true,
                out int nextIndex))
        {
            return false;
        }

        SelectRow(nextIndex, _world.MarketItems[nextIndex], logUi);
        return true;
    }

    public bool TrySelectNext(bool logUi)
    {
        if (!LegacyMarketWindowRules.TryGetKeyboardSelectionIndex(
                SelectedIndex,
                TopIndex,
                _world.MarketItems.Count,
                previous: false,
                out int nextIndex))
        {
            return false;
        }

        SelectRow(nextIndex, _world.MarketItems[nextIndex], logUi);
        return true;
    }

    public async ValueTask<bool> TryNextAsync(int merchantId, CancellationToken token, bool logUi = false)
    {
        if (!TryBeginAction())
            return false;

        bool requestNextPage = false;
        if (LegacyMarketWindowRules.TryApplyNextTop(
                TopIndex,
                _world.MarketItems.Count,
                _world.MarketMaxPage,
                out int nextTop,
                out bool shouldRequestNextPage))
        {
            TopIndex = nextTop;
            requestNextPage = shouldRequestNextPage;
        }

        SelectTopRowAfterPage(logUi);
        if (!requestNextPage)
        {
            return true;
        }

        if (merchantId <= 0)
        {
            _log?.Invoke("[market] next ignored: merchant not set");
            return false;
        }

        await _maketSystem.TrySendMarketListAsync(merchantId, 1, string.Empty, token);
        return true;
    }

    public async ValueTask TryActionAsync(int merchantId, CancellationToken token)
    {
        if (!TryBeginAction())
            return;

        if (merchantId <= 0)
        {
            _log?.Invoke("[market] action ignored: merchant not set");
            return;
        }

        if ((uint)SelectedIndex >= (uint)_world.MarketItems.Count)
            return;

        MarketItem selected = _world.MarketItems[SelectedIndex];
        await _maketSystem.TrySendMarketActionAsync(merchantId, selected, token);
    }

    public async ValueTask<bool> TrySendBagSellAsync(
        int merchantId,
        ClientItem item,
        ushort duraOrCount,
        int price,
        int bagSlotIndex,
        CancellationToken token)
    {
        if (merchantId <= 0)
        {
            _log?.Invoke("[market] sell ignored: merchant not set");
            return false;
        }

        if (SellWaiting)
        {
            _log?.Invoke($"[market] sell ignored (waiting makeIndex={_waitingSellItem.MakeIndex} name='{_waitingSellItem.NameString}')");
            return false;
        }

        if (!TryDetachBagSellItem(item, duraOrCount, bagSlotIndex, out ClientItem pending, out int sourceSlot))
            return false;

        return await TrySendDetachedSellAsync(merchantId, pending, pending.Dura, price, sourceSlot, token).ConfigureAwait(false);
    }

    public async ValueTask<bool> TrySendDetachedSellAsync(
        int merchantId,
        ClientItem item,
        ushort duraOrCount,
        int price,
        int preferredRestoreSlot,
        CancellationToken token)
    {
        if (merchantId <= 0)
        {
            _log?.Invoke("[market] sell ignored: merchant not set");
            return false;
        }

        if (SellWaiting)
        {
            _log?.Invoke($"[market] sell ignored (waiting makeIndex={_waitingSellItem.MakeIndex} name='{_waitingSellItem.NameString}')");
            return false;
        }

        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        ClientItem pending = item;
        ushort normalized = NormalizeSellDuraOrCount(item, duraOrCount);
        if (pending.S.Overlap > 0)
        {
            pending.Dura = normalized;
            pending.DuraMax = normalized;
        }

        _waitingSellItem = pending;
        _waitingSellSlotIndex = preferredRestoreSlot;
        _waitingSellMerchantId = merchantId;
        _waitingSellPrice = price;

        bool sent = await _maketSystem.TrySendMarketSellAsync(merchantId, pending, normalized, price, preferredRestoreSlot, token).ConfigureAwait(false);
        if (!sent)
        {
            RestoreWaitingSellItem(logUi: true);
            return false;
        }

        _log?.Invoke($"[market] sell waiting merchant={merchantId} makeIndex={pending.MakeIndex} name='{pending.NameString}' count={normalized} price={price}");
        return true;
    }

    public void HandleServerResult(LegacyMarketResultDecision decision, bool logUi)
    {
        if (decision.RestoreWaitingSellItem)
        {
            RestoreWaitingSellItem(logUi);
            return;
        }

        if (decision.ClearWaitingSellItem)
            ClearWaitingSellItem(logUi, decision.Name);
    }

    public void SelectRow(int index, MarketItem item, bool logUi)
    {
        SelectedIndex = index;
        MemoCharId = item.SellWhoString;
        SelectedSellState = item.SellState;
        if (index < TopIndex)
            TopIndex = index;

        if (logUi)
            _log?.Invoke($"[market] select idx={index} name='{item.Item.NameString}' price={item.SellPrice} state={item.SellState}");
    }

    private bool IsActionThrottled(long nowMs) =>
        nowMs - _lastActionMs < LegacyMarketWindowRules.ButtonClickInvMs;

    private void SelectTopRowAfterPage(bool logUi)
    {
        if ((uint)TopIndex >= (uint)_world.MarketItems.Count)
        {
            SetPendingTopSelection();
            return;
        }

        SelectRow(TopIndex, _world.MarketItems[TopIndex], logUi);
    }

    private void SetPendingTopSelection()
    {
        SelectedIndex = Math.Max(0, TopIndex);
        MemoCharId = string.Empty;
        SelectedSellState = 0;
    }

    private void SyncLoadedSelectionAfterServerList(bool logUi)
    {
        if ((uint)SelectedIndex >= (uint)_world.MarketItems.Count)
            return;

        SelectRow(SelectedIndex, _world.MarketItems[SelectedIndex], logUi);
    }

    private void ClearSelection()
    {
        SelectedIndex = -1;
        MemoCharId = string.Empty;
        SelectedSellState = 0;
    }

    private bool TryDetachBagSellItem(
        ClientItem item,
        ushort duraOrCount,
        int bagSlotIndex,
        out ClientItem pending,
        out int sourceSlot)
    {
        pending = default;
        sourceSlot = -1;

        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        ClientItem removed;
        if (_world.TryRemoveBagItemBySlot(bagSlotIndex, item.MakeIndex, out removed))
        {
            sourceSlot = bagSlotIndex;
        }
        else if (!_world.TryRemoveBagItemByMakeIndex(item.MakeIndex, out removed))
        {
            _log?.Invoke($"[market] sell ignored: bag item missing makeIndex={item.MakeIndex} name='{item.NameString}'");
            return false;
        }

        pending = removed;
        if (removed.S.Overlap <= 0)
            return true;

        ushort count = NormalizeSellDuraOrCount(removed, duraOrCount);
        if (count >= removed.Dura)
        {
            pending.Dura = removed.Dura;
            pending.DuraMax = removed.DuraMax;
            return true;
        }

        ClientItem remainder = removed;
        remainder.Dura = unchecked((ushort)(removed.Dura - count));
        remainder.DuraMax = remainder.Dura;
        pending.Dura = count;
        pending.DuraMax = count;

        _world.RestoreBagItem(remainder, sourceSlot);
        sourceSlot = -1;
        return true;
    }

    private void RestoreWaitingSellItem(bool logUi)
    {
        ClientItem waiting = _waitingSellItem;
        if (waiting.MakeIndex == 0)
            return;

        int sourceSlot = _waitingSellSlotIndex;
        int merchantId = _waitingSellMerchantId;
        int price = _waitingSellPrice;
        _world.RestoreBagItem(waiting, sourceSlot);
        ClearWaitingSellItem(logUi: false, "restore");

        if (logUi)
            _log?.Invoke($"[market] sell waiting restored merchant={merchantId} makeIndex={waiting.MakeIndex} name='{waiting.NameString}' price={price}");
    }

    private void ClearWaitingSellItem(bool logUi, string source)
    {
        ClientItem waiting = _waitingSellItem;
        int merchantId = _waitingSellMerchantId;
        int price = _waitingSellPrice;

        _waitingSellItem = default;
        _waitingSellSlotIndex = -1;
        _waitingSellMerchantId = 0;
        _waitingSellPrice = 0;

        if (logUi && waiting.MakeIndex != 0)
            _log?.Invoke($"[market] sell waiting cleared ({source}) merchant={merchantId} makeIndex={waiting.MakeIndex} name='{waiting.NameString}' price={price}");
    }

    private static ushort NormalizeSellDuraOrCount(ClientItem item, ushort duraOrCount)
    {
        if (item.S.Overlap <= 0)
            return item.Dura;

        int max = Math.Max(1, (int)item.Dura);
        int count = duraOrCount <= 0 ? max : duraOrCount;
        return unchecked((ushort)Math.Clamp(count, 1, max));
    }
}
