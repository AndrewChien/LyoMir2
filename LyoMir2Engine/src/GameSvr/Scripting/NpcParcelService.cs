using System.Globalization;
using GameSvr.Runtime;
using SystemModule;

namespace GameSvr.Scripting
{
    public sealed class NpcParcelCostPreview
    {
        internal NpcParcelCostPreview(
            bool success,
            string message,
            MailCostOperation operation,
            ulong[] itemUniqueIds,
            IReadOnlyList<TUserItem> items,
            uint gold,
            bool requestedStamped,
            bool effectiveStamped,
            uint baseCost,
            uint cost,
            ScriptHookResult decision)
        {
            Success = success;
            Message = message ?? string.Empty;
            Operation = operation;
            ItemUniqueIds = itemUniqueIds ?? Array.Empty<ulong>();
            Items = items ?? Array.Empty<TUserItem>();
            Gold = gold;
            RequestedStamped = requestedStamped;
            EffectiveStamped = effectiveStamped;
            BaseCost = baseCost;
            Cost = cost;
            Decision = decision;
        }

        public bool Success { get; }
        public bool CanSend => Success;
        public string Message { get; }
        public MailCostOperation Operation { get; }
        public ulong[] ItemUniqueIds { get; }
        public IReadOnlyList<TUserItem> Items { get; }
        public uint Gold { get; }
        public bool RequestedStamped { get; }
        public bool EffectiveStamped { get; }
        public uint BaseCost { get; }
        public uint Cost { get; }
        public ScriptHookResult Decision { get; }

        internal static NpcParcelCostPreview Failed(string message, MailCostOperation operation = MailCostOperation.Preview)
        {
            return new NpcParcelCostPreview(
                success: false,
                message: message,
                operation: operation,
                itemUniqueIds: Array.Empty<ulong>(),
                items: Array.Empty<TUserItem>(),
                gold: 0,
                requestedStamped: false,
                effectiveStamped: false,
                baseCost: 0,
                cost: 0,
                decision: ScriptHookResult.Cancel);
        }
    }

    public sealed class NpcParcelSendResult
    {
        internal NpcParcelSendResult(
            bool success,
            string message,
            int parcelId,
            string senderName,
            string receiverName,
            uint gold,
            uint cost,
            int itemCount,
            ScriptHookResult decision,
            bool pending = false)
        {
            Success = success;
            Message = message ?? string.Empty;
            ParcelId = parcelId;
            SenderName = senderName ?? string.Empty;
            ReceiverName = receiverName ?? string.Empty;
            Gold = gold;
            Cost = cost;
            ItemCount = itemCount;
            Decision = decision;
            Pending = pending;
        }

        public bool Success { get; }
        public string Message { get; }
        public int ParcelId { get; }
        public string SenderName { get; }
        public string ReceiverName { get; }
        public uint Gold { get; }
        public uint Cost { get; }
        public int ItemCount { get; }
        public ScriptHookResult Decision { get; }
        public bool Pending { get; }

        internal static NpcParcelSendResult Failed(string message, ScriptHookResult decision = ScriptHookResult.Cancel)
        {
            return new NpcParcelSendResult(false, message, 0, string.Empty, string.Empty, 0, 0, 0, decision);
        }
    }

    public sealed class NpcParcelCollectResult
    {
        internal NpcParcelCollectResult(bool success, string message, int parcelCount, int itemCount, uint gold, bool pending = false)
        {
            Success = success;
            Message = message ?? string.Empty;
            ParcelCount = parcelCount;
            ItemCount = itemCount;
            Gold = gold;
            Pending = pending;
        }

        public bool Success { get; }
        public string Message { get; }
        public int ParcelCount { get; }
        public int ItemCount { get; }
        public uint Gold { get; }
        public bool Pending { get; }

        internal static NpcParcelCollectResult Empty(string message)
        {
            return new NpcParcelCollectResult(false, message, 0, 0, 0);
        }
    }

    internal static class NpcParcelService
    {
        private const uint BaseParcelCost = 10;
        private const uint PerItemCost = 2;
        private const uint GoldAttachmentCost = 1;
        private const uint StampedCost = 5;
        private static readonly object SyncRoot = new object();
        private static readonly List<NpcParcelRecord> Parcels = new List<NpcParcelRecord>();
        private static int _nextParcelId = 1;

