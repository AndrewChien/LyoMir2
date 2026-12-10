using SystemModule;

namespace GameSvr
{
    internal static class MarketAssetTransactionCoordinator
    {
        private static readonly AsyncLocal<int> ValidationBypassDepth = new();
        internal static Func<bool> EnabledOverrideForValidation { get; set; }

        internal static IDisposable BeginValidationBypass()
        {
            ValidationBypassDepth.Value++;
            return new ValidationBypassScope();
        }

        internal static MarketPersistenceTransaction TryBegin(
            string operation,
            long listingId,
            params string[] participants)
        {
            if (!IsEnabled())
            {
                M2Share.ErrorMessage("[MARKET-TX] 市场资产事务已停写，拒绝新的资产修改。");
                return null;
            }

            if (ValidationBypassDepth.Value > 0)
            {
                return new MarketPersistenceTransaction
                {
                    TransactionId = Guid.NewGuid().ToString("N"),
                    Operation = operation ?? string.Empty,
                    CreatedUtc = DateTime.UtcNow,
                    State = MarketPersistenceTransactionState.Intent
                };
            }

            if (M2Share.FrontEngine == null)
            {
                M2Share.ErrorMessage("[MARKET-TX] FrontEngine 未初始化，拒绝资产事务。");
                return null;
            }

            MarketPersistenceTransaction transaction = PendingMarketTransactionJournal.TryCreateIntent(
                operation,
                listingId,
                participants,
                message => M2Share.ErrorMessage(message));
            if (transaction == null)
            {
                return null;
            }

            if (!M2Share.FrontEngine.TryEnqueueMarketPersistenceTransaction(transaction, out string rejectionReason))
            {
                PendingMarketTransactionJournal.Delete(transaction, message => M2Share.ErrorMessage(message));
                M2Share.ErrorMessage("[MARKET-TX] Character 域屏障入队失败，拒绝资产修改: " + rejectionReason);
                return null;
            }

            return transaction;
        }

        private static bool IsEnabled()
        {
            if (EnabledOverrideForValidation != null)
            {
                return EnabledOverrideForValidation();
            }

            string mode = Environment.GetEnvironmentVariable("LYOMIR2_MARKET_ASSET_TRANSACTION_MODE")
                ?.Trim()
                .ToUpperInvariant() ?? string.Empty;
            return mode is not ("DISABLED" or "OFF" or "FALSE" or "0");
        }

        internal static bool TryPrepare(
            MarketPersistenceTransaction transaction,
            params TPlayObject[] players)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            if (ValidationBypassDepth.Value > 0)
            {
                transaction.Packet = new MarketAssetTransactionPacket
                {
                    TransactionId = transaction.TransactionId,
                    CreatedUtcTicks = transaction.CreatedUtc.Ticks,
                    Operation = transaction.Operation,
                    Characters = Array.Empty<MarketCharacterSnapshotPacket>(),
                    Listings = Array.Empty<MarketListingSnapshotPacket>()
                };
                transaction.State = MarketPersistenceTransactionState.Prepared;
                return true;
            }

            TPlayObject[] distinctPlayers = players
                .Where(player => player != null)
                .GroupBy(player => player.m_sCharName ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToArray();
            if (distinctPlayers.Length is < 1 or > 2)
            {
                M2Share.ErrorMessage("[MARKET-TX] Prepared 必须捕获一至两个角色快照: id=" + transaction.TransactionId);
                return false;
            }

            var characterPackets = new MarketCharacterSnapshotPacket[distinctPlayers.Length];
            for (var index = 0; index < distinctPlayers.Length; index++)
            {
                TSaveRcd snapshot = CharacterSaveSnapshotFactory.Capture(distinctPlayers[index]);
                characterPackets[index] = new MarketCharacterSnapshotPacket
                {
                    Account = snapshot.sAccount ?? string.Empty,
                    CharacterName = snapshot.sChrName ?? string.Empty,
                    HumanData = snapshot.HumanRcd
                };
            }

            TDealOffInfo[] marketSnapshot = M2Share.SellOffMarket?.Snapshot() ?? Array.Empty<TDealOffInfo>();
            var listings = new List<MarketListingSnapshotPacket>(marketSnapshot.Length);
            foreach (TDealOffInfo deal in marketSnapshot)
            {
                if (deal == null)
                {
                    continue;
                }

                listings.Add(new MarketListingSnapshotPacket
                {
                    SellerName = deal.sDealCharName ?? string.Empty,
                    BuyerName = deal.sBuyCharName ?? string.Empty,
                    SellDateTimeTicks = deal.dSellDateTime.Ticks,
                    State = deal.N,
                    SellGold = deal.nSellGold,
                    MoneyType = deal.nMoneyType,
                    UseItemsJson = SellOffSnapshotJson.SerializeDeal(deal)
                });
            }

            var packet = new MarketAssetTransactionPacket
            {
                TransactionId = transaction.TransactionId,
                CreatedUtcTicks = transaction.CreatedUtc.Ticks,
                Operation = transaction.Operation,
                Characters = characterPackets,
                Listings = listings.ToArray()
            };
            return PendingMarketTransactionJournal.TryPrepare(
                transaction,
                packet,
                message => M2Share.ErrorMessage(message));
        }

        private sealed class ValidationBypassScope : IDisposable
        {
            private bool _disposed;

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                ValidationBypassDepth.Value = Math.Max(0, ValidationBypassDepth.Value - 1);
            }
        }

        internal static void Abort(MarketPersistenceTransaction transaction)
        {
            if (transaction == null || transaction.State != MarketPersistenceTransactionState.Intent)
            {
                return;
            }

            PendingMarketTransactionJournal.DeleteIntent(transaction, message => M2Share.ErrorMessage(message));
            transaction.State = MarketPersistenceTransactionState.Aborted;
        }

        internal static bool RecoverPreparedBeforeMarketLoad()
        {
            IReadOnlyList<MarketPersistenceTransaction> transactions = PendingMarketTransactionJournal.LoadPrepared(
                message => M2Share.ErrorMessage(message));
            if (transactions.Count == 0)
            {
                return true;
            }

            if (!HumDataService.DBSocketConnected()
                && (M2Share.DataServer == null || !M2Share.DataServer.StartAndWaitConnected(TimeSpan.FromSeconds(5))))
            {
                M2Share.ErrorMessage("[MARKET-TX] 启动恢复无法连接 DBSvr，禁止在 Prepared 事务应用前加载市场。");
                return false;
            }

            foreach (MarketPersistenceTransaction transaction in transactions)
            {
                if (!HumDataService.ApplyMarketAssetTransaction(transaction.Packet))
                {
                    M2Share.ErrorMessage("[MARKET-TX] 启动恢复失败，禁止接受玩家: id=" + transaction.TransactionId);
                    return false;
                }

                PendingMarketTransactionJournal.Delete(transaction, message => M2Share.ErrorMessage(message));
            }

            M2Share.MainOutMessage("[MARKET-TX] 启动阶段已重放 Prepared 市场事务: count=" + transactions.Count);
            return true;
        }
    }
}
