using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SystemModule.Common;

namespace LoginSvr
{
    internal static class PendingAccountSaveJournal
    {
        private const string FileExtension = ".account-save.json";
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            IncludeFields = true
        };

        internal static string DirectoryOverrideForValidation { get; set; }

        internal static PendingAccountSaveJournalRecord TryPersist(TAccountDBRecord accountRecord, byte operationFlag, Action<string> log)
        {
            if (accountRecord?.UserEntry == null || string.IsNullOrWhiteSpace(accountRecord.UserEntry.sAccount))
            {
                return null;
            }

            try
            {
                var directory = ResolveDirectory();
                Directory.CreateDirectory(directory);
                var journalId = Guid.NewGuid().ToString("N");
                var account = accountRecord.UserEntry.sAccount.Trim();
                var filePath = Path.Combine(
                    directory,
                    DateTime.UtcNow.Ticks.ToString("D19") + "_" + SanitizeFileName(account) + "_" + journalId + FileExtension);
                var record = new PendingAccountSaveJournalRecord
                {
                    JournalId = journalId,
                    JournalFilePath = filePath,
                    Account = account,
                    OperationFlag = operationFlag,
                    CreatedUtc = DateTime.UtcNow,
                    AccountRecord = accountRecord
                };
                DurableJournalWriteResult writeResult = DurableJournalFile.WriteAtomically(
                    filePath,
                    JsonSerializer.Serialize(record, JsonOptions),
                    Utf8NoBom,
                    JournalDurability.CriticalTransaction);
                log?.Invoke($"[JOURNAL-DURABILITY] kind=Account durability={writeResult.Durability} bytes={writeResult.Bytes} flushMs={writeResult.FlushMilliseconds} totalMs={writeResult.TotalMilliseconds} id={journalId}");
                return record;
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 写入账号保存 journal 失败: " + Describe(accountRecord, operationFlag) + " Error=" + ex.Message);
                return null;
            }
        }

        internal static IReadOnlyList<PendingAccountSaveJournalRecord> LoadAll(Action<string> log)
        {
            var directory = ResolveDirectory();
            if (!Directory.Exists(directory))
            {
                return Array.Empty<PendingAccountSaveJournalRecord>();
            }

            var result = new List<PendingAccountSaveJournalRecord>();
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
                .ThenBy(record => record.JournalFilePath, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        internal static void Delete(PendingAccountSaveJournalRecord record, Action<string> log)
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
                log?.Invoke("[DBSave] 删除账号保存 journal 失败: " + record.JournalFilePath + " Error=" + ex.Message);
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

        private static PendingAccountSaveJournalRecord TryLoad(string filePath, Action<string> log)
        {
            try
            {
                var record = JsonSerializer.Deserialize<PendingAccountSaveJournalRecord>(
                    File.ReadAllText(filePath, Encoding.UTF8),
                    JsonOptions);
                if (record?.AccountRecord?.UserEntry == null ||
                    string.IsNullOrWhiteSpace(record.AccountRecord.UserEntry.sAccount))
                {
                    log?.Invoke("[DBSave] 账号保存 journal 内容为空或无效: " + filePath);
                    return null;
                }

                record.JournalFilePath = filePath;
                record.Account = string.IsNullOrWhiteSpace(record.Account)
                    ? record.AccountRecord.UserEntry.sAccount.Trim()
                    : record.Account.Trim();
                return record;
            }
            catch (Exception ex)
            {
                log?.Invoke("[DBSave] 读取账号保存 journal 失败: " + filePath + " Error=" + ex.Message);
                return null;
            }
        }

        private static string ResolveDirectory()
        {
            if (!string.IsNullOrWhiteSpace(DirectoryOverrideForValidation))
            {
                return Path.GetFullPath(DirectoryOverrideForValidation);
            }

            return Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "PendingAccountSaveJournal"));
        }

        private static string SanitizeFileName(string value)
        {
            var invalidChars = Path.GetInvalidFileNameChars();
            var sanitized = new string((value ?? string.Empty)
                .Select(ch => invalidChars.Contains(ch) ? '_' : ch)
                .ToArray());
            if (string.IsNullOrWhiteSpace(sanitized))
            {
                return "account";
            }

            return sanitized.Length <= 48 ? sanitized : sanitized.Substring(0, 48);
        }

        private static string Describe(TAccountDBRecord accountRecord, byte operationFlag)
        {
            var account = accountRecord?.UserEntry?.sAccount ?? string.Empty;
            return "AccountSave:flag=" + operationFlag + ", account=" + account;
        }
    }

    internal sealed class PendingAccountSaveJournalRecord
    {
        public string JournalId { get; set; }

        [JsonIgnore]
        public string JournalFilePath { get; set; }

        public string Account { get; set; }

        public byte OperationFlag { get; set; }

        public DateTime CreatedUtc { get; set; }

        public TAccountDBRecord AccountRecord { get; set; }
    }
}
