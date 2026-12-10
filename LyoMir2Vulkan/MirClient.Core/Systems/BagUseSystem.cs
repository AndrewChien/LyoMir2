using MirClient.Protocol;
using MirClient.Protocol.Packets;
using MirClient.Core.World;

namespace MirClient.Core.Systems;

public sealed class BagUseSystem
{
    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly InventoryPendingSystem _pending;
    private readonly Action<ClientItem>? _playEatSfx;
    private readonly Action<string>? _log;

    public BagUseSystem(
        MirClientSession session,
        MirWorldState world,
        InventoryPendingSystem pending,
        Action<ClientItem>? playEatSfx = null,
        Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _pending = pending ?? throw new ArgumentNullException(nameof(pending));
        _playEatSfx = playEatSfx;
        _log = log;
    }

    public async ValueTask<bool> TryEatAsync(ClientItem item, bool heroBag, string logPrefix, int slotIndex, CancellationToken token)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        long nowMs = Environment.TickCount64;
        if (_pending.IsEatPendingActive(nowMs))
        {
            _log?.Invoke($"{logPrefix} eat ignored (waiting makeIndex={_pending.EatMakeIndex})");
            return false;
        }

        _pending.ClearEatPending();

        ClientItem removed;
        bool removedOk = heroBag
            ? _world.TryBeginLegacyEatBagItem(slotIndex, item.MakeIndex, hero: true, out removed)
            : _world.TryBeginLegacyEatBagItem(slotIndex, item.MakeIndex, hero: false, out removed);

        if (!removedOk)
        {
            _log?.Invoke($"{logPrefix} eat failed: makeIndex={item.MakeIndex} slot={slotIndex} (not found)");
            return false;
        }

        _pending.SetEatPending(heroBag, removed, slotIndex, nowMs, autoSupply: !heroBag);

        ushort cmd = heroBag ? Grobal2.CM_HEROEAT : Grobal2.CM_EAT;
        string cmdName = heroBag ? "CM_HEROEAT" : "CM_EAT";
        ushort type = heroBag ? LegacyHeroBagUseRules.GetHeroEatParam(removed) : (ushort)0;

        try
        {
            _playEatSfx?.Invoke(removed);
            await _session.SendClientMessageAsync(cmd, removed.MakeIndex, type, 0, removed.S.StdMode, token);
            _log?.Invoke($"{logPrefix} {cmdName} '{removed.NameString}' makeIndex={removed.MakeIndex} slot={slotIndex}");
            return true;
        }
        catch (Exception ex)
        {
            _pending.RestoreEatPendingToBag();
            _log?.Invoke($"{logPrefix} {cmdName} send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TryEatMovingItemAsync(ClientItem item, bool heroBag, string logPrefix, int slotIndex, CancellationToken token)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return false;

        long nowMs = Environment.TickCount64;
        if (_pending.IsEatPendingActive(nowMs))
        {
            _log?.Invoke($"{logPrefix} eat ignored (waiting makeIndex={_pending.EatMakeIndex})");
            return false;
        }

        _pending.ClearEatPending();
        ClientItem pendingItem = LegacyEatItemRules.CreatePendingItem(item);
        _pending.SetEatPending(heroBag, pendingItem, slotIndex, nowMs, autoSupply: !heroBag);

        ushort cmd = heroBag ? Grobal2.CM_HEROEAT : Grobal2.CM_EAT;
        string cmdName = heroBag ? "CM_HEROEAT" : "CM_EAT";
        ushort type = heroBag ? LegacyHeroBagUseRules.GetHeroEatParam(item) : (ushort)0;

        try
        {
            _playEatSfx?.Invoke(item);
            await _session.SendClientMessageAsync(cmd, item.MakeIndex, type, 0, item.S.StdMode, token);
            _log?.Invoke($"{logPrefix} {cmdName} '{item.NameString}' makeIndex={item.MakeIndex} slot={slotIndex}");
            return true;
        }
        catch (Exception ex)
        {
            _pending.ClearEatPending();
            _log?.Invoke($"{logPrefix} {cmdName} send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TryEatPreparedAutoUnbindPackageAsync(
        ClientItem sendItem,
        ClientItem pendingRestoreItem,
        int sourceIndex,
        CancellationToken token)
    {
        if (sendItem.MakeIndex == 0 || string.IsNullOrWhiteSpace(sendItem.NameString))
            return false;

        long nowMs = Environment.TickCount64;
        if (_pending.IsEatPendingActive(nowMs))
        {
            _log?.Invoke($"[bag-auto-unbind] eat ignored (waiting makeIndex={_pending.EatMakeIndex})");
            return false;
        }

        _pending.ClearEatPending();
        _pending.SetEatPending(hero: false, pendingRestoreItem, slotIndex: -1, nowMs, autoSupply: false);

        try
        {
            await _session.SendClientMessageAsync(
                Grobal2.CM_EAT,
                sendItem.MakeIndex,
                0,
                0,
                sendItem.S.StdMode,
                token).ConfigureAwait(false);

            _log?.Invoke($"[bag-auto-unbind] CM_EAT '{sendItem.NameString}' makeIndex={sendItem.MakeIndex} source={sourceIndex}");
            return true;
        }
        catch (Exception ex)
        {
            _pending.RestoreEatPendingToBag();
            _log?.Invoke($"[bag-auto-unbind] CM_EAT send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask TryDismantleAsync(ClientItem item, bool heroBag, string logPrefix, int slotIndex, CancellationToken token, int count = 1)
    {
        if (item.MakeIndex == 0 || string.IsNullOrWhiteSpace(item.NameString))
            return;

        if (count <= 0)
            return;

        ushort heroFlag = heroBag ? (ushort)1 : (ushort)0;
        ushort dropCount = unchecked((ushort)Math.Min(count, ushort.MaxValue));

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_DISMANTLEITEM, item.MakeIndex, dropCount, heroFlag, 0, item.NameString, token);
            _log?.Invoke($"{logPrefix} CM_DISMANTLEITEM '{item.NameString}' makeIndex={item.MakeIndex} count={dropCount} slot={slotIndex}");
        }
        catch (Exception ex)
        {
            _log?.Invoke($"{logPrefix} CM_DISMANTLEITEM send failed: {ex.GetType().Name}: {ex.Message}");
        }
    }
}
