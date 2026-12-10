using Microsoft.Data.Sqlite;
using System;
using System.IO;
using System.Text;
using System.Threading;
using SystemModule.Packet;

namespace LoginSvr
{
    internal static class LoginDatabasePendingSaveDrainValidationScenarios
    {
        public static int Validate(Action<string> log)
        {
            log ??= _ => { };
            var accountDb = AccountDB.Instance;
            var oldJournalDirectoryOverride = PendingAccountSaveJournal.DirectoryOverrideForValidation;
            var validationJournalDirectory = Path.Combine(
                Path.GetTempPath(),
                "LyoMir2_LoginSvr_PendingAccountSaveJournal_" + Guid.NewGuid().ToString("N"));
            PendingAccountSaveJournal.DirectoryOverrideForValidation = validationJournalDirectory;

            try
            {
                log("[DBSaveDrain] 开始验证 LoginSvr pending 账号保存 drain。");
                accountDb.ResetAccountSaveLifecycleForValidation();
                ValidatePendingAccountSave(accountDb);

                accountDb.ResetAccountSaveLifecycleForValidation();
                ValidateRejectNewAccountSaveAfterStop(accountDb);

                accountDb.ResetAccountSaveLifecycleForValidation();
                ValidatePendingAccountSaveJournalRecovery(accountDb, log);

                accountDb.ResetAccountSaveLifecycleForValidation();
                ValidatePendingAccountJournalBlocksFalseSuccessfulDrain(accountDb, log);

                log("[DBSaveDrain] 通过: LoginSvr 账号保存 pending 计数、停服后拒绝新写入、账号保存 journal 幂等恢复和未确认 journal 阻止 drain 误报成功均已验证。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[DBSaveDrain] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                PendingAccountSaveJournal.DirectoryOverrideForValidation = oldJournalDirectoryOverride;
                DeleteDirectoryWithRetry(validationJournalDirectory, log);
                accountDb.ResetAccountSaveLifecycleForValidation();
            }
        }

        private static void ValidatePendingAccountSave(AccountDB accountDb)
        {
            Require(accountDb.TryBeginAccountSaveForValidation("validation-account-save", out var saveOperationId), "账号保存 pending 登记失败。");
            Require(accountDb.PendingAccountSaveCountForValidation == 1, "账号保存 pending 计数不正确。");

            var drained = accountDb.StopAndWaitForPendingAccountSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None);
            Require(!drained, "存在未完成账号保存时，停服 drain 应明确失败。");

            accountDb.EndAccountSaveForValidation(saveOperationId);
        }

        private static void ValidateRejectNewAccountSaveAfterStop(AccountDB accountDb)
        {
            Require(accountDb.StopAndWaitForPendingAccountSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "空账号保存队列停服 drain 应成功。");
            Require(!accountDb.TryBeginAccountSaveForValidation("validation-rejected-account-save", out _), "停服后不应允许新的账号保存 pending。");
            Require(accountDb.PendingAccountSaveCountForValidation == 0, "停服后被拒绝的账号保存不应进入 pending 队列。");
            Require(accountDb.FailedAccountSaveCountForValidation == 1, "停服后被拒绝的账号保存应记录明确失败。");
        }

        private static void ValidatePendingAccountSaveJournalRecovery(AccountDB accountDb, Action<string> log)
        {
            PendingAccountSaveJournal.ClearForValidation();
            var tempRoot = Path.Combine(Path.GetTempPath(), "LyoMir2_LoginSvr_AccountJournal_" + Guid.NewGuid().ToString("N"));
            var sqlitePath = Path.Combine(tempRoot, "LoginJournal.db");
            var configPath = Path.Combine(tempRoot, "Logsrv.conf");
            Directory.CreateDirectory(tempRoot);

            try
            {
                CreateAccountSchema(sqlitePath);
                File.WriteAllText(
                    configPath,
                    "[DataBase]\r\nDbType=Sqlite\r\nSqliteConnctionString=Data Source=" + sqlitePath + ";Cache=Shared;Mode=ReadWriteCreate;\r\n",
                    Encoding.UTF8);
                ConfigManager.ResetInstanceForValidation(configPath);
                ConfigManager.Instance.LoadConfig();

                var addRecord = CreateAccountRecord("codex_journal_account", "first_password", "first_phone");
                Require(PendingAccountSaveJournal.TryPersist(addRecord, 1, log) != null, "账号新增 journal 应写入成功。");
                Require(PendingAccountSaveJournal.PendingFileCountForValidation() == 1, "账号新增 journal 文件数量不正确。");
                Require(accountDb.RecoverPendingAccountSaveJournalForValidation() == 1, "账号新增 journal 应恢复 1 条记录。");
                Require(PendingAccountSaveJournal.PendingFileCountForValidation() == 0, "账号新增 journal 恢复后应删除。");
                Require(ReadAccountCount(sqlitePath, "codex_journal_account") == 1, "账号新增 journal 恢复后应只写入 1 条账号。");
                Require(ReadAccountPassword(sqlitePath, "codex_journal_account") == "first_password", "账号新增 journal 恢复密码不正确。");

                Require(PendingAccountSaveJournal.TryPersist(addRecord, 1, log) != null, "重复账号新增 journal 应写入成功。");
                Require(accountDb.RecoverPendingAccountSaveJournalForValidation() == 1, "重复账号新增 journal 应可幂等重放。");
                Require(ReadAccountCount(sqlitePath, "codex_journal_account") == 1, "重复账号新增 journal 不应制造重复账号。");

                var updateRecord = CreateAccountRecord("codex_journal_account", "updated_password", "updated_phone");
                updateRecord.nErrorCount = 7;
                updateRecord.dwActionTick = 9;
                Require(PendingAccountSaveJournal.TryPersist(updateRecord, 0, log) != null, "账号修改 journal 应写入成功。");
                Require(accountDb.RecoverPendingAccountSaveJournalForValidation() == 1, "账号修改 journal 应恢复 1 条记录。");
                Require(ReadAccountPassword(sqlitePath, "codex_journal_account") == "updated_password", "账号修改 journal 恢复密码不正确。");
                Require(ReadAccountPhone(sqlitePath, "codex_journal_account") == "updated_phone", "账号修改 journal 恢复电话不正确。");

                Require(PendingAccountSaveJournal.TryPersist(updateRecord, 2, log) != null, "账号删除 journal 应写入成功。");
                Require(accountDb.RecoverPendingAccountSaveJournalForValidation() == 1, "账号删除 journal 应恢复 1 条记录。");
                Require(ReadAccountDeleted(sqlitePath, "codex_journal_account"), "账号删除 journal 恢复后应标记删除。");
            }
            finally
            {
                PendingAccountSaveJournal.ClearForValidation();
                DeleteDirectoryWithRetry(tempRoot, log);
            }
        }

