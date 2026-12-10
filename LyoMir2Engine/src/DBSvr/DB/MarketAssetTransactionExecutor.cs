using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using DBSvr.DB.Schema;
using SystemModule;
using SystemModule.Common;

namespace DBSvr
{
    internal static class MarketAssetTransactionExecutor
    {
        internal static bool Apply(MarketAssetTransactionPacket packet)
        {
            Validate(packet);
            DatabaseProviderKind provider = DatabaseConfig.ParseProvider(DBShare.DbType);
            return SqlSaveResilience.Execute(
                provider,
                SqlSaveDomain.Character,
                "MarketAssetTransaction:" + packet.TransactionId,
                () => ApplyCore(provider, packet));
        }

        private static bool ApplyCore(DatabaseProviderKind provider, MarketAssetTransactionPacket packet)
        {
            using IDbConnection connection = DatabaseConnectionFactory.CreateOpenConnection(provider, DBShare.DBConnection);
            using IDbTransaction transaction = connection.BeginTransaction();
            var telemetry = new List<PlayDataSaveBatchTelemetry>();
            try
            {
                string appliedHash = ReadAppliedHash(connection, transaction, packet.TransactionId);
                if (appliedHash != null)
                {
                    if (!string.Equals(appliedHash, packet.PayloadHash, StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException("市场事务 ID 已存在但载荷哈希不一致: " + packet.TransactionId);
                    }

                    transaction.Commit();
                    return true;
                }

                bool sqliteNullGuard = provider == DatabaseProviderKind.Sqlite;
                foreach (MarketCharacterSnapshotPacket character in packet.Characters)
                {
                    int playerId = ReadActivePlayerId(connection, transaction, character.CharacterName);
                    if (playerId <= 0)
                    {
                        throw new InvalidOperationException("市场事务角色不存在: " + character.CharacterName);
                    }

                    character.HumanData.Header.sName = character.CharacterName;
                    character.HumanData.Data.sCharName = character.CharacterName;
                    PlayDataSaveExecutor.UpdateCharacterInTransaction(
                        provider,
                        connection,
                        transaction,
                        sqliteNullGuard,
                        playerId,
                        character.HumanData,
                        "MarketAssetTransaction",
                        out PlayDataSaveBatchTelemetry characterTelemetry);
                    telemetry.Add(characterTelemetry);
                }

                ReplaceMarketSnapshot(connection, transaction, packet.Listings);
                InsertAppliedTransaction(connection, transaction, packet);
                transaction.Commit();
                foreach (PlayDataSaveBatchTelemetry item in telemetry)
                {
                    item.Complete(committed: true);
                }

                return true;
            }
            catch (Exception ex)
            {
                try
                {
                    transaction.Rollback();
                }
                catch (Exception rollbackException)
                {
                    DBShare.MainOutMessage("[MARKET-TX] 回滚失败。Original=" + ex.Message + "; Rollback=" + rollbackException.Message);
                }

                foreach (PlayDataSaveBatchTelemetry item in telemetry)
                {
                    item.Complete(committed: false);
                }

                throw;
            }
        }

        private static void Validate(MarketAssetTransactionPacket packet)
        {
            ArgumentNullException.ThrowIfNull(packet);
            if (!Guid.TryParseExact(packet.TransactionId, "N", out _))
            {
                throw new InvalidOperationException("市场事务 ID 非法。");
            }

            if (string.IsNullOrWhiteSpace(packet.PayloadHash) || packet.PayloadHash.Length != 64)
            {
                throw new InvalidOperationException("市场事务载荷哈希非法。");
            }

            if (!MarketAssetTransactionHash.IsValid(packet))
            {
                throw new InvalidOperationException("市场事务载荷哈希校验失败。");
            }

            packet.Characters ??= Array.Empty<MarketCharacterSnapshotPacket>();
            packet.Listings ??= Array.Empty<MarketListingSnapshotPacket>();
            if (packet.Characters.Length is < 1 or > 2)
            {
                throw new InvalidOperationException("市场事务必须包含一至两个角色绝对快照。");
            }

            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (MarketCharacterSnapshotPacket character in packet.Characters)
            {
                if (character?.HumanData?.Data == null
                    || string.IsNullOrWhiteSpace(character.CharacterName)
                    || !names.Add(character.CharacterName.Trim()))
                {
                    throw new InvalidOperationException("市场事务角色快照为空或重复。");
                }
            }
        }

        private static string ReadAppliedHash(IDbConnection connection, IDbTransaction transaction, string transactionId)
        {
            using IDbCommand command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "SELECT PayloadHash FROM TBL_MARKET_ASSET_TX WHERE TransactionId=@TransactionId");
            DatabaseCommandUtil.AddParameter(command, "@TransactionId", transactionId);
            object value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? null : Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        private static int ReadActivePlayerId(IDbConnection connection, IDbTransaction transaction, string characterName)
        {
            using IDbCommand command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "SELECT Id FROM TBL_CHARACTER WHERE UPPER(FLD_CharName)=@NameKey AND COALESCE(FLD_Deleted,0)=0");
            DatabaseCommandUtil.AddParameter(command, "@NameKey", characterName.Trim().ToUpperInvariant());
            object value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static void ReplaceMarketSnapshot(
            IDbConnection connection,
            IDbTransaction transaction,
            MarketListingSnapshotPacket[] listings)
        {
            using (IDbCommand delete = DatabaseCommandUtil.CreateCommand(connection, transaction, "DELETE FROM TBL_GOLDSALES"))
            {
                DatabaseCommandUtil.ExecuteNonQuery(delete);
            }

            const string insertSql = "INSERT INTO TBL_GOLDSALES " +
                "(DealCharName, BuyCharName, SellDateTime, State, SellGold, MoneyType, UseItems) " +
                "VALUES (@SellerName, @BuyerName, @SellDateTime, @State, @SellGold, @MoneyType, @UseItems)";
            foreach (MarketListingSnapshotPacket listing in listings)
            {
                if (listing == null)
                {
                    continue;
                }

                using IDbCommand insert = DatabaseCommandUtil.CreateCommand(connection, transaction, insertSql);
                DatabaseCommandUtil.AddParameter(insert, "@SellerName", listing.SellerName ?? string.Empty);
                DatabaseCommandUtil.AddParameter(insert, "@BuyerName", listing.BuyerName ?? string.Empty);
                DatabaseCommandUtil.AddParameter(insert, "@SellDateTime", new DateTime(listing.SellDateTimeTicks, DateTimeKind.Unspecified));
                DatabaseCommandUtil.AddParameter(insert, "@State", listing.State);
                DatabaseCommandUtil.AddParameter(insert, "@SellGold", listing.SellGold);
                DatabaseCommandUtil.AddParameter(insert, "@MoneyType", listing.MoneyType);
                DatabaseCommandUtil.AddParameter(insert, "@UseItems", listing.UseItemsJson ?? string.Empty);
                DatabaseCommandUtil.ExecuteNonQuery(insert);
            }
        }

        private static void InsertAppliedTransaction(
            IDbConnection connection,
            IDbTransaction transaction,
            MarketAssetTransactionPacket packet)
        {
            using IDbCommand command = DatabaseCommandUtil.CreateCommand(
                connection,
                transaction,
                "INSERT INTO TBL_MARKET_ASSET_TX (TransactionId, PayloadHash, Operation, AppliedAt) " +
                "VALUES (@TransactionId, @PayloadHash, @Operation, CURRENT_TIMESTAMP)");
            DatabaseCommandUtil.AddParameter(command, "@TransactionId", packet.TransactionId);
            DatabaseCommandUtil.AddParameter(command, "@PayloadHash", packet.PayloadHash);
            DatabaseCommandUtil.AddParameter(command, "@Operation", packet.Operation ?? string.Empty);
            DatabaseCommandUtil.ExecuteNonQuery(command);
        }
    }
}
