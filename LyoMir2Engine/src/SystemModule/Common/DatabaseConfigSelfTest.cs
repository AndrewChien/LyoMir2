using System;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;

namespace SystemModule.Common
{
    public sealed class DatabaseConfigValidationResult
    {
        private readonly List<string> lines = new List<string>();

        public IReadOnlyList<string> Lines => lines;

        public int ErrorCount { get; private set; }

        public bool Success => ErrorCount == 0;

        public void Ok(string message)
        {
            lines.Add("[OK] " + message);
        }

        public void Error(string message)
        {
            ErrorCount++;
            lines.Add("[ERROR] " + message);
        }
    }

    public static class DatabaseConfigSelfTest
    {
        public static DatabaseConfigValidationResult ValidateMySqlConnectionOptions()
        {
            var result = new DatabaseConfigValidationResult();

            try
            {
                ValidateDefaultMySqlConnectionString(result);
                ValidateMySqlConnectionStringOverrides(result);
                ValidateCreateSettings(result);
            }
            catch (Exception ex)
            {
                result.Error("MySQL 连接参数自检异常: " + ex);
            }

            return result;
        }

        public static void RequireConnectionStringValue(
            DatabaseConfigValidationResult result,
            string scope,
            string connectionString,
            string key,
            string expected,
            params string[] aliases)
        {
            var actual = GetConnectionStringValue(connectionString, key, aliases);
            if (string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
            {
                result.Ok(scope + " " + key + "=" + actual);
                return;
            }

            result.Error(scope + " " + key + " 期望 " + expected + "，实际 " + actual);
        }

        public static string GetConnectionStringValue(string connectionString, string key, params string[] aliases)
        {
            var builder = new DbConnectionStringBuilder
            {
                ConnectionString = connectionString
            };

            var actualKey = FindKey(builder, key);
            if (actualKey == null && aliases != null)
            {
                foreach (var alias in aliases)
                {
                    actualKey = FindKey(builder, alias);
                    if (actualKey != null)
                    {
                        break;
                    }
                }
            }

            return actualKey == null ? string.Empty : Convert.ToString(builder[actualKey]);
        }

        private static void ValidateDefaultMySqlConnectionString(DatabaseConfigValidationResult result)
        {
            var normalized = DatabaseConfig.NormalizeMySqlConnectionString("server=127.0.0.1;uid=root;pwd=root;database=Mir2;");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Pooling", "True");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Minimum Pool Size", "0");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Maximum Pool Size", "100");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Connection Timeout", "15", "Connect Timeout");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Default Command Timeout", "30", "Command Timeout");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Keepalive", "30", "Keep Alive");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Connection Idle Timeout", "180", "ConnectionIdleTimeout");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Connection LifeTime", "0", "Connection Lifetime");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Connection Reset", "True");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Allow User Variables", "True");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Allow Zero DateTime", "True", "Allow Zero Datetime");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Convert Zero DateTime", "True", "Convert Zero Datetime");
            RequireConnectionStringValue(result, "默认连接串", normalized, "Character Set", "utf8mb4", "charset");
        }

        private static void ValidateMySqlConnectionStringOverrides(DatabaseConfigValidationResult result)
        {
            var options = DatabaseConfig.CreateDefaultMySqlConnectionOptions();
            options.Pooling = 0;
            options.MinimumPoolSize = 6;
            options.MaximumPoolSize = 4;
            options.ConnectionTimeoutSeconds = 21;
            options.DefaultCommandTimeoutSeconds = 42;
            options.KeepAliveSeconds = 17;
            options.ConnectionIdleTimeoutSeconds = 88;
            options.ConnectionLifeTimeSeconds = 99;
            options.ConnectionReset = 0;
            options.AllowUserVariables = 0;
            options.AllowZeroDatetime = 0;
            options.ConvertZeroDatetime = 0;
            options.CharacterSet = "utf8mb4";

            var normalized = DatabaseConfig.NormalizeMySqlConnectionString(
                "server=127.0.0.1;uid=root;pwd=root;database=Mir2;Pooling=True;Minimum Pool Size=1;Maximum Pool Size=2;",
                options);

            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Pooling", "False");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Minimum Pool Size", "6");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Maximum Pool Size", "6");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Connection Timeout", "21", "Connect Timeout");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Default Command Timeout", "42", "Command Timeout");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Keepalive", "17", "Keep Alive");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Connection Idle Timeout", "88", "ConnectionIdleTimeout");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Connection LifeTime", "99", "Connection Lifetime");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Connection Reset", "False");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Allow User Variables", "False");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Allow Zero DateTime", "False", "Allow Zero Datetime");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Convert Zero DateTime", "False", "Convert Zero Datetime");
            RequireConnectionStringValue(result, "覆盖连接串", normalized, "Character Set", "utf8mb4", "charset");
        }

        private static void ValidateCreateSettings(DatabaseConfigValidationResult result)
        {
            var options = DatabaseConfig.CreateDefaultMySqlConnectionOptions();
            options.Pooling = 1;
            options.MaximumPoolSize = 33;
            options.ConnectionIdleTimeoutSeconds = 44;

            var mySqlSettings = DatabaseConfig.CreateSettings(
                "MySql",
                "server=127.0.0.1;uid=root;pwd=root;database=Mir2;",
                DatabaseConfig.DefaultSqliteConnectionString,
                AppContext.BaseDirectory,
                options);

            if (mySqlSettings.Provider == DatabaseProviderKind.MySql &&
                string.Equals(mySqlSettings.ActiveConnectionString, mySqlSettings.MySqlConnectionString, StringComparison.Ordinal))
            {
                result.Ok("CreateSettings MySql 激活连接串来自 MySQL。");
            }
            else
            {
                result.Error("CreateSettings MySql 激活连接串不正确。");
            }

            RequireConnectionStringValue(result, "CreateSettings MySql", mySqlSettings.ActiveConnectionString, "Maximum Pool Size", "33");
            RequireConnectionStringValue(result, "CreateSettings MySql", mySqlSettings.ActiveConnectionString, "Connection Idle Timeout", "44", "ConnectionIdleTimeout");

            var sqliteSettings = DatabaseConfig.CreateSettings(
                "Sqlite",
                "server=127.0.0.1;uid=root;pwd=root;database=Mir2;",
                "Data Source=local-test.db;Cache=Shared;Mode=ReadWriteCreate;",
                AppContext.BaseDirectory,
                options);

            if (sqliteSettings.Provider == DatabaseProviderKind.Sqlite &&
                string.Equals(sqliteSettings.ActiveConnectionString, sqliteSettings.SqliteConnectionString, StringComparison.Ordinal) &&
                !string.Equals(sqliteSettings.ActiveConnectionString, sqliteSettings.MySqlConnectionString, StringComparison.Ordinal))
            {
                result.Ok("CreateSettings Sqlite 未把 MySQL 连接串作为激活连接串。");
            }
            else
            {
                result.Error("CreateSettings Sqlite 激活连接串不正确。");
            }

            var sqlitePath = Path.Combine(AppContext.BaseDirectory, "local-test.db");
            RequireConnectionStringValue(result, "CreateSettings Sqlite", sqliteSettings.ActiveConnectionString, "Data Source", sqlitePath);
        }

        private static string FindKey(DbConnectionStringBuilder builder, string key)
        {
            foreach (string item in builder.Keys)
            {
                if (item.Equals(key, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return null;
        }
    }
}
