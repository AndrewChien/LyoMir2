using MirClient.Core.Messages;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Systems;

public sealed class DealSystem
{
    private const long ActionCooldownMs = 120;
    private const long PendingTimeoutMs = 10_000;

    private readonly MirClientSession _session;
    private readonly MirWorldState _world;
    private readonly Action<string>? _log;

    private MirDealMessageHandlers.DealPendingAction _pendingAction;
    private ClientItem _pendingItem;
    private int _pendingSourceIndex;
    private int _pendingTargetBagIndex;
    private ClientItem _pendingTargetBagDisplacedItem;
    private int _pendingTargetBagDisplacedIndex;
    private bool _pendingTargetBagDisplacedContinuesMoving;
    private bool _pendingPreserveMovingDealItem;
    private bool _pendingSuppressLocalBagRestore;
    private long _pendingSinceMs;
    private long _lastActionMs;

    public DealSystem(MirClientSession session, MirWorldState world, Action<string>? log = null)
    {
        _session = session ?? throw new ArgumentNullException(nameof(session));
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _log = log;
    }

    public bool HasPending => _pendingAction != MirDealMessageHandlers.DealPendingAction.None;

    public MirDealMessageHandlers.DealItemPending? GetPending()
    {
        MirDealMessageHandlers.DealPendingAction action = _pendingAction;
        if (action == MirDealMessageHandlers.DealPendingAction.None)
            return null;

        return new MirDealMessageHandlers.DealItemPending(
            action,
            _pendingItem,
            _pendingSourceIndex,
            _pendingTargetBagIndex,
            _pendingTargetBagDisplacedItem,
            _pendingTargetBagDisplacedIndex,
            _pendingTargetBagDisplacedContinuesMoving,
            _pendingPreserveMovingDealItem,
            _pendingSuppressLocalBagRestore);
    }

    public void ClearPending()
    {
        _pendingAction = MirDealMessageHandlers.DealPendingAction.None;
        _pendingItem = default;
        _pendingSourceIndex = -1;
        _pendingTargetBagIndex = -1;
        _pendingTargetBagDisplacedItem = default;
        _pendingTargetBagDisplacedIndex = -1;
        _pendingTargetBagDisplacedContinuesMoving = false;
        _pendingPreserveMovingDealItem = false;
        _pendingSuppressLocalBagRestore = false;
        _pendingSinceMs = 0;
    }

    public bool TryClearExpiredPending(long nowMs)
    {
        if (_pendingAction == MirDealMessageHandlers.DealPendingAction.None)
            return false;

        if (nowMs - _pendingSinceMs < PendingTimeoutMs)
            return false;

        _log?.Invoke($"[deal] pending cleared (timeout action={_pendingAction} makeIndex={_pendingItem.MakeIndex})");
        ClearPending();
        return true;
    }

    public async ValueTask<bool> TrySendDelItemAsync(
        ClientItem item,
        int dealIndex,
        CancellationToken token,
        int targetBagIndex = -1,
        ClientItem targetBagDisplacedItem = default,
        int targetBagDisplacedIndex = -1,
        bool targetBagDisplacedContinuesMoving = false,
        bool preserveMovingDealItem = false,
        bool suppressLocalBagRestore = false)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        long nowMs = Environment.TickCount64;

        if (HasPending)
        {
            if (!TryClearExpiredPending(nowMs))
            {
                _log?.Invoke($"[deal] action ignored (pending {_pendingAction} makeIndex={_pendingItem.MakeIndex})");
                return false;
            }
        }

        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;
        _pendingAction = MirDealMessageHandlers.DealPendingAction.DelItem;
        _pendingItem = item;
        _pendingSourceIndex = dealIndex;
        _pendingTargetBagIndex = targetBagIndex;
        _pendingTargetBagDisplacedItem = targetBagDisplacedItem;
        _pendingTargetBagDisplacedIndex = targetBagDisplacedIndex;
        _pendingTargetBagDisplacedContinuesMoving = targetBagDisplacedContinuesMoving;
        _pendingPreserveMovingDealItem = preserveMovingDealItem;
        _pendingSuppressLocalBagRestore = suppressLocalBagRestore;
        _pendingSinceMs = nowMs;

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_DEALDELITEM, item.MakeIndex, 0, 0, item.Dura, item.NameString, token);
            _log?.Invoke($"[deal] CM_DEALDELITEM '{item.NameString}' makeIndex={item.MakeIndex} idx={dealIndex}");
            return true;
        }
        catch (Exception ex)
        {
            ClearPending();
            _log?.Invoke($"[deal] CM_DEALDELITEM send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TrySendAddItemAsync(ClientItem item, int bagSlotIndex, CancellationToken token)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        long nowMs = Environment.TickCount64;

        if (HasPending)
        {
            if (!TryClearExpiredPending(nowMs))
            {
                _log?.Invoke($"[deal] action ignored (pending {_pendingAction} makeIndex={_pendingItem.MakeIndex})");
                return false;
            }
        }

        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;
        _pendingAction = MirDealMessageHandlers.DealPendingAction.AddItem;
        _pendingItem = item;
        _pendingSourceIndex = bagSlotIndex;
        _pendingTargetBagIndex = -1;
        _pendingTargetBagDisplacedItem = default;
        _pendingTargetBagDisplacedIndex = -1;
        _pendingTargetBagDisplacedContinuesMoving = false;
        _pendingPreserveMovingDealItem = false;
        _pendingSuppressLocalBagRestore = false;
        _pendingSinceMs = nowMs;

        try
        {
            await _session.SendClientStringAsync(Grobal2.CM_DEALADDITEM, item.MakeIndex, 0, 0, item.Dura, item.NameString, token);
            _log?.Invoke($"[deal] CM_DEALADDITEM '{item.NameString}' makeIndex={item.MakeIndex} slot={bagSlotIndex}");
            return true;
        }
        catch (Exception ex)
        {
            ClearPending();
            _log?.Invoke($"[deal] CM_DEALADDITEM send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TrySendCancelAsync(CancellationToken token, bool ignoreShortCooldown = false)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        long nowMs = Environment.TickCount64;
        if (!ignoreShortCooldown && nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;

        try
        {
            await _session.SendClientMessageAsync(Grobal2.CM_DEALCANCEL, 0, 0, 0, 0, token);
            _log?.Invoke("[deal] CM_DEALCANCEL");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[deal] CM_DEALCANCEL send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TrySendEndAsync(CancellationToken token)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;

        try
        {
            await _session.SendClientMessageAsync(Grobal2.CM_DEALEND, 0, 0, 0, 0, token);
            _log?.Invoke("[deal] CM_DEALEND");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[deal] CM_DEALEND send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }

    public async ValueTask<bool> TrySendChangeGoldAsync(int gold, CancellationToken token)
    {
        if (!_world.MyselfRecogIdSet)
            return false;

        long nowMs = Environment.TickCount64;
        if (nowMs - _lastActionMs < ActionCooldownMs)
            return false;

        _lastActionMs = nowMs;

        try
        {
            await _session.SendClientMessageAsync(Grobal2.CM_DEALCHGGOLD, gold, 0, 0, 0, token);
            _log?.Invoke($"[deal] CM_DEALCHGGOLD gold={gold}");
            return true;
        }
        catch (Exception ex)
        {
            _log?.Invoke($"[deal] CM_DEALCHGGOLD send failed: {ex.GetType().Name}: {ex.Message}");
            return false;
        }
    }
}