        public static NpcParcelCostPreview Preview(TPlayObject sender, IEnumerable<int> itemMakeIndexes, uint gold, bool stamped, MailCostOperation operation)
        {
            if (!TryBuildRequest(sender, itemMakeIndexes, gold, stamped, operation, out var request, out var message))
            {
                return NpcParcelCostPreview.Failed(message, operation);
            }

            var decision = M2Share.CSharpScriptManager?.TryHandleMailCostBefore(request) ?? request.Decision;
            if (decision == ScriptHookResult.Cancel || request.Decision == ScriptHookResult.Cancel)
            {
                return new NpcParcelCostPreview(
                    false,
                    string.IsNullOrWhiteSpace(request.FailMessage) ? "邮件费用 Hook 已取消本次邮件操作。" : request.FailMessage,
                    operation,
                    request.ItemUniqueIds,
                    request.Items,
                    request.Gold,
                    request.RequestedStamped,
                    request.EffectiveStamped,
                    request.BaseCost,
                    request.Cost,
                    ScriptHookResult.Cancel);
            }

            var effectiveDecision = request.Decision == ScriptHookResult.Continue ? decision : request.Decision;
            var result = new MailCostResult(
                request.Player,
                request.Operation,
                request.ItemUniqueIds,
                request.Items,
                request.Gold,
                request.RequestedStamped,
                request.EffectiveStamped,
                request.BaseCost,
                request.Cost,
                executedLegacy: effectiveDecision == ScriptHookResult.Continue,
                effectiveDecision);

            var afterDecision = M2Share.CSharpScriptManager?.TryHandleMailCostAfter(result) ?? ScriptHookResult.Continue;
            if (afterDecision == ScriptHookResult.Cancel)
            {
                return new NpcParcelCostPreview(
                    false,
                    "邮件费用后置 Hook 已取消本次邮件操作。",
                    operation,
                    result.ItemUniqueIds,
                    result.Items,
                    result.Gold,
                    result.RequestedStamped,
                    result.EffectiveStamped,
                    result.BaseCost,
                    result.Cost,
                    ScriptHookResult.Cancel);
            }

            if (afterDecision != ScriptHookResult.Continue)
            {
                effectiveDecision = afterDecision;
            }

            return new NpcParcelCostPreview(
                true,
                string.Empty,
                operation,
                result.ItemUniqueIds,
                result.Items,
                result.Gold,
                result.RequestedStamped,
                result.EffectiveStamped,
                result.BaseCost,
                result.Cost,
                effectiveDecision);
        }

