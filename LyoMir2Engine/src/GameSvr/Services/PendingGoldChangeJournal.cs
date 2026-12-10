using System.Text;
using System.Text.Json;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class PendingGoldChangeJournal
    {
        private const string FileExtension = ".gold-change.json";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        internal static string DirectoryOverrideForValidation { get; set; }

        internal static bool TryPersist(TGoldChangeInfo goldChangeInfo, Action<string> log)
        {
            if (goldChangeInfo == null ||
                string.IsNullOrWhiteSpace(goldChangeInfo.sGetGoldUser) ||
                goldChangeInfo.nGold == 0)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(goldChangeInfo.JournalFilePath) && File.Exists(goldChangeInfo.JournalFilePath))
            {
                return true;
            }

            try
            {
                var directory = ResolveDirectory();
                Directory.CreateDirectory(directory);
                goldChangeInfo.JournalId = string.IsNullOrWhiteSpace(goldChangeInfo.JournalId)
                    ? Guid.NewGuid().ToString("N")
                    : goldChangeInfo.JournalId;
                goldChangeInfo.JournalFilePath = Path.Combine(directory, goldChangeInfo.JournalId + FileExtension);

                var entry = new PendingGoldChangeJournalEntry
                {
                    JournalId = goldChangeInfo.JournalId,
                    GameMasterName = goldChangeInfo.sGameMasterName ?? string.Empty,
                    TargetCharacterName = goldChangeInfo.sGetGoldUser ?? string.Empty,
                    GoldDelta = goldChangeInfo.nGold,
                    CreatedUtc = DateTime.UtcNow
                };
                DurableJournalWriteResult writeResult = DurableJournalFile.WriteAtomically(
                    goldChangeInfo.JournalFilePath,
                    JsonSerializer.Serialize(entry, JsonOptions),
                    Utf8NoBom,
                    JournalDurability.CriticalTransaction);
                log?.Invoke($"[JOURNAL-DURABILITY] kind=GoldChange durability={writeResult.Durability} bytes={writeResult.Bytes} flushMs={writeResult.FlushMilliseconds} totalMs={writeResult.TotalMilliseconds} id={goldChangeInfo.JournalId}");
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 写入非幂等金币变更 journal 失败: " + Describe(goldChangeInfo) + " Error=" + ex.Message);
                return false;
            }
        }

        internal static IReadOnlyList<TGoldChangeInfo> LoadAll(Action<string> log)
        {
            var directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<TGoldChangeInfo>();
            }

            var result = new List<TGoldChangeInfo>();
            foreach (var filePath in Directory.EnumerateFiles(directory, "*" + FileExtension, SearchOption.TopDirectoryOnly))
            {
                var goldChangeInfo = TryLoad(filePath, log);
                if (goldChangeInfo != null)
                {
                    result.Add(goldChangeInfo);
                }
            }

            return result;
        }

        internal static void Delete(TGoldChangeInfo goldChangeInfo, Action<string> log)
        {
            if (goldChangeInfo == null || string.IsNullOrWhiteSpace(goldChangeInfo.JournalFilePath))
            {
                return;
            }

            try
            {
                if (File.Exists(goldChangeInfo.JournalFilePath))
                {
                    File.Delete(goldChangeInfo.JournalFilePath);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 删除非幂等金币变更 journal 失败: " + Describe(goldChangeInfo) + " Error=" + ex.Message);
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

        private static TGoldChangeInfo TryLoad(string filePath, Action<string> log)
        {
            try
            {
                var entry = JsonSerializer.Deserialize<PendingGoldChangeJournalEntry>(
                    File.ReadAllText(filePath, Encoding.UTF8),
                    JsonOptions);
                if (entry == null || string.IsNullOrWhiteSpace(entry.TargetCharacterName) || entry.GoldDelta == 0)
                {
                    log?.Invoke("[DBSave] 非幂等金币变更 journal 内容为空或无效: " + filePath);
                    return null;
                }

                return new TGoldChangeInfo
                {
                    sGameMasterName = entry.GameMasterName ?? string.Empty,
                    sGetGoldUser = entry.TargetCharacterName ?? string.Empty,
                    nGold = entry.GoldDelta,
                    JournalId = entry.JournalId,
                    JournalFilePath = filePath
                };
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 读取非幂等金币变更 journal 失败: " + filePath + " Error=" + ex.Message);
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
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "PendingGoldChangeJournal"));
        }

        private static string Describe(TGoldChangeInfo goldChangeInfo)
        {
            if (goldChangeInfo == null)
            {
                return "<null>";
            }

            return "GoldChange:user=" + (goldChangeInfo.sGetGoldUser ?? string.Empty)
                + ", gm=" + (goldChangeInfo.sGameMasterName ?? string.Empty)
                + ", gold=" + goldChangeInfo.nGold;
        }

        private sealed class PendingGoldChangeJournalEntry
        {
            public string JournalId { get; set; }

            public string GameMasterName { get; set; }

            public string TargetCharacterName { get; set; }

            public int GoldDelta { get; set; }

            public DateTime CreatedUtc { get; set; }
        }
    }
}
