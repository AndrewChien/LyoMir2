using System.Globalization;
using MirClient.Core.World;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class UserStallSystem
{
    private const long ActionCooldownMs = 120;

    private readonly MaketSystem _maketSystem;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private long _lastActionMs;

    public bool Visible { get; private set; }
    public int SelectedIndex { get; private set; } = -1;

    public UserStallSystem(MaketSystem maketSystem, MirWorldState world, Action<string>? log = null)
    {
        _maketSystem = maketSystem ?? throw new ArgumentNullException(nameof(maketSystem));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public void HandleServerUserStall(int itemCount)
    {
        bool open = itemCount > 0;
        Visible = open;
        SelectedIndex = -1;
    }

    public void HandleServerOpenStall(int actorId, StallActorMarker stall)
    {
        if (stall.Open)
            return;

        if (_world.MyselfRecogIdSet && actorId == _world.MyselfRecogId)
            return;

        Visible = false;
        SelectedIndex = -1;
    }

    public void Close(bool logUi)
    {
        Visible = false;
        SelectedIndex = -1;

        if (logUi)
            _log?.Invoke("[stall] user stall closed");
    }

    public void HideByLegacyCloseClick(bool logUi)
    {
        Visible = false;

        if (logUi)
            _log?.Invoke("[stall] user stall hidden");
    }

    public void SelectSlot(int index, ClientItem item, bool logUi)
    {
        if (!HasLegacyItemName(item))
            return;

        if (SelectedIndex == index)
        {
            SelectedIndex = -1;

            if (logUi)
                _log?.Invoke("[stall] user select cleared");
            return;
        }

        SelectedIndex = index;

        if (logUi)
            _log?.Invoke($"[stall] user select idx={index} name='{item.NameString}' price={item.S.Price} type={item.S.NeedIdentify}");
    }

    public void ClearSelection(bool logUi)
    {
        SelectedIndex = -1;

        if (logUi)
            _log?.Invoke("[stall] user select cleared");
    }

    public bool TryGetSelectedItem(out ClientItem item)
    {
        item = default;

        ClientItem[] items = _world.UserStallItems.ToArray();
        if ((uint)SelectedIndex >= (uint)items.Length)
            return false;

        item = items[SelectedIndex];
        return HasLegacyItemName(item);
    }

    public bool CanBuySelectedItem()
    {
        if (!_world.MyselfRecogIdSet || _world.MyselfRecogId == 0)
            return false;

        if (IsMyStallOnSale())
            return false;

        if (_world.UserStallActorId <= 0)
            return false;

        return TryGetSelectedItem(out _);
    }

    public bool TryGetSelectedLegacyBuyItem(out ClientItem item, out byte priceKind)
    {
        item = default;
        priceKind = 0;

        if (!CanBuySelectedItem())
            return false;

        if (!TryGetSelectedItem(out item))
            return false;

        priceKind = item.S.NeedIdentify;
        return IsLegacyBuyPriceKind(priceKind);
    }

    public bool TryBuildSelectedLegacyBuyPrompt(out ClientItem item, out string prompt)
    {
        item = default;
        prompt = string.Empty;

        if (!TryGetSelectedLegacyBuyItem(out item, out byte priceKind))
            return false;

        string unit = priceKind switch
        {
            4 => "金币",
            5 => "元宝",
            _ => string.Empty
        };

        if (unit.Length == 0)
            return false;

        prompt = $"你将以 {item.S.Price.ToString(CultureInfo.InvariantCulture)} {unit}购买 {item.NameString}，确定吗？";
        return true;
    }

    public static bool IsLegacyBuyPriceKind(byte needIdentify) => needIdentify is 4 or 5;

    public static bool HasLegacyItemName(ClientItem item) => LegacyStallItemRules.HasLegacyItemName(item);

    public static bool ShouldDrawLegacyItemIcon(ClientItem item) =>
        LegacyStallItemRules.ShouldDrawLegacyItemIcon(item);

    public async ValueTask TryBuyAsync(CancellationToken token)
    {
        if (!CanBuySelectedItem())
        {
            if (IsMyStallOnSale())
                _log?.Invoke("[stall] buy ignored: own stall is on sale");
            else if (_world.UserStallActorId <= 0)
                _log?.Invoke("[stall] buy ignored: actor not set");

            return;
        }

        if (!TryGetSelectedLegacyBuyItem(out ClientItem selected, out _))
        {
            if (TryGetSelectedItem(out ClientItem ignored))
                _log?.Invoke($"[stall] buy ignored: old price type {ignored.S.NeedIdentify}");

            return;
        }

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return;

        _lastActionMs = nowMs;

        await _maketSystem.TrySendUserBuyItemAsync(_world.UserStallActorId, selected, token);
    }

    public void HandleBuyStallItemResult(int code, string? text)
    {
        if (code < 0 && !TryGetSelectedItem(out _))
            ClearSelection(logUi: false);

        _log?.Invoke(string.IsNullOrWhiteSpace(text) ? $"[stall] SM_BUYSTALLITEM code={code}" : $"[stall] SM_BUYSTALLITEM code={code} '{text}'");
    }

    public bool TryCloseWithThrottle(bool logUi)
    {
        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;
        HideByLegacyCloseClick(logUi);
        return true;
    }

    public bool TryCloseForDistance(bool logUi)
    {
        if (!_world.TryConsumeUserStallDistanceClose(out int anchorX, out int anchorY, out int selfX, out int selfY))
            return false;

        HideByLegacyCloseClick(logUi);
        if (logUi)
            _log?.Invoke($"[stall] user stall closed by distance anchor=({anchorX},{anchorY}) self=({selfX},{selfY})");

        return true;
    }

    private bool IsMyStallOnSale()
    {
        return _world.MyselfRecogIdSet &&
               _world.MyselfRecogId != 0 &&
               _world.Stalls.ContainsKey(_world.MyselfRecogId);
    }
}
