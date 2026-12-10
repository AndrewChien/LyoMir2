using MirClient.Core.Util;
using MirClient.Core.Systems;
using MirClient.Core.World;
using MirClient.Protocol;
using MirClient.Protocol.Codec;
using MirClient.Protocol.Packets;

namespace MirClient.Core.Messages;

public static class MirDealMessageHandlers
{
    public enum DealPendingAction
    {
        None = 0,
        AddItem = 1,
        DelItem = 2,
    }

    public readonly record struct DealItemPending(
        DealPendingAction Action,
        ClientItem Item,
        int SourceIndex,
        int TargetBagIndex,
        ClientItem TargetBagDisplacedItem,
        int TargetBagDisplacedIndex,
        bool TargetBagDisplacedContinuesMoving,
        bool PreserveMovingDealItem,
        bool SuppressLocalBagRestore);

    public static void Register(
        MirMessageDispatcher dispatcher,
        MirWorldState world,
        Func<DealItemPending?>? getPending = null,
        Action? clearPending = null,
        Action? onDealOpened = null,
        Action<DealItemPending?>? onDealClosingPending = null,
        Action? onDealClosed = null,
        Action? onDealActionReleased = null,
        Action<DealItemPending>? onDealDelRolledBack = null,
        Action? onRemoteGoldChanged = null,
        Action<int>? playSound = null,
        Func<int, bool>? releaseItemSumCountDealDelGate = null,
        Func<int, bool>? clearItemSumCountPendingForMakeIndex = null,
        Action<string, string>? showModal = null,
        Action<string, int, int>? addLegacyChatBoardLine = null,
        Action<string, MirColor4>? addChatLine = null,
        Action<string>? log = null)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(world);

