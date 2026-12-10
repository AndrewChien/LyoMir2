using System.Text;
using System.Text.Json;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class PendingSaveJournal
    {
        private const string FileExtension = ".save.json";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        internal static string DirectoryOverrideForValidation { get; set; }

        internal static bool TryPersist(TSaveRcd saveRecord, Action<string> log)
        {
            if (saveRecord == null || saveRecord.HumanRcd == null)
            {
                return false;
            }

            if (!string.IsNullOrWhiteSpace(saveRecord.JournalFilePath) && File.Exists(saveRecord.JournalFilePath))
            {
                return true;
            }

            try
            {
                var payload = ProtoBufDecoder.Serialize(saveRecord.HumanRcd);
                if (payload == null || payload.Length == 0)
                {
                    log?.Invoke("[DBSave] 角色保存 journal 序列化失败: " + Describe(saveRecord));
                    return false;
                }

                var directory = ResolveDirectory();
                Directory.CreateDirectory(directory);
                saveRecord.JournalId = string.IsNullOrWhiteSpace(saveRecord.JournalId)
                    ? Guid.NewGuid().ToString("N")
                    : saveRecord.JournalId;
                saveRecord.JournalFilePath = Path.Combine(directory, saveRecord.JournalId + FileExtension);

                var entry = new PendingSaveJournalEntry
                {
                    JournalId = saveRecord.JournalId,
                    Account = saveRecord.sAccount ?? string.Empty,
                    CharacterName = saveRecord.sChrName ?? string.Empty,
                    SessionId = saveRecord.nSessionID,
                    CreatedUtc = DateTime.UtcNow,
                    HumanDataBase64 = Convert.ToBase64String(payload)
                };
                DurableJournalFile.WriteAtomically(
                    saveRecord.JournalFilePath,
                    JsonSerializer.Serialize(entry, JsonOptions),
                    Utf8NoBom,
                    JournalDurability.BufferedSnapshot);
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 写入角色保存 journal 失败: " + Describe(saveRecord) + " Error=" + ex.Message);
                return false;
            }
        }

        internal static IReadOnlyList<TSaveRcd> LoadAll(Action<string> log)
        {
            var directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<TSaveRcd>();
            }

            var result = new List<TSaveRcd>();
            foreach (var filePath in Directory.EnumerateFiles(directory, "*" + FileExtension, SearchOption.TopDirectoryOnly))
            {
                var saveRecord = TryLoad(filePath, log);
                if (saveRecord != null)
                {
                    result.Add(saveRecord);
                }
            }

            return result;
        }

        internal static void Delete(TSaveRcd saveRecord, Action<string> log)
        {
            if (saveRecord == null || string.IsNullOrWhiteSpace(saveRecord.JournalFilePath))
            {
                return;
            }

            try
            {
                if (File.Exists(saveRecord.JournalFilePath))
                {
                    File.Delete(saveRecord.JournalFilePath);
                }
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 删除角色保存 journal 失败: " + Describe(saveRecord) + " Error=" + ex.Message);
            }
        }

        internal static bool TryRewrite(TSaveRcd saveRecord, Action<string> log)
        {
            if (saveRecord == null || saveRecord.HumanRcd == null || string.IsNullOrWhiteSpace(saveRecord.JournalFilePath))
            {
                return true;
            }

            try
            {
                var payload = ProtoBufDecoder.Serialize(saveRecord.HumanRcd);
                if (payload == null || payload.Length == 0)
                {
                    log?.Invoke("[DBSave] rewrite role save journal serialization failed: " + Describe(saveRecord));
                    return false;
                }

                var entry = new PendingSaveJournalEntry
                {
                    JournalId = saveRecord.JournalId ?? Path.GetFileNameWithoutExtension(Path.GetFileNameWithoutExtension(saveRecord.JournalFilePath)),
                    Account = saveRecord.sAccount ?? string.Empty,
                    CharacterName = saveRecord.sChrName ?? string.Empty,
                    SessionId = saveRecord.nSessionID,
                    CreatedUtc = DateTime.UtcNow,
                    HumanDataBase64 = Convert.ToBase64String(payload)
                };
                DurableJournalFile.WriteAtomically(
                    saveRecord.JournalFilePath,
                    JsonSerializer.Serialize(entry, JsonOptions),
                    Utf8NoBom,
                    JournalDurability.BufferedSnapshot);
                return true;
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] rewrite role save journal failed: " + Describe(saveRecord) + " Error=" + ex.Message);
                return false;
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

        private static TSaveRcd TryLoad(string filePath, Action<string> log)
        {
            try
            {
                var entry = JsonSerializer.Deserialize<PendingSaveJournalEntry>(
                    File.ReadAllText(filePath, Encoding.UTF8),
                    JsonOptions);
                if (entry == null || string.IsNullOrWhiteSpace(entry.HumanDataBase64))
                {
                    log?.Invoke("[DBSave] 角色保存 journal 内容为空: " + filePath);
                    return null;
                }

                var humanData = ProtoBufDecoder.DeSerialize<THumDataInfo>(Convert.FromBase64String(entry.HumanDataBase64));
                if (humanData == null)
                {
                    log?.Invoke("[DBSave] 角色保存 journal 反序列化失败: " + filePath);
                    return null;
                }

                return new TSaveRcd
                {
                    sAccount = entry.Account ?? humanData.Data?.sAccount ?? string.Empty,
                    sChrName = entry.CharacterName ?? humanData.Data?.sCharName ?? string.Empty,
                    nSessionID = entry.SessionId,
                    HumanRcd = humanData,
                    JournalId = entry.JournalId,
                    JournalFilePath = filePath
                };
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 读取角色保存 journal 失败: " + filePath + " Error=" + ex.Message);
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
            return Path.GetFullPath(Path.Combine(configRoot, envirDir, "PendingSaveJournal"));
        }

        private static string Describe(TSaveRcd saveRecord)
        {
            if (saveRecord == null)
            {
                return "<null>";
            }

            return (saveRecord.sChrName ?? string.Empty) + "(account=" + (saveRecord.sAccount ?? string.Empty) + ")";
        }

        private sealed class PendingSaveJournalEntry
        {
            public string JournalId { get; set; }

            public string Account { get; set; }

            public string CharacterName { get; set; }

            public int SessionId { get; set; }

            public DateTime CreatedUtc { get; set; }

            public string HumanDataBase64 { get; set; }
        }
    }
}