        private static void ValidatePendingAccountJournalBlocksFalseSuccessfulDrain(AccountDB accountDb, Action<string> log)
        {
            PendingAccountSaveJournal.ClearForValidation();

            try
            {
                var record = CreateAccountRecord("codex_pending_journal_account", "pending_password", "pending_phone");
                Require(PendingAccountSaveJournal.TryPersist(record, 1, log) != null, "验证用账号保存 journal 应写入成功。");
                Require(PendingAccountSaveJournal.PendingFileCountForValidation() == 1, "验证用账号保存 journal 文件数量不正确。");
                Require(!accountDb.StopAndWaitForPendingAccountSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "存在未确认账号保存 journal 时 drain 不应报成功。");

                PendingAccountSaveJournal.ClearForValidation();
                accountDb.ResetAccountSaveLifecycleForValidation();
                Require(accountDb.StopAndWaitForPendingAccountSaves(TimeSpan.FromMilliseconds(20), CancellationToken.None), "无 pending 和无账号 journal 时 drain 应成功。");
            }
            finally
            {
                PendingAccountSaveJournal.ClearForValidation();
            }
        }

        private static TAccountDBRecord CreateAccountRecord(string account, string password, string phone)
        {
            return new TAccountDBRecord
            {
                Header = new TRecordHeader
                {
                    sAccount = account,
                    CreateDate = DateTime.Now,
                    UpdateDate = DateTime.Now
                },
                nErrorCount = 0,
                dwActionTick = 0,
                UserEntry = new TUserEntry
                {
                    sAccount = account,
                    sPassword = password,
                    sUserName = "测试用户",
                    sSSNo = "110101199901010000",
                    sPhone = phone,
                    sQuiz = "问题一",
                    sAnswer = "答案一",
                    sEMail = account + "@example.local"
                },
                UserEntryAdd = new TUserEntryAdd
                {
                    sQuiz2 = "问题二",
                    sAnswer2 = "答案二",
                    sBirthDay = "1999-01-01",
                    sMobilePhone = phone,
                    sMemo = string.Empty,
                    sMemo2 = string.Empty
                }
            };
        }

        private static void CreateAccountSchema(string sqlitePath)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            LoginAccountSchemaInitializer.EnsureSchema(connection);
        }

        private static int ReadAccountCount(string sqlitePath, string account)
        {
            return Convert.ToInt32(ReadAccountScalar(sqlitePath, account, "COUNT(*)"));
        }

        private static string ReadAccountPassword(string sqlitePath, string account)
        {
            return Convert.ToString(ReadAccountScalar(sqlitePath, account, "FLD_PASSWORD"));
        }

        private static string ReadAccountPhone(string sqlitePath, string account)
        {
            return Convert.ToString(ReadAccountScalar(sqlitePath, account, "FLD_PHONE"));
        }

        private static bool ReadAccountDeleted(string sqlitePath, string account)
        {
            return Convert.ToInt32(ReadAccountScalar(sqlitePath, account, "FLD_DELETED")) != 0;
        }

        private static object ReadAccountScalar(string sqlitePath, string account, string expression)
        {
            using var connection = new SqliteConnection("Data Source=" + sqlitePath);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT " + expression + " FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@account)";
            LoginDatabaseCommandUtil.AddParameter(command, "@account", account);
            return LoginDatabaseCommandUtil.ExecuteScalar(command);
        }

        private static void DeleteDirectoryWithRetry(string directory, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return;
            }

            try
            {
                SqliteConnection.ClearAllPools();
            }
            catch
            {
                // Best-effort cleanup only; preserve the retry loop below.
            }

            Exception lastException = null;
            for (var i = 0; i < 5; i++)
            {
                try
                {
                    Directory.Delete(directory, recursive: true);
                    return;
                }
                catch (Exception ex)
                {
                    lastException = ex;
                    Thread.Sleep(50);
                }
            }

            log?.Invoke("[DBSaveDrain] 清理临时目录失败: " + directory + " Error=" + lastException?.Message);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
