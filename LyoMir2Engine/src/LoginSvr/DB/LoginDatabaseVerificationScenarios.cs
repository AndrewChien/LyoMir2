using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;
using SystemModule.Packet;

namespace LoginSvr
{
    internal static class LoginDatabaseVerificationScenarios
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

        public static int ValidateAccountDataRoundtrip(
            DatabaseProviderKind provider,
            string mySqlConnectionString,
            string sqliteConnectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var temp = CreateTemporaryDatabase(provider, mySqlConnectionString, sqliteConnectionString, tempDirectory);
            var tempRoot = ResolveTempDirectory(tempDirectory);
            var configPath = Path.Combine(tempRoot, "LoginSvrAccountRoundtrip_" + Guid.NewGuid().ToString("N"), "Logsrv.conf");
            var journalDirectory = Path.Combine(Path.GetDirectoryName(configPath) ?? tempRoot, "PendingAccountSaveJournal");
            var previousJournalDirectory = PendingAccountSaveJournal.DirectoryOverrideForValidation;
            var accountDb = AccountDB.Instance;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(configPath) ?? tempRoot);
                WriteValidationConfig(configPath, provider, temp.ConnectionString, mySqlConnectionString);

                PendingAccountSaveJournal.DirectoryOverrideForValidation = journalDirectory;
                PendingAccountSaveJournal.ClearForValidation();
                accountDb.ResetAccountSaveLifecycleForValidation();