        public static NpcParcelSendResult Send(TPlayObject sender, string receiverName, IEnumerable<int> itemMakeIndexes, uint gold, bool stamped)
        {
            receiverName = NormalizeName(receiverName);
            if (string.IsNullOrEmpty(receiverName))
            {
                return NpcParcelSendResult.Failed("收件人不能为空。");
            }

            var preview = Preview(sender, itemMakeIndexes, gold, stamped, MailCostOperation.Send);
            if (!preview.Success)
            {
                return NpcParcelSendResult.Failed(preview.Message, preview.Decision);
            }

            if (!TryResolveItems(sender, preview.ItemUniqueIds.Select(id => (int)id), out var selectedItems, out var message))
            {
                return NpcParcelSendResult.Failed(message);
            }

            if (!TryCalculateRequiredGold(preview.Gold, preview.Cost, out var requiredGold) || sender.m_nGold < requiredGold)
            {
                return NpcParcelSendResult.Failed("金币不足，无法支付邮件金币和手续费。");
            }

            var parcel = new NpcParcelRecord
            {
                ParcelId = NextParcelId(),
                SenderName = NormalizeName(sender.m_sCharName),
                ReceiverName = receiverName,
                Gold = preview.Gold,
                Cost = preview.Cost,
                Stamped = preview.EffectiveStamped,
                Items = CloneItems(selectedItems),
                CreatedTick = HUtil32.GetTickCount()
            };

            if (NpcParcelStore.HasPersistenceTarget && ScriptMainTickIsolation.IsInWorldTick)
            {
                return TryQueuePersistentSend(sender, parcel, requiredGold, preview.Decision);
            }

            if (!sender.DecGold(requiredGold))
            {
                return NpcParcelSendResult.Failed("扣除邮件金币和手续费失败。");
            }

            for (var i = 0; i < selectedItems.Count; i++)
            {
                sender.m_ItemList.Remove(selectedItems[i]);
            }

            if (NpcParcelStore.HasPersistenceTarget)
            {
                if (!NpcParcelStore.TrySave(parcel, out var persistedParcelId, out var saveMessage))
                {
                    RestoreSenderAfterFailedSend(sender, selectedItems, requiredGold);
                    return NpcParcelSendResult.Failed("邮件持久化失败，已回滚金币和物品: " + saveMessage);
                }

                parcel.ParcelId = persistedParcelId;
            }
            else
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        Parcels.Add(parcel);
                    }
                }
            }

            return new NpcParcelSendResult(
                true,
                string.Empty,
                parcel.ParcelId,
                parcel.SenderName,
                parcel.ReceiverName,
                parcel.Gold,
                parcel.Cost,
                parcel.Items.Count,
                preview.Decision);
        }

        private static NpcParcelSendResult TryQueuePersistentSend(
            TPlayObject sender,
            NpcParcelRecord parcel,
            int requiredGold,
            ScriptHookResult decision)
        {
            var target = PlayerTarget.From(sender);
            int payloadBytes = EstimateParcelPayload(parcel);
            bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "npc-parcel-send",
                target.PlayerName + "->" + parcel.ReceiverName,
                payloadBytes,
                () => NpcParcelStore.TrySave(parcel, out int parcelId, out string message)
                    ? ScriptDatabaseWorkResult.Succeeded(parcelId)
                    : ScriptDatabaseWorkResult.Failed(message),
                result => CompletePersistentSend(target, parcel, requiredGold, decision, result));
            if (!accepted)
            {
                return NpcParcelSendResult.Failed("邮件数据库队列已满或正在停服，请稍后重试。");
            }

            return new NpcParcelSendResult(
                true,
                "邮件已进入持久化队列。",
                0,
                parcel.SenderName,
                parcel.ReceiverName,
                parcel.Gold,
                parcel.Cost,
                parcel.Items.Count,
                decision,
                pending: true);
        }

        private static void CompletePersistentSend(
            in PlayerTarget target,
            NpcParcelRecord parcel,
            int requiredGold,
            ScriptHookResult decision,
            ScriptDatabaseWorkResult result)
        {
            TPlayObject sender = ResolvePlayer(target);
            if (!result.Success || result.Value is not int parcelId || parcelId <= 0)
            {
                sender?.CompleteQueuedNpcParcelSend(NpcParcelSendResult.Failed("邮件持久化失败: " + result.Error));
                return;
            }

            if (sender == null
                || !TryResolveItems(sender, parcel.Items.Select(static item => item.MakeIndex), out List<TUserItem> selectedItems, out _)
                || sender.m_nGold < requiredGold
                || !sender.DecGold(requiredGold))
            {
                QueueParcelDeleteCompensation(parcelId, target.PlayerName, "send-resource-revalidation");
                sender?.CompleteQueuedNpcParcelSend(NpcParcelSendResult.Failed("邮件保存完成前物品或金币状态已变化，本次发送已取消。"));
                return;
            }

            for (int i = 0; i < selectedItems.Count; i++)
            {
                sender.m_ItemList.Remove(selectedItems[i]);
            }

            parcel.ParcelId = parcelId;
            sender.CompleteQueuedNpcParcelSend(new NpcParcelSendResult(
                true,
                string.Empty,
                parcelId,
                parcel.SenderName,
                parcel.ReceiverName,
                parcel.Gold,
                parcel.Cost,
                parcel.Items.Count,
                decision));
        }

        private static void QueueParcelDeleteCompensation(int parcelId, string playerName, string reason)
        {
            bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "npc-parcel-compensation",
                playerName + '/' + reason,
                256,
                () => NpcParcelStore.TryDelete(parcelId, out string message)
                    ? ScriptDatabaseWorkResult.Succeeded()
                    : ScriptDatabaseWorkResult.Failed(message));
            if (!accepted)
            {
                M2Share.ErrorMessage("[NPC-PARCEL-COMPENSATION-REJECTED] parcelId=" + parcelId + " reason=" + reason);
            }
        }

        private static int EstimateParcelPayload(NpcParcelRecord parcel)
        {
            long bytes = ScriptDatabaseRuntimeService.EstimateUtf8Payload(parcel?.SenderName, 256)
                + ScriptDatabaseRuntimeService.EstimateUtf8Payload(parcel?.ReceiverName, 0)
                + (long)(parcel?.Items?.Count ?? 0) * 256L;
            return (int)Math.Min(int.MaxValue, Math.Max(1L, bytes));
        }

        private static TPlayObject ResolvePlayer(in PlayerTarget target)
        {
            TPlayObject player = M2Share.UserEngine?.GetPlayObject(target.PlayerName);
            return player != null
                && player.ObjectId == target.ObjectId
                && player.m_nSessionID == target.SessionId
                ? player
                : null;
        }

        private readonly record struct PlayerTarget(string PlayerName, int ObjectId, int SessionId)
        {
            internal static PlayerTarget From(TPlayObject player) => new(
                player?.m_sCharName ?? string.Empty,
                player?.ObjectId ?? 0,
                player?.m_nSessionID ?? 0);
        }

        public static NpcParcelCollectResult Collect(TPlayObject receiver)
        {
            if (receiver == null)
            {
                return NpcParcelCollectResult.Empty("玩家为空，无法领取邮件。");
            }

            var receiverName = NormalizeName(receiver.m_sCharName);
            if (string.IsNullOrEmpty(receiverName))
            {
                return NpcParcelCollectResult.Empty("玩家名为空，无法领取邮件。");
            }

            if (NpcParcelStore.HasPersistenceTarget && ScriptMainTickIsolation.IsInWorldTick)
            {
                return TryQueuePersistentCollect(receiver, receiverName);
            }

            List<NpcParcelRecord> pending;
            var persistent = NpcParcelStore.HasPersistenceTarget;
            if (persistent)
            {
                if (!NpcParcelStore.TryLoadPending(receiverName, out pending, out var loadMessage))
                {
                    return NpcParcelCollectResult.Empty("读取邮件持久化队列失败: " + loadMessage);
                }
            }
            else
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        pending = Parcels
                            .Where(parcel => string.Equals(parcel.ReceiverName, receiverName, StringComparison.OrdinalIgnoreCase))
                            .OrderBy(parcel => parcel.ParcelId)
                            .ToList();
                    }
                }
            }

            if (pending.Count == 0)
            {
                return NpcParcelCollectResult.Empty("没有可领取的邮件。");
            }

            var collectedParcels = 0;
            var collectedItems = 0;
            uint collectedGold = 0;

            for (var i = 0; i < pending.Count; i++)
            {
                var parcel = pending[i];
                if (receiver.m_ItemList.Count + parcel.Items.Count > Grobal2.MAXBAGITEM)
                {
                    break;
                }

                if (!CanReceiveGold(receiver, parcel.Gold))
                {
                    break;
                }

                if (persistent)
                {
                    if (!NpcParcelStore.TryDelete(parcel.ParcelId, out _))
                    {
                        continue;
                    }
                }
                else
                {
                    using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
                    {
                        lock (__lyoLockScope.Target)
                        {
                            __lyoLockScope.MarkAcquired();
                            if (!Parcels.Remove(parcel))
                            {
                                continue;
                            }
                        }
                    }
                }

                if (!AddGold(receiver, parcel.Gold))
                {
                    if (persistent)
                    {
                        NpcParcelStore.TrySave(parcel, out _, out _);
                    }
                    else
                    {
                        using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
                        {
                            lock (__lyoLockScope.Target)
                            {
                                __lyoLockScope.MarkAcquired();
                                Parcels.Add(parcel);
                            }
                        }
                    }

                    break;
                }

                for (var itemIndex = 0; itemIndex < parcel.Items.Count; itemIndex++)
                {
                    receiver.AddItemToBag(CloneItem(parcel.Items[itemIndex]));
                }

                collectedParcels++;
                collectedItems += parcel.Items.Count;
                collectedGold = AddSaturated(collectedGold, parcel.Gold);
            }

            if (collectedParcels == 0)
            {
                return NpcParcelCollectResult.Empty("包裹空间或金币上限不足，无法领取邮件。");
            }

            return new NpcParcelCollectResult(true, string.Empty, collectedParcels, collectedItems, collectedGold);
        }

        private static NpcParcelCollectResult TryQueuePersistentCollect(TPlayObject receiver, string receiverName)
        {
            var target = PlayerTarget.From(receiver);
            bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "npc-parcel-collect-load",
                receiverName,
                ScriptDatabaseRuntimeService.EstimateUtf8Payload(receiverName, 256),
                () => NpcParcelStore.TryLoadPending(receiverName, out List<NpcParcelRecord> parcels, out string message)
                    ? ScriptDatabaseWorkResult.Succeeded(parcels)
                    : ScriptDatabaseWorkResult.Failed(message),
                result => CompletePersistentCollectLoad(target, result));
            return accepted
                ? new NpcParcelCollectResult(true, "邮件领取请求已进入持久化队列。", 0, 0, 0, pending: true)
                : NpcParcelCollectResult.Empty("邮件数据库队列已满或正在停服，请稍后重试。");
        }

        private static void CompletePersistentCollectLoad(in PlayerTarget target, ScriptDatabaseWorkResult result)
        {
            TPlayObject receiver = ResolvePlayer(target);
            if (receiver == null)
            {
                return;
            }
            if (!result.Success || result.Value is not List<NpcParcelRecord> parcels)
            {
                receiver.CompleteQueuedNpcParcelCollect(NpcParcelCollectResult.Empty("读取邮件持久化队列失败: " + result.Error));
                return;
            }
            if (parcels.Count == 0)
            {
                receiver.CompleteQueuedNpcParcelCollect(NpcParcelCollectResult.Empty("没有可领取的邮件。"));
                return;
            }

            QueueNextPersistentCollect(new QueuedCollectState(target, parcels));
        }

        private static void QueueNextPersistentCollect(QueuedCollectState state)
        {
            TPlayObject receiver = ResolvePlayer(state.Target);
            if (receiver == null)
            {
                return;
            }

            while (state.Index < state.Parcels.Count)
            {
                NpcParcelRecord parcel = state.Parcels[state.Index++];
                if (receiver.m_ItemList.Count + parcel.Items.Count > Grobal2.MAXBAGITEM
                    || !CanReceiveGold(receiver, parcel.Gold))
                {
                    FinishPersistentCollect(receiver, state);
                    return;
                }

                bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                    "npc-parcel-collect-delete",
                    state.Target.PlayerName + '/' + parcel.ParcelId,
                    256,
                    () => NpcParcelStore.TryDelete(parcel.ParcelId, out string message)
                        ? ScriptDatabaseWorkResult.Succeeded()
                        : ScriptDatabaseWorkResult.Failed(message),
                    result => CompletePersistentCollectDelete(state, parcel, result));
                if (!accepted)
                {
                    receiver.CompleteQueuedNpcParcelCollect(NpcParcelCollectResult.Empty("邮件删除队列已满，领取已停止，请稍后重试。"));
                }
                return;
            }

            FinishPersistentCollect(receiver, state);
        }

        private static void CompletePersistentCollectDelete(
            QueuedCollectState state,
            NpcParcelRecord parcel,
            ScriptDatabaseWorkResult result)
        {
            TPlayObject receiver = ResolvePlayer(state.Target);
            if (receiver == null)
            {
                if (result.Success)
                {
                    QueueParcelRestoreCompensation(parcel, state.Target.PlayerName, "collect-player-disconnected");
                }
                return;
            }

            if (!result.Success)
            {
                QueueNextPersistentCollect(state);
                return;
            }

            if (receiver.m_ItemList.Count + parcel.Items.Count > Grobal2.MAXBAGITEM
                || !CanReceiveGold(receiver, parcel.Gold)
                || !AddGold(receiver, parcel.Gold))
            {
                QueueParcelRestoreCompensation(parcel, state.Target.PlayerName, "collect-resource-revalidation");
                FinishPersistentCollect(receiver, state);
                return;
            }

            for (int i = 0; i < parcel.Items.Count; i++)
            {
                receiver.AddItemToBag(CloneItem(parcel.Items[i]));
            }
            state.CollectedParcels++;
            state.CollectedItems += parcel.Items.Count;
            state.CollectedGold = AddSaturated(state.CollectedGold, parcel.Gold);
            QueueNextPersistentCollect(state);
        }

        private static void FinishPersistentCollect(TPlayObject receiver, QueuedCollectState state)
        {
            NpcParcelCollectResult result = state.CollectedParcels == 0
                ? NpcParcelCollectResult.Empty("包裹空间、金币上限或数据库状态不允许领取邮件。")
                : new NpcParcelCollectResult(
                    true,
                    string.Empty,
                    state.CollectedParcels,
                    state.CollectedItems,
                    state.CollectedGold);
            receiver.CompleteQueuedNpcParcelCollect(result);
        }

        private static void QueueParcelRestoreCompensation(NpcParcelRecord parcel, string playerName, string reason)
        {
            bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "npc-parcel-compensation",
                playerName + '/' + reason,
                EstimateParcelPayload(parcel),
                () => NpcParcelStore.TrySave(parcel, out _, out string message)
                    ? ScriptDatabaseWorkResult.Succeeded()
                    : ScriptDatabaseWorkResult.Failed(message));
            if (!accepted)
            {
                M2Share.ErrorMessage("[NPC-PARCEL-COMPENSATION-REJECTED] parcelId=" + parcel.ParcelId + " reason=" + reason);
            }
        }

        private sealed class QueuedCollectState
        {
            internal QueuedCollectState(PlayerTarget target, List<NpcParcelRecord> parcels)
            {
                Target = target;
                Parcels = parcels;
            }

            internal PlayerTarget Target { get; }
            internal List<NpcParcelRecord> Parcels { get; }
            internal int Index { get; set; }
            internal int CollectedParcels { get; set; }
            internal int CollectedItems { get; set; }
            internal uint CollectedGold { get; set; }
        }

        internal static void ClearForValidation()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    Parcels.Clear();
                    _nextParcelId = 1;
                }
            }

            if (NpcParcelStore.HasValidationTarget)
            {
                NpcParcelStore.TryClearAll(out _);
            }
        }

        private static void RestoreSenderAfterFailedSend(TPlayObject sender, IReadOnlyList<TUserItem> selectedItems, int requiredGold)
        {
            if (sender == null)
            {
                return;
            }

            if (requiredGold > 0)
            {
                AddGold(sender, (uint)requiredGold);
            }

            if (selectedItems == null)
            {
                return;
            }

            for (var i = 0; i < selectedItems.Count; i++)
            {
                var item = selectedItems[i];
                if (item != null && !sender.m_ItemList.Any(candidate => candidate != null && candidate.MakeIndex == item.MakeIndex))
                {
                    sender.AddItemToBag(item);
                }
            }
        }

        private static bool TryBuildRequest(
            TPlayObject sender,
            IEnumerable<int> itemMakeIndexes,
            uint gold,
            bool stamped,
            MailCostOperation operation,
            out MailCostRequest request,
            out string message)
        {
            request = null;
            if (sender == null)
            {
                message = "玩家为空，无法执行邮件操作。";
                return false;
            }

            if (!TryResolveItems(sender, itemMakeIndexes, out var items, out message))
            {
                return false;
            }

            if (items.Count == 0 && gold == 0)
            {
                message = "邮件必须包含物品或金币。";
                return false;
            }

            for (var i = 0; i < items.Count; i++)
            {
                if (!sender.CanMoveStandardItem(items[i], GoodItem.BindNoMail, "邮件发送"))
                {
                    message = "存在禁止邮件发送的物品。";
                    return false;
                }
            }

            var itemIds = items.Select(item => (ulong)Math.Max(0, item.MakeIndex)).ToArray();
            var baseCost = CalculateBaseCost(items.Count, gold, stamped);
            request = new MailCostRequest(
                sender,
                operation,
                itemIds,
                items,
                gold,
                requestedStamped: stamped,
                effectiveStamped: stamped,
                baseCost: baseCost,
                cost: baseCost);
            message = string.Empty;
            return true;
        }

        private static bool TryResolveItems(TPlayObject sender, IEnumerable<int> itemMakeIndexes, out List<TUserItem> items, out string message)
        {
            items = new List<TUserItem>();
            if (sender?.m_ItemList == null)
            {
                message = "玩家背包不可用。";
                return false;
            }

            var requested = (itemMakeIndexes ?? Array.Empty<int>())
                .Where(makeIndex => makeIndex > 0)
                .ToList();
            if (requested.Count == 0)
            {
                message = string.Empty;
                return true;
            }

            var unique = new HashSet<int>();
            for (var i = 0; i < requested.Count; i++)
            {
                if (!unique.Add(requested[i]))
                {
                    message = "邮件物品列表包含重复的 MakeIndex。";
                    return false;
                }
            }

            for (var i = 0; i < requested.Count; i++)
            {
                var makeIndex = requested[i];
                var item = sender.m_ItemList.FirstOrDefault(candidate => candidate != null && candidate.MakeIndex == makeIndex);
                if (item == null)
                {
                    message = "未在背包中找到邮件物品 MakeIndex=" + makeIndex.ToString(CultureInfo.InvariantCulture) + "。";
                    return false;
                }

                items.Add(item);
            }

            message = string.Empty;
            return true;
        }

        private static uint CalculateBaseCost(int itemCount, uint gold, bool stamped)
        {
            var cost = BaseParcelCost;
            cost = AddSaturated(cost, MultiplySaturated(PerItemCost, Math.Max(0, itemCount)));
            if (gold > 0)
            {
                cost = AddSaturated(cost, GoldAttachmentCost);
            }

            if (stamped)
            {
                cost = AddSaturated(cost, StampedCost);
            }

            return cost;
        }

        private static bool TryCalculateRequiredGold(uint gold, uint cost, out int requiredGold)
        {
            var total = (ulong)gold + cost;
            if (total > int.MaxValue)
            {
                requiredGold = 0;
                return false;
            }

            requiredGold = (int)total;
            return true;
        }

        private static bool CanReceiveGold(TPlayObject receiver, uint gold)
        {
            if (gold == 0)
            {
                return true;
            }

            if (gold > int.MaxValue)
            {
                return false;
            }

            var maxGold = M2Share.g_Config?.nHumanMaxGold ?? int.MaxValue;
            return (long)receiver.m_nGold + gold <= maxGold;
        }

        private static bool AddGold(TPlayObject receiver, uint gold)
        {
            if (gold == 0)
            {
                return true;
            }

            if (gold > int.MaxValue)
            {
                return false;
            }

            if (M2Share.g_Config == null)
            {
                if ((long)receiver.m_nGold + gold > int.MaxValue)
                {
                    return false;
                }

                receiver.m_nGold += (int)gold;
                return true;
            }

            return receiver.IncGold((int)gold);
        }

        private static int NextParcelId()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(SyncRoot, 39, "GameSvr/Scripting/NpcParcelService.cs :: SyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_nextParcelId == int.MaxValue)
                    {
                        _nextParcelId = 1;
                    }

                    return _nextParcelId++;
                }
            }
        }

        private static string NormalizeName(string value)
        {
            return (value ?? string.Empty).Trim();
        }

        private static uint AddSaturated(uint left, uint right)
        {
            return uint.MaxValue - left < right ? uint.MaxValue : left + right;
        }

        private static uint MultiplySaturated(uint value, int count)
        {
            if (count <= 0 || value == 0)
            {
                return 0;
            }

            var result = (ulong)value * (uint)count;
            return result > uint.MaxValue ? uint.MaxValue : (uint)result;
        }

        private static List<TUserItem> CloneItems(IReadOnlyList<TUserItem> source)
        {
            var result = new List<TUserItem>();
            if (source == null)
            {
                return result;
            }

            for (var i = 0; i < source.Count; i++)
            {
                var item = source[i];
                if (item != null)
                {
                    result.Add(CloneItem(item));
                }
            }

            return result;
        }

        private static TUserItem CloneItem(TUserItem source)
        {
            return new TUserItem(source);
        }

    }

    internal sealed class NpcParcelRecord
    {
        public int ParcelId { get; set; }
        public string SenderName { get; set; } = string.Empty;
        public string ReceiverName { get; set; } = string.Empty;
        public uint Gold { get; set; }
        public uint Cost { get; set; }
        public bool Stamped { get; set; }
        public List<TUserItem> Items { get; set; } = new List<TUserItem>();
        public long CreatedTick { get; set; }
        public DateTimeOffset? CreatedAtUtc { get; set; }
    }
}
