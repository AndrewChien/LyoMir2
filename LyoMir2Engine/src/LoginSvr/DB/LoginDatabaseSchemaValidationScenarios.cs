using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.IO;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace LoginSvr
{
    internal static class LoginDatabaseSchemaValidationScenarios
    {
        private static readonly string[] RequiredAccountColumns =
        {
            "Id",
            "FLD_LOGINID",
            "FLD_PASSWORD",
            "FLD_USERNAME",
            "FLD_CREATEDATE",
            "FLD_LASTUPDATE",
            "FLD_DELETED",
            "FLD_ERRORCOUNT",
            "FLD_ACTIONTICK",
            "FLD_SSNO",
            "FLD_BIRTHDAY",
            "FLD_PHONE",
            "FLD_MOBILEPHONE",
            "FLD_EMAIL",
            "FLD_QUIZ1",
            "FLD_ANSWER1",
            "FLD_QUIZ2",
            "FLD_ANSWER2"
        };

        public static int ValidateEmptyAccountSchema(
            string mySqlConnectionString,
            string tempDirectory,
            Action<string> log)
        {
            log ??= _ => { };
            var sqlite = CreateTemporarySqliteDatabase(tempDirectory);
            var mySql = CreateTemporaryMySqlDatabase(mySqlConnectionString, tempDirectory);

            try
            {
                ValidateProvider(DatabaseProviderKind.Sqlite, sqlite.ConnectionString, log);
                ValidateProvider(DatabaseProviderKind.MySql, mySql.ConnectionString, log);
                log("[账号库空库Schema自检] 通过: SQLite/MySQL TBL_ACCOUNT、关键字段和索引均已验证。");
                return 0;
            }
            catch (Exception ex)
            {
                log("[账号库空库Schema自检] 失败: " + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
            finally
            {
                sqlite.Cleanup(log);
                mySql.Cleanup(log);
            }
        }

        private static void ValidateProvider(
            DatabaseProviderKind provider,
            string connectionString,
            Action<string> log)
        {
            using var connection = CreateConnection(provider, connectionString);
            connection.Open();
            LoginAccountSchemaInitializer.EnsureSchema(connection);

            Require(TableExists(connection, provider, "TBL_ACCOUNT"), provider + " 缺少 TBL_ACCOUNT。");
            foreach (var column in RequiredAccountColumns)
            {
                Require(ColumnExists(connection, provider, "TBL_ACCOUNT", column), provider + " 缺少 TBL_ACCOUNT." + column + "。");
            }

            Require(IndexExists(connection, provider, "TBL_ACCOUNT", "IX_TBL_ACCOUNT_LOGINID"), provider + " 缺少账号名索引。");
            Require(IndexExists(connection, provider, "TBL_ACCOUNT", "IX_TBL_ACCOUNT_DELETED"), provider + " 缺少删除标记索引。");

            InsertAndReadAccount(connection);
            log("[账号库空库Schema自检] " + provider + " 通过: TBL_ACCOUNT 字段、索引和最小写读已验证。");
        }

        private static IDbConnection CreateConnection(DatabaseProviderKind provider, string connectionString)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(connectionString)
                : new MySqlConnection(connectionString);
        }

        private static bool TableExists(IDbConnection connection, DatabaseProviderKind provider, string tableName)
        {
            using var command = connection.CreateCommand();
            if (provider == DatabaseProviderKind.Sqlite)
            {
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name=@Name";
            }
            else
            {
                command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@Name";
            }

            LoginDatabaseCommandUtil.AddParameter(command, "@Name", tableName);
            return Convert.ToInt32(LoginDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
        }

        private static bool ColumnExists(
            IDbConnection connection,
            DatabaseProviderKind provider,
            string tableName,
            string columnName)
        {
            using var command = connection.CreateCommand();
            if (provider == DatabaseProviderKind.Sqlite)
            {
                command.CommandText = "PRAGMA table_info(" + tableName + ")";
                using var reader = LoginDatabaseCommandUtil.ExecuteReader(command);
                while (reader.Read())
                {
                    var name = Convert.ToString(reader["name"], CultureInfo.InvariantCulture);
                    if (string.Equals(name, columnName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                return false;
            }

            command.CommandText =
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS " +
                "WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@TableName AND COLUMN_NAME=@ColumnName";
            LoginDatabaseCommandUtil.AddParameter(command, "@TableName", tableName);
            LoginDatabaseCommandUtil.AddParameter(command, "@ColumnName", columnName);
            return Convert.ToInt32(LoginDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
        }

        private static bool IndexExists(
            IDbConnection connection,
            DatabaseProviderKind provider,
            string tableName,
            string indexName)
        {
            using var command = connection.CreateCommand();
            if (provider == DatabaseProviderKind.Sqlite)
            {
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='index' AND tbl_name=@TableName AND name=@IndexName";
                LoginDatabaseCommandUtil.AddParameter(command, "@TableName", tableName);
                LoginDatabaseCommandUtil.AddParameter(command, "@IndexName", indexName);
                return Convert.ToInt32(LoginDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
            }

            command.CommandText =
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS " +
                "WHERE TABLE_SCHEMA=DATABASE() AND TABLE_NAME=@TableName AND INDEX_NAME=@IndexName";
            LoginDatabaseCommandUtil.AddParameter(command, "@TableName", tableName);
            LoginDatabaseCommandUtil.AddParameter(command, "@IndexName", indexName);
            return Convert.ToInt32(LoginDatabaseCommandUtil.ExecuteScalar(command), CultureInfo.InvariantCulture) > 0;
        }

        private static void InsertAndReadAccount(IDbConnection connection)
        {
            using (var insert = connection.CreateCommand())
            {
                insert.CommandText =
                    "INSERT INTO TBL_ACCOUNT (FLD_LOGINID, FLD_PASSWORD, FLD_USERNAME, FLD_CREATEDATE, FLD_LASTUPDATE, FLD_DELETED, FLD_ERRORCOUNT, FLD_ACTIONTICK, FLD_SSNO, FLD_BIRTHDAY, FLD_PHONE, FLD_MOBILEPHONE, FLD_EMAIL, FLD_QUIZ1, FLD_ANSWER1, FLD_QUIZ2, FLD_ANSWER2) " +
                    "VALUES (@LoginId, @Password, @UserName, CURRENT_TIMESTAMP, CURRENT_TIMESTAMP, 0, 0, 0, @SSNo, @BirthDay, @Phone, @MobilePhone, @Email, @Quiz1, @Answer1, @Quiz2, @Answer2)";
                LoginDatabaseCommandUtil.AddParameter(insert, "@LoginId", "codex_schema_account");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Password", "schema_password");
                LoginDatabaseCommandUtil.AddParameter(insert, "@UserName", "账号Schema验证");
                LoginDatabaseCommandUtil.AddParameter(insert, "@SSNo", "110101199901010000");
                LoginDatabaseCommandUtil.AddParameter(insert, "@BirthDay", "1999-01-01");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Phone", "010-00000000");
                LoginDatabaseCommandUtil.AddParameter(insert, "@MobilePhone", "13900000000");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Email", "codex_schema_account@example.local");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Quiz1", "问题一");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Answer1", "答案一");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Quiz2", "问题二");
                LoginDatabaseCommandUtil.AddParameter(insert, "@Answer2", "答案二");
                LoginDatabaseCommandUtil.ExecuteNonQuery(insert);
            }

            using var read = connection.CreateCommand();
            read.CommandText = "SELECT FLD_PASSWORD FROM TBL_ACCOUNT WHERE LOWER(FLD_LOGINID)=LOWER(@LoginId)";
            LoginDatabaseCommandUtil.AddParameter(read, "@LoginId", "codex_schema_account");
            var password = Convert.ToString(LoginDatabaseCommandUtil.ExecuteScalar(read), CultureInfo.InvariantCulture);
            Require(password == "schema_password", "账号库最小写读验证失败。");
        }

        private static TemporarySqliteDatabase CreateTemporarySqliteDatabase(string tempDirectory)
        {
            var root = string.IsNullOrWhiteSpace(tempDirectory)
                ? Path.Combine(Path.GetTempPath(), "LyoMir2DbVerify")
                : Path.GetFullPath(tempDirectory);
            Directory.CreateDirectory(root);

            var filePath = Path.Combine(root, "lyomir2_login_empty_schema_" + Guid.NewGuid().ToString("N") + ".db");
            var builder = new SqliteConnectionStringBuilder
            {
                DataSource = filePath,
                Cache = SqliteCacheMode.Shared,
                Mode = SqliteOpenMode.ReadWriteCreate,
                Pooling = false
            };

            return new TemporarySqliteDatabase(builder.ConnectionString, filePath);
        }

        private static TemporaryMySqlDatabase CreateTemporaryMySqlDatabase(
            string baseConnectionString,
            string tempDirectory)
        {
            if (string.IsNullOrWhiteSpace(baseConnectionString))
            {
                baseConnectionString = "server=127.0.0.1;port=3306;uid=root;pwd=root;database=Mir2;Character Set=utf8mb4;";
            }

            var normalizedConnectionString = DatabaseConfig.NormalizeMySqlConnectionString(baseConnectionString);
            var builder = new MySqlConnectionStringBuilder(normalizedConnectionString)
            {
                Database = string.Empty,
                Pooling = false
            };
            var databaseName = "LyoMir2_login_empty_schema_" + Guid.NewGuid().ToString("N").Substring(0, 12);

            using (var connection = new MySqlConnection(builder.ConnectionString))
            {
                connection.Open();
                using var command = connection.CreateCommand();
                command.CommandText = "CREATE DATABASE `" + databaseName + "` CHARACTER SET utf8mb4 COLLATE utf8mb4_general_ci";
                LoginDatabaseCommandUtil.ExecuteNonQuery(command);
            }

            builder.Database = databaseName;
            return new TemporaryMySqlDatabase(builder.ConnectionString, builder.Server, databaseName, normalizedConnectionString);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }

        private sealed class TemporarySqliteDatabase
        {
            public TemporarySqliteDatabase(string connectionString, string filePath)
            {
                ConnectionString = connectionString;
                FilePath = filePath;
            }

            public string ConnectionString { get; }

            private string FilePath { get; }

            public void Cleanup(Action<string> log)
            {
                SqliteConnection.ClearAllPools();
                foreach (var path in new[] { FilePath, FilePath + "-wal", FilePath + "-shm" })
                {
                    if (File.Exists(path))
                    {
                        TryDeleteFile(path, log);
                    }
                }
            }

            private static void TryDeleteFile(string path, Action<string> log)
            {
                try
                {
                    File.Delete(path);
                }
                catch (Exception ex)
                {
                    log("[账号库空库Schema自检] 临时 SQLite 文件清理失败: " + path + " Error=" + ex.Message);
                }
            }
        }

        private sealed class TemporaryMySqlDatabase
        {
            public TemporaryMySqlDatabase(
                string connectionString,
                string server,
                string databaseName,
                string baseConnectionString)
            {
                ConnectionString = connectionString;
                Server = server;
                DatabaseName = databaseName;
                BaseConnectionString = baseConnectionString;
            }

            public string ConnectionString { get; }

            private string Server { get; }

            private string DatabaseName { get; }

            private string BaseConnectionString { get; }

            public void Cleanup(Action<string> log)
            {
                if (string.IsNullOrWhiteSpace(DatabaseName))
                {
                    return;
                }

                try
                {
                    var builder = new MySqlConnectionStringBuilder(BaseConnectionString)
                    {
                        Database = string.Empty
                    };
                    using var connection = new MySqlConnection(builder.ConnectionString);
                    connection.Open();
                    using var command = connection.CreateCommand();
                    command.CommandText = "DROP DATABASE IF EXISTS `" + DatabaseName + "`";
                    LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                }
                catch (Exception ex)
                {
                    log("[账号库空库Schema自检] 临时 MySQL 库清理失败: " + Server + "/" + DatabaseName + " Error=" + ex.Message);
                }
            }
        }
    }
}