                log("[账号读写自检] 开始: " + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString));
                ConfigManager.ResetInstanceForValidation(configPath);
                ConfigManager.Instance.LoadConfig();
                accountDb.Initialization();

                RunAccountRoundtrip(provider, temp.ConnectionString, accountDb);
                Require(PendingAccountSaveJournal.PendingFileCountForValidation() == 0, "账号读写完成后不应残留 pending account save journal。");
                Require(accountDb.PendingAccountSaveCountForValidation == 0, "账号读写完成后不应残留 pending account save。");

                log("[账号读写自检] 通过: Provider="
                    + provider
                    + " 覆盖账号新增、索引查询、前缀搜索、字段读取、更新、删除标记、快速列表刷新和账号保存 journal 清理。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[账号读写自检] 失败: "
                    + DatabaseConfig.DescribeProvider(provider.ToString(), temp.ConnectionString)
                    + " Error="
                    + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                accountDb.ResetAccountSaveLifecycleForValidation();
                try
                {
                    PendingAccountSaveJournal.ClearForValidation();
                }
                catch
                {
                }

                PendingAccountSaveJournal.DirectoryOverrideForValidation = previousJournalDirectory;
                temp.Cleanup(log);
                TryDeleteDirectory(Path.GetDirectoryName(configPath), log);
            }
        }

        private static void RunAccountRoundtrip(
            DatabaseProviderKind provider,
            string connectionString,
            AccountDB accountDb)
        {
            var suffix = DateTime.Now.ToString("HHmmss", CultureInfo.InvariantCulture);
            var account = "codex_login_roundtrip_" + suffix;
            var prefix = account.Substring(0, "codex_login".Length);
            var created = CreateAccountRecord(account, "first_password", "账号读写甲", 0);

            Require(accountDb.Index(account) < 0, "空库不应存在验证账号。");
            Require(accountDb.Add(ref created), "新增账号失败。");

            var accountId = accountDb.Index(account);
            Require(accountId > 0, "新增后无法从 AccountDB.Index 找到账号。");
            AssertQuickFind(accountDb, prefix, account, accountId, "新增后");

            var loaded = new TAccountDBRecord();
            Require(accountDb.Get(accountId, ref loaded) == accountId, "读取新增账号失败。");
            AssertAccount(created, loaded, "新增读取");
            Require(ReadDeletedFlag(provider, connectionString, account) == 0, "新增账号不应被标记删除。");

            var updated = CreateAccountRecord(account, "updated_password", "账号读写乙", 2);
            Require(accountDb.Update(accountId, ref updated), "更新账号失败。");

            var reloaded = new TAccountDBRecord();
            Require(accountDb.Get(accountId, ref reloaded) == accountId, "读取更新后账号失败。");
            AssertAccount(updated, reloaded, "更新读取");
            RequireEqual("updated_password", ReadText(provider, connectionString, account, "FLD_PASSWORD"), "更新后密码");
            RequireEqual("13900000002", ReadText(provider, connectionString, account, "FLD_MOBILEPHONE"), "更新后手机号");

            Require(accountDb.Delete(accountId, ref updated), "删除账号失败。");
            Require(accountDb.Index(account) < 0, "删除后账号不应仍在快速列表或数据库活跃查询中。");
            AssertQuickFind(accountDb, prefix, account, accountId, "删除后", expectedCount: 0);
            Require(ReadDeletedFlag(provider, connectionString, account) == 1, "删除账号后数据库应标记 FLD_DELETED=1。");
        }

        private static void AssertQuickFind(
            AccountDB accountDb,
            string prefix,
            string account,
            int accountId,
            string stage,
            int expectedCount = 1)
        {
            IList<AccountQuick> matches = new List<AccountQuick>();
            Require(accountDb.FindByName(prefix, ref matches) == expectedCount, stage + "账号前缀搜索数量不正确。");
            if (expectedCount == 0)
            {
                return;
            }

            Require(matches.Count == expectedCount, stage + "账号前缀搜索结果数量不正确。");
            Require(
                string.Equals(matches[0].sAccount, account, StringComparison.OrdinalIgnoreCase) &&
                matches[0].nIndex == accountId,
                stage + "账号前缀搜索结果不正确。");
        }

        private static TAccountDBRecord CreateAccountRecord(
            string account,
            string password,
            string userName,
            int phase)
        {
            return new TAccountDBRecord
            {
                Header = new TRecordHeader
                {
                    sAccount = account,
                    CreateDate = DateTime.Now,
                    UpdateDate = DateTime.Now
                },
                nErrorCount = phase,
                dwActionTick = phase == 0 ? 0 : 1000 + phase,
                UserEntry = new TUserEntry
                {
                    sAccount = account,
                    sPassword = password,
                    sUserName = userName,
                    sSSNo = "11010119990101000" + phase,
                    sPhone = "010-0000000" + phase,
                    sQuiz = "账号问题" + phase,
                    sAnswer = "账号答案" + phase,
                    sEMail = account + "@example.local"
                },
                UserEntryAdd = new TUserEntryAdd
                {
                    sQuiz2 = "备用问题" + phase,
                    sAnswer2 = "备用答案" + phase,
                    sBirthDay = "1999-01-0" + phase,
                    sMobilePhone = "1390000000" + phase,
                    sMemo = "账号备注" + phase,
                    sMemo2 = "账号备注二" + phase
                }
            };
        }

        private static void AssertAccount(TAccountDBRecord expected, TAccountDBRecord actual, string stage)
        {
            Require(actual?.Header != null, stage + " Header 为空。");
            Require(actual.UserEntry != null, stage + " UserEntry 为空。");
            Require(actual.UserEntryAdd != null, stage + " UserEntryAdd 为空。");
            RequireEqual(expected.UserEntry.sAccount, actual.Header.sAccount, stage + " Header.sAccount");
            RequireEqual(expected.UserEntry.sAccount, actual.UserEntry.sAccount, stage + " sAccount");
            RequireEqual(expected.UserEntry.sPassword, actual.UserEntry.sPassword, stage + " sPassword");
            RequireEqual(expected.UserEntry.sUserName, actual.UserEntry.sUserName, stage + " sUserName");
            RequireEqual(expected.UserEntry.sSSNo, actual.UserEntry.sSSNo, stage + " sSSNo");
            RequireEqual(expected.UserEntry.sPhone, actual.UserEntry.sPhone, stage + " sPhone");
            RequireEqual(expected.UserEntry.sQuiz, actual.UserEntry.sQuiz, stage + " sQuiz");
            RequireEqual(expected.UserEntry.sAnswer, actual.UserEntry.sAnswer, stage + " sAnswer");
            RequireEqual(expected.UserEntry.sEMail, actual.UserEntry.sEMail, stage + " sEMail");
            RequireEqual(expected.UserEntryAdd.sQuiz2, actual.UserEntryAdd.sQuiz2, stage + " sQuiz2");
            RequireEqual(expected.UserEntryAdd.sAnswer2, actual.UserEntryAdd.sAnswer2, stage + " sAnswer2");
            RequireEqual(expected.UserEntryAdd.sBirthDay, actual.UserEntryAdd.sBirthDay, stage + " sBirthDay");
            RequireEqual(expected.UserEntryAdd.sMobilePhone, actual.UserEntryAdd.sMobilePhone, stage + " sMobilePhone");
            RequireEqual(expected.nErrorCount, actual.nErrorCount, stage + " nErrorCount");
            RequireEqual(expected.dwActionTick, actual.dwActionTick, stage + " dwActionTick");
        }

        private static void WriteValidationConfig(
            string configPath,
            DatabaseProviderKind provider,
            string activeConnectionString,
            string baseMySqlConnectionString)
        {
            var mySqlConnectionString = provider == DatabaseProviderKind.MySql
                ? activeConnectionString
                : DatabaseConfig.NormalizeMySqlConnectionString(baseMySqlConnectionString);
            var sqliteConnectionString = provider == DatabaseProviderKind.Sqlite
                ? activeConnectionString
                : DatabaseConfig.DefaultSqliteConnectionString;

            File.WriteAllText(
                configPath,
                "[DataBase]\r\n" +
                "DbType=" + DatabaseConfig.NormalizeProviderName(provider.ToString()) + "\r\n" +
                "ConnctionString=" + mySqlConnectionString + "\r\n" +
                "ConnectionString=" + mySqlConnectionString + "\r\n" +
                "SqliteConnctionString=" + sqliteConnectionString + "\r\n" +
                "SqliteConnectionString=" + sqliteConnectionString + "\r\n",
                Utf8NoBom);
        }

        private static int ReadDeletedFlag(
            DatabaseProviderKind provider,
            string connectionString,
            string account)
        {
            return Convert.ToInt32(ReadScalar(provider, connectionString, account, "FLD_DELETED"), CultureInfo.InvariantCulture);
        }

        private static string ReadText(
            DatabaseProviderKind provider,
            string connectionString,
            string account,
            string columnName)
        {
            return Convert.ToString(ReadScalar(provider, connectionString, account, columnName), CultureInfo.InvariantCulture);
        }

        private static object ReadScalar(
            DatabaseProviderKind provider,
            string connectionString,
            string account,
            string expression)
        {
            using var connection = CreateConnection(provider, connectionString);
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT " + expression + " FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@LoginId)";
            LoginDatabaseCommandUtil.AddParameter(command, "@LoginId", account);
            return LoginDatabaseCommandUtil.ExecuteScalar(command);
        }

        private static IDbConnection CreateConnection(DatabaseProviderKind provider, string connectionString)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(connectionString)
                : new MySqlConnection(connectionString);
        }

        private static TemporaryDatabase CreateTemporaryDatabase(
            DatabaseProviderKind provider,
            string mySqlConnectionString,
            string sqliteConnectionString,
            string tempDirectory)
        {
            var root = ResolveTempDirectory(tempDirectory);
            Directory.CreateDirectory(root);
            if (provider == DatabaseProviderKind.Sqlite)
            {
                var sqliteFilePath = Path.Combine(root, "lyomir2_login_account_roundtrip_" + Guid.NewGuid().ToString("N") + ".db");
                var builder = new SqliteConnectionStringBuilder
                {
                    DataSource = sqliteFilePath,
                    Cache = SqliteCacheMode.Shared,
                    Mode = SqliteOpenMode.ReadWriteCreate,
                    Pooling = false
                };

                if (!string.IsNullOrWhiteSpace(sqliteConnectionString))
                {
                    _ = sqliteConnectionString;
                }

                return TemporaryDatabase.ForSqlite(builder.ConnectionString, sqliteFilePath);
            }

            var normalizedMySqlConnectionString = DatabaseConfig.NormalizeMySqlConnectionString(mySqlConnectionString);
            var databaseName = "LyoMir2_login_account_rt_" + Guid.NewGuid().ToString("N").Substring(0, 12);
            var serverBuilder = new MySqlConnectionStringBuilder(normalizedMySqlConnectionString)
            {
                Database = string.Empty,
                Pooling = false
            };

            using (var connection = new MySqlConnection(serverBuilder.ConnectionString))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "CREATE DATABASE `" + databaseName + "` CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci";
                LoginDatabaseCommandUtil.ExecuteNonQuery(command);
            }

            var databaseBuilder = new MySqlConnectionStringBuilder(normalizedMySqlConnectionString)
            {
                Database = databaseName,
                Pooling = false
            };
            return TemporaryDatabase.ForMySql(databaseBuilder.ConnectionString, normalizedMySqlConnectionString, databaseName);
        }

        private static string ResolveTempDirectory(string tempDirectory)
        {
            return string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
        }

        private static void TryDeleteDirectory(string path, Action<string> log)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            {
                return;
            }

            try
            {
                Directory.Delete(path, recursive: true);
            }
            catch (Exception ex)
            {
                log("[账号读写自检] 临时目录清理失败: " + path + " Error=" + ex.Message);
            }
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private static void RequireEqual<T>(T expected, T actual, string label)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
            {
                throw new InvalidOperationException(label + " 不一致。Expected=" + expected + " Actual=" + actual);
            }
        }

        private sealed class TemporaryDatabase
        {
            private TemporaryDatabase(
                DatabaseProviderKind provider,
                string connectionString,
                string sqliteFilePath,
                string mySqlBaseConnectionString,
                string mySqlDatabaseName)
            {
                Provider = provider;
                ConnectionString = connectionString;
                SqliteFilePath = sqliteFilePath;
                MySqlBaseConnectionString = mySqlBaseConnectionString;
                MySqlDatabaseName = mySqlDatabaseName;
            }

            public DatabaseProviderKind Provider { get; }

            public string ConnectionString { get; }

            private string SqliteFilePath { get; }

            private string MySqlBaseConnectionString { get; }

            private string MySqlDatabaseName { get; }

            public static TemporaryDatabase ForSqlite(string connectionString, string sqliteFilePath)
            {
                return new TemporaryDatabase(DatabaseProviderKind.Sqlite, connectionString, sqliteFilePath, null, null);
            }

            public static TemporaryDatabase ForMySql(
                string connectionString,
                string baseConnectionString,
                string databaseName)
            {
                return new TemporaryDatabase(DatabaseProviderKind.MySql, connectionString, null, baseConnectionString, databaseName);
            }

            public void Cleanup(Action<string> log)
            {
                log ??= _ => { };
                if (Provider == DatabaseProviderKind.Sqlite)
                {
                    DeleteSqliteFile(SqliteFilePath, log);
                    return;
                }

                DropMySqlDatabase(MySqlBaseConnectionString, MySqlDatabaseName, log);
            }

            private static void DeleteSqliteFile(string sqliteFilePath, Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(sqliteFilePath))
                {
                    return;
                }

                SqliteConnection.ClearAllPools();
                foreach (var path in new[] { sqliteFilePath, sqliteFilePath + "-wal", sqliteFilePath + "-shm" })
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }

                    try
                    {
                        File.Delete(path);
                    }
                    catch (Exception ex)
                    {
                        log("[账号读写自检] 临时 SQLite 文件清理失败: " + path + " Error=" + ex.Message);
                    }
                }
            }

            private static void DropMySqlDatabase(
                string baseConnectionString,
                string databaseName,
                Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(databaseName) ||
                    !databaseName.StartsWith("LyoMir2_login_account_rt_", StringComparison.Ordinal))
                {
                    log("[账号读写自检] 跳过 MySQL 清理，临时库名不符合安全前缀: " + databaseName);
                    return;
                }

                try
                {
                    MySqlConnection.ClearAllPools();
                    var builder = new MySqlConnectionStringBuilder(baseConnectionString)
                    {
                        Database = string.Empty,
                        Pooling = false
                    };
                    using var connection = new MySqlConnection(builder.ConnectionString);
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "DROP DATABASE IF EXISTS `" + databaseName.Replace("`", "``") + "`";
                    LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                    log("[账号读写自检] 已清理临时 MySQL 数据库: " + databaseName);
                }
                catch (Exception ex)
                {
                    log("[账号读写自检] 临时 MySQL 数据库清理失败: "
                        + databaseName
                        + " Error="
                        + ex.Message);
                }
            }
        }
    }
}
