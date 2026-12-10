using System.Text;
using System.Text.Json;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class PendingSellOffSnapshotJournal
    {
        private const string FileExtension = ".selloff-snapshot.json";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            IncludeFields = true,
            WriteIndented = true
        };

        internal static string DirectoryOverrideForValidation { get; set; }

        internal static PendingSellOffSnapshotRecord TryPersist(IReadOnlyList<TDealOffInfo> snapshot, Action<string> log)
        {
            if (snapshot == null)
            {
                snapshot = Array.Empty<TDealOffInfo>();
            }

            try
            {
                var directory = ResolveDirectory();
                Directory.CreateDirectory(directory);
                var journalId = Guid.NewGuid().ToString("N");
                var filePath = Path.Combine(directory, journalId + FileExtension);
                var createdUtc = DateTime.UtcNow;
                var entry = new PendingSellOffSnapshotJournalEntry
                {
                    JournalId = journalId,
                    CreatedUtc = createdUtc,
                    Snapshot = snapshot
                        .Where(dealOffInfo => dealOffInfo != null)
                        .Select(CloneDealOffInfo)
                        .ToList()
                };
                DurableJournalWriteResult writeResult = DurableJournalFile.WriteAtomically(
                    filePath,
                    JsonSerializer.Serialize(entry, JsonOptions),
                    Utf8NoBom,
                    JournalDurability.CriticalTransaction);
                log?.Invoke($"[JOURNAL-DURABILITY] kind=SellOffSnapshot durability={writeResult.Durability} bytes={writeResult.Bytes} flushMs={writeResult.FlushMilliseconds} totalMs={writeResult.TotalMilliseconds} id={journalId}");

                return new PendingSellOffSnapshotRecord
                {
                    JournalId = journalId,
                    JournalFilePath = filePath,
                    CreatedUtc = createdUtc,
                    Snapshot = entry.Snapshot
                };
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 写入寄售快照 journal 失败: count=" + snapshot.Count + " Error=" + ex.Message);
                return null;
            }
        }

        internal static IReadOnlyList<PendingSellOffSnapshotRecord> LoadAll(Action<string> log)
        {
            var directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<PendingSellOffSnapshotRecord>();
            }

            var result = new List<PendingSellOffSnapshotRecord>();
            foreach (var filePath in Directory.EnumerateFiles(directory, "*" + FileExtension, SearchOption.TopDirectoryOnly))
            {
                var record = TryLoad(filePath, log);
                if (record != null)
                {
                    result.Add(record);
                }
            }

            return result
                .OrderBy(record => record.CreatedUtc)
                .ThenBy(record => record.JournalId, StringComparer.Ordinal)
                .ToArray();
        }

        internal static void Delete(PendingSellOffSnapshotRecord record, Action<string> log)
        {
            if (record == null || string.IsNullOrWhiteSpace(record.JournalFilePath))
            {
                return;
            }

            try
            {
                if (File.Exists(record.JournalFilePath))
                {
                    File.Delete(record.JournalFilePath);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 删除寄售快照 journal 失败: " + Describe(record) + " Error=" + ex.Message);
            }
        }

        internal static void DeleteCreatedAtOrBefore(DateTime cutoffUtc, Action<string> log)
        {
            foreach (var record in LoadAll(log))
            {
                if (record.CreatedUtc <= cutoffUtc)
                {
                    Delete(record, log);
                }
            }
        }

        internal static int PendingFileCount()
        {
            var directory = ResolveDirectory();
            return Directory.Exists(directory)
                ? Directory.EnumerateFiles(directory, "*" + FileExtension, SearchOption.TopDirectoryOnly).Count()
                : 0;
        }

        internal static int PendingFileCountForValidation()
        {
            return PendingFileCount();
        }

        internal static void ClearForValidation()
        {
            var directory = ResolveDirectory();
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        private static PendingSellOffSnapshotRecord TryLoad(string filePath, Action<string> log)
        {
            try
            {
                var entry = JsonSerializer.Deserialize<PendingSellOffSnapshotJournalEntry>(
                    File.ReadAllText(filePath, Encoding.UTF8),
                    JsonOptions);
                if (entry == null || entry.Snapshot == null)
                {
                    log?.Invoke("[DBSave] 寄售快照 journal 内容为空: " + filePath);
                    return null;
                }

                return new PendingSellOffSnapshotRecord
                {
                    JournalId = entry.JournalId,
                    JournalFilePath = filePath,
                    CreatedUtc = entry.CreatedUtc,
                    Snapshot = entry.Snapshot
                        .Where(dealOffInfo => dealOffInfo != null)
                        .Select(CloneDealOffInfo)
                        .ToList()
                };
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 读取寄售快照 journal 失败: " + filePath + " Error=" + ex.Message);
                return null;
            }
        }

        private static string ResolveDirectory()
        {
            if (!string.IsNullOrWhiteSpace(DirectoryOverrideForValidation))
            {
                return Path.GetFullPath(DirectoryOverrideForValidation);
            }

            var configRoot = string.IsNullOrWhiteSpace(M2Share.sConfigPath)
                ? AppContext.BaseDirectory
                : M2Share.sConfigPath;
            var envirDir = string.IsNullOrWhiteSpace(M2Share.g_Config?.sEnvirDir)
                ? "Envir"
                : M2Share.g_Config.sEnvirDir;
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "PendingSellOffSnapshotJournal"));
        }

        private static TDealOffInfo CloneDealOffInfo(TDealOffInfo source)
        {
            return new TDealOffInfo
            {
                ListingId = source.ListingId,
                Revision = source.Revision,
                sDealCharName = source.sDealCharName,
                sBuyCharName = source.sBuyCharName,
                dSellDateTime = source.dSellDateTime,
                nSellGold = source.nSellGold,
                nMoneyType = source.nMoneyType,
                UseItems = CloneUserItems(source.UseItems),
                N = source.N,
                sReservationId = source.sReservationId,
                sReservedBuyerName = source.sReservedBuyerName,
                nReservedPreviousState = source.nReservedPreviousState,
                nReservedSellGold = source.nReservedSellGold,
                sReservedBuyCharName = source.sReservedBuyCharName
            };
        }

        private static TUserItem[] CloneUserItems(TUserItem[] source)
        {
            if (source == null)
            {
                return null;
            }

            var clone = new TUserItem[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                clone[i] = source[i] == null ? null : new TUserItem(source[i])
                {
                    btValue = source[i].btValue == null ? null : (byte[])source[i].btValue.Clone()
                };
            }

            return clone;
        }

        private static string Describe(PendingSellOffSnapshotRecord record)
        {
            if (record == null)
            {
                return "<null>";
            }

            return "SellOffSnapshot:id=" + (record.JournalId ?? string.Empty)
                + ", count=" + (record.Snapshot?.Count ?? 0);
        }

        private sealed class PendingSellOffSnapshotJournalEntry
        {
            public string JournalId { get; set; }

            public DateTime CreatedUtc { get; set; }

            public List<TDealOffInfo> Snapshot { get; set; }
        }
    }

    internal sealed class PendingSellOffSnapshotRecord
    {
        public string JournalId { get; set; }

        public string JournalFilePath { get; set; }

        public DateTime CreatedUtc { get; set; }

        public IReadOnlyList<TDealOffInfo> Snapshot { get; set; }
    }
}
