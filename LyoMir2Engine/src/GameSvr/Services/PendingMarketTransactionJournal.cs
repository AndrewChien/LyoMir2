using System.Text;
using System.Text.Json;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class PendingMarketTransactionJournal
    {
        private const string FileExtension = ".market-asset-tx.json";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

        internal static string DirectoryOverrideForValidation { get; set; }

        internal static MarketPersistenceTransaction TryCreateIntent(
            string operation,
            long listingId,
            IReadOnlyList<string> participants,
            Action<string> log)
        {
            try
            {
                string directory = ResolveDirectory();
                Directory.CreateDirectory(directory);
                string transactionId = Guid.NewGuid().ToString("N");
                string filePath = Path.Combine(directory, transactionId + FileExtension);
                var entry = new JournalEntry
                {
                    Version = 1,
                    TransactionId = transactionId,
                    Phase = "Intent",
                    Operation = operation ?? string.Empty,
                    ListingId = listingId,
                    Participants = participants?.Where(value => !string.IsNullOrWhiteSpace(value)).ToArray()
                        ?? Array.Empty<string>(),
                    CreatedUtc = DateTime.UtcNow
                };
                Write(filePath, entry, log);
                return new MarketPersistenceTransaction
                {
                    TransactionId = transactionId,
                    Operation = entry.Operation,
                    CreatedUtc = entry.CreatedUtc,
                    JournalFilePath = filePath,
                    State = MarketPersistenceTransactionState.Intent
                };
            }
            catch (Exception ex)
            {
                log?.Invoke("[MARKET-TX] Intent journal 写入失败: " + ex.Message);
                return null;
            }
        }

        internal static bool TryPrepare(
            MarketPersistenceTransaction transaction,
            MarketAssetTransactionPacket packet,
            Action<string> log)
        {
            ArgumentNullException.ThrowIfNull(transaction);
            ArgumentNullException.ThrowIfNull(packet);
            MarketAssetTransactionHash.Stamp(packet);
            transaction.Packet = packet;
            transaction.State = MarketPersistenceTransactionState.PendingPreparedJournal;
            return TryPersistPrepared(transaction, log);
        }

        internal static bool TryPersistPrepared(
            MarketPersistenceTransaction transaction,
            Action<string> log)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(transaction?.Packet);
                byte[] payload = ProtoBufDecoder.Serialize(transaction.Packet);
                var entry = new JournalEntry
                {
                    Version = 1,
                    TransactionId = transaction.TransactionId,
                    Phase = "Prepared",
                    Operation = transaction.Operation,
                    CreatedUtc = transaction.CreatedUtc,
                    PayloadBase64 = Convert.ToBase64String(payload)
                };
                Write(transaction.JournalFilePath, entry, log);
                transaction.State = MarketPersistenceTransactionState.Prepared;
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[MARKET-TX] Prepared journal 写入失败: id=" + transaction.TransactionId + " Error=" + ex.Message);
                return false;
            }
        }

        internal static IReadOnlyList<MarketPersistenceTransaction> LoadPrepared(Action<string> log)
        {
            string directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<MarketPersistenceTransaction>();
            }

            var result = new List<MarketPersistenceTransaction>();
            foreach (string filePath in Directory.EnumerateFiles(directory, "*" + FileExtension))
            {
                try
                {
                    JournalEntry entry = JsonSerializer.Deserialize<JournalEntry>(File.ReadAllText(filePath, Encoding.UTF8), JsonOptions);
                    if (entry == null || !string.Equals(entry.Phase, "Prepared", StringComparison.Ordinal))
                    {
                        log?.Invoke("[MARKET-TX] 丢弃未进入资产提交阶段的 Intent: " + filePath);
                        File.Delete(filePath);
                        continue;
                    }

                    byte[] payload = Convert.FromBase64String(entry.PayloadBase64 ?? string.Empty);
                    MarketAssetTransactionPacket packet = ProtoBufDecoder.DeSerialize<MarketAssetTransactionPacket>(payload);
                    if (packet == null || !string.Equals(packet.TransactionId, entry.TransactionId, StringComparison.Ordinal))
                    {
                        throw new InvalidDataException("Prepared journal 事务 ID 与载荷不一致。");
                    }

                    result.Add(new MarketPersistenceTransaction
                    {
                        TransactionId = entry.TransactionId,
                        Operation = entry.Operation,
                        CreatedUtc = entry.CreatedUtc,
                        JournalFilePath = filePath,
                        Packet = packet,
                        State = MarketPersistenceTransactionState.Prepared
                    });
                }
                catch (Exception ex)
                {
                    log?.Invoke("[MARKET-TX] 读取 journal 失败，保留文件待人工处理: " + filePath + " Error=" + ex.Message);
                }
            }

            return result.OrderBy(item => item.CreatedUtc).ThenBy(item => item.TransactionId, StringComparer.Ordinal).ToArray();
        }

        internal static void Delete(MarketPersistenceTransaction transaction, Action<string> log)
        {
            if (transaction == null || string.IsNullOrWhiteSpace(transaction.JournalFilePath))
            {
                return;
            }

            try
            {
                File.Delete(transaction.JournalFilePath);
            }
            catch (Exception ex)
            {
                log?.Invoke("[MARKET-TX] 删除已确认 journal 失败: id=" + transaction.TransactionId + " Error=" + ex.Message);
            }
        }

        internal static void DeleteIntent(MarketPersistenceTransaction transaction, Action<string> log)
        {
            if (transaction?.State == MarketPersistenceTransactionState.Intent)
            {
                Delete(transaction, log);
            }
        }

        internal static int PendingFileCount()
        {
            string directory = ResolveDirectory();
            return Directory.Exists(directory)
                ? Directory.EnumerateFiles(directory, "*" + FileExtension).Count()
                : 0;
        }

        internal static int PendingFileCountForValidation()
        {
            return PendingFileCount();
        }

        internal static void ClearForValidation()
        {
            string directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return;
            }

            foreach (string filePath in Directory.EnumerateFiles(directory, "*" + FileExtension))
            {
                File.Delete(filePath);
            }
        }

        private static void Write(string filePath, JournalEntry entry, Action<string> log)
        {
            DurableJournalWriteResult result = DurableJournalFile.WriteAtomically(
                filePath,
                JsonSerializer.Serialize(entry, JsonOptions),
                Utf8NoBom,
                JournalDurability.CriticalTransaction);
            log?.Invoke("[JOURNAL-DURABILITY] kind=MarketAssetTransaction phase=" + entry.Phase
                + " durability=" + result.Durability
                + " bytes=" + result.Bytes
                + " flushMs=" + result.FlushMilliseconds
                + " totalMs=" + result.TotalMilliseconds
                + " id=" + entry.TransactionId);
        }

        private static string ResolveDirectory()
        {
            if (!string.IsNullOrWhiteSpace(DirectoryOverrideForValidation))
            {
                return Path.GetFullPath(DirectoryOverrideForValidation);
            }

            string configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath) ? AppContext.BaseDirectory : M2Share.sConfigPath;
            string envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir) ? "Envir" : M2Share.g_Config.sEnvirDir;
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "PendingMarketAssetTransactions"));
        }

        private sealed class JournalEntry
        {
            public int Version { get; set; }
            public string TransactionId { get; set; }
            public string Phase { get; set; }
            public string Operation { get; set; }
            public long ListingId { get; set; }
            public string[] Participants { get; set; }
            public DateTime CreatedUtc { get; set; }
            public string PayloadBase64 { get; set; }
        }
    }
}