        dispatcher.Register(Grobal2.SM_DEALTRY_FAIL, _ =>
        {
            showModal?.Invoke("交易", "只有二人面对面才能进行交易");
            log?.Invoke("[deal] SM_DEALTRY_FAIL");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALMENU, packet =>
        {
            string dealWho = EdCode.DecodeString(packet.BodyEncoded);
            world.OpenDeal(dealWho);
            clearPending?.Invoke();
            onDealOpened?.Invoke();
            log?.Invoke($"[deal] SM_DEALMENU who='{dealWho}'");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALCANCEL, _ =>
        {
            ApplyServerClose(LegacyDealWindowRules.ResolveServerClose(LegacyDealWindowServerCloseReason.Cancel));
            log?.Invoke("[deal] SM_DEALCANCEL");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALADDITEM_OK, packet =>
        {
            DealItemPending? pending = getPending?.Invoke();
            if (pending is { Action: DealPendingAction.AddItem } p)
            {
                clearPending?.Invoke();

                bool applied = world.TryApplyDealMyAddItem(p.Item, packet.Header.Recog, packet.Header.Param);
                log?.Invoke(applied
                    ? $"[deal] SM_DEALADDITEM_OK name='{p.Item.NameString}' makeIndex={p.Item.MakeIndex} serverMakeIndex={packet.Header.Recog} remain={packet.Header.Param} slot={p.SourceIndex}"
                    : $"[deal] SM_DEALADDITEM_OK apply failed name='{p.Item.NameString}' makeIndex={p.Item.MakeIndex} serverMakeIndex={packet.Header.Recog} remain={packet.Header.Param} slot={p.SourceIndex}");
                onDealActionReleased?.Invoke();
                return ValueTask.CompletedTask;
            }

            clearPending?.Invoke();
            onDealActionReleased?.Invoke();
            log?.Invoke("[deal] SM_DEALADDITEM_OK");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALADDITEM_FAIL, packet =>
        {
            static MirColor4 FailureColor() => new(1.0f, 0.35f, 0.35f, 1f);

            DealItemPending? pending = getPending?.Invoke();
            clearPending?.Invoke();
            onDealActionReleased?.Invoke();
            if (pending is { Action: DealPendingAction.AddItem } addPending)
                world.TryRestoreDealMyAddItemByLegacyAddItemBag(addPending.Item);

            if (packet.Header.Recog != 0)
            {
                string message = LegacyDealWindowRules.BuildAddItemOverlapFailChatMessage(Grobal2.MAX_OVERLAPITEM);
                if (addLegacyChatBoardLine != null)
                {
                    addLegacyChatBoardLine.Invoke(
                        message,
                        LegacyDealWindowRules.AddItemOverlapFailChatForegroundTColor,
                        LegacyDealWindowRules.AddItemOverlapFailChatBackgroundTColor);
                }
                else
                {
                    addChatLine?.Invoke(message, FailureColor());
                }
            }

            log?.Invoke(pending is { Action: DealPendingAction.AddItem } p
                ? $"[deal] SM_DEALADDITEM_FAIL code={packet.Header.Recog} name='{p.Item.NameString}' makeIndex={p.Item.MakeIndex} slot={p.SourceIndex} restoredLocalBagState=1"
                : $"[deal] SM_DEALADDITEM_FAIL code={packet.Header.Recog} noPending=1");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALDELITEM_OK, _ =>
        {
            DealItemPending? pending = getPending?.Invoke();
            if (pending is { Action: DealPendingAction.DelItem } p)
            {
                clearPending?.Invoke();

                if (world.TryCompleteDealMyDelItem(p.Item, p.TargetBagIndex, p.SuppressLocalBagRestore, out ClientItem item))
                    log?.Invoke($"[deal] SM_DEALDELITEM_OK name='{item.NameString}' makeIndex={item.MakeIndex} idx={p.SourceIndex} bagTarget={p.TargetBagIndex}");
                else
                    log?.Invoke($"[deal] SM_DEALDELITEM_OK apply failed makeIndex={p.Item.MakeIndex} idx={p.SourceIndex} bagTarget={p.TargetBagIndex}");

                releaseItemSumCountDealDelGate?.Invoke(p.Item.MakeIndex);
                onDealActionReleased?.Invoke();
                return ValueTask.CompletedTask;
            }

            clearPending?.Invoke();
            onDealActionReleased?.Invoke();
            log?.Invoke("[deal] SM_DEALDELITEM_OK");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALDELITEM_FAIL, _ =>
        {
            DealItemPending? pending = getPending?.Invoke();
            clearPending?.Invoke();
            onDealActionReleased?.Invoke();
            if (pending is { Action: DealPendingAction.DelItem } delPending)
            {
                world.TryRollbackDealMyDelItemBagPlacement(
                    delPending.Item,
                    delPending.TargetBagIndex,
                    delPending.TargetBagDisplacedItem,
                    delPending.TargetBagDisplacedIndex,
                    delPending.TargetBagDisplacedContinuesMoving);
                world.TryRestoreDealMyItem(delPending.Item);
                onDealDelRolledBack?.Invoke(delPending);
                clearItemSumCountPendingForMakeIndex?.Invoke(delPending.Item.MakeIndex);
            }

            log?.Invoke(pending is { Action: DealPendingAction.DelItem } p
                ? $"[deal] SM_DEALDELITEM_FAIL name='{p.Item.NameString}' makeIndex={p.Item.MakeIndex} idx={p.SourceIndex} bagTarget={p.TargetBagIndex} restoredLocalDealState=1"
                : "[deal] SM_DEALDELITEM_FAIL noPending=1");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALREMOTEADDITEM, packet =>
        {
            if (world.TryApplyDealRemoteAddItem(packet.BodyEncoded, out ClientItem item))
                log?.Invoke($"[deal] SM_DEALREMOTEADDITEM name='{item.NameString}' makeIndex={item.MakeIndex}");

            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALREMOTEDELITEM, packet =>
        {
            if (world.TryApplyDealRemoteDelItem(packet.BodyEncoded, out ClientItem item))
                log?.Invoke($"[deal] SM_DEALREMOTEDELITEM name='{item.NameString}' makeIndex={item.MakeIndex}");
            else
                log?.Invoke($"[deal] SM_DEALREMOTEDELITEM decode failed (len={packet.BodyEncoded.Length}).");

            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALCHGGOLD_OK, packet =>
        {
            int goldAfter = LegacyDealWindowRules.BuildGoldAfterFromPacketWords(packet.Header.Param, packet.Header.Tag);
            world.ApplyDealMyGoldChanged(packet.Header.Recog, goldAfter);
            onDealActionReleased?.Invoke();
            log?.Invoke($"[deal] SM_DEALCHGGOLD_OK dealGold={packet.Header.Recog} gold={goldAfter}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALCHGGOLD_FAIL, packet =>
        {
            int goldAfter = LegacyDealWindowRules.BuildGoldAfterFromPacketWords(packet.Header.Param, packet.Header.Tag);
            world.ApplyDealMyGoldChanged(packet.Header.Recog, goldAfter);
            onDealActionReleased?.Invoke();
            log?.Invoke($"[deal] SM_DEALCHGGOLD_FAIL dealGold={packet.Header.Recog} gold={goldAfter}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALREMOTECHGGOLD, packet =>
        {
            world.ApplyDealRemoteGold(packet.Header.Recog);
            playSound?.Invoke(LegacyDealWindowRules.GetRemoteGoldChangedSoundId());
            onRemoteGoldChanged?.Invoke();
            log?.Invoke($"[deal] SM_DEALREMOTECHGGOLD gold={packet.Header.Recog}");
            return ValueTask.CompletedTask;
        });

        dispatcher.Register(Grobal2.SM_DEALSUCCESS, _ =>
        {
            ApplyServerClose(LegacyDealWindowRules.ResolveServerClose(LegacyDealWindowServerCloseReason.Success));
            log?.Invoke("[deal] SM_DEALSUCCESS");
            return ValueTask.CompletedTask;
        });

        void ApplyServerClose(LegacyDealWindowServerCloseDecision decision)
        {
            DealItemPending? closingPending = null;
            if (decision.CloseWindow && onDealClosingPending != null)
                closingPending = getPending?.Invoke();

            if (decision.RestorePendingItem)
                RestorePendingDealItem();

            if (decision.CloseWindow)
                onDealClosingPending?.Invoke(closingPending);

            if (decision.ClearPending)
                clearPending?.Invoke();

            if (decision.RestoreLocalOfferItemsAndGold)
                world.CancelDealAndRestoreGold();
            else if (decision.CloseWindow)
                world.CloseDeal();

            if (decision.CloseWindow)
                onDealClosed?.Invoke();
        }

        void RestorePendingDealItem()
        {
            DealItemPending? pending = getPending?.Invoke();
            if (pending is { Action: DealPendingAction.AddItem } addPending)
                world.TryRestoreDealMyAddItemByLegacyAddItemBag(addPending.Item);
            else if (pending is { Action: DealPendingAction.DelItem } delPending)
            {
                world.TryRollbackDealMyDelItemBagPlacement(
                    delPending.Item,
                    delPending.TargetBagIndex,
                    delPending.TargetBagDisplacedItem,
                    delPending.TargetBagDisplacedIndex,
                    delPending.TargetBagDisplacedContinuesMoving);
                world.TryRestoreDealMyItem(delPending.Item);
                onDealDelRolledBack?.Invoke(delPending);
                clearItemSumCountPendingForMakeIndex?.Invoke(delPending.Item.MakeIndex);
            }
        }
    }
}
