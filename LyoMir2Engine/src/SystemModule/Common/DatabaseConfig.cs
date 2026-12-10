using System;
using System.Data.Common;
using System.IO;

namespace SystemModule.Common
{
    public enum DatabaseProviderKind
    {
        Sqlite,
        MySql
    }

    public static class DatabaseConfig
    {
        public const string DefaultProviderName = "Sqlite";
        public const string DefaultMySqlConnectionString = "server=127.0.0.1;port=3306;uid=root;pwd=root;database=Mir2;Pooling=True;Minimum Pool Size=0;Maximum Pool Size=100;Connection Timeout=15;Default Command Timeout=30;Keepalive=30;Connection Idle Timeout=180;Connection LifeTime=0;Connection Reset=True;Allow User Variables=True;Allow Zero DateTime=True;Convert Zero DateTime=True;Character Set=utf8mb4;";
        public const string DefaultSqliteConnectionString = "Data Source=..\\Mir2.db;Cache=Shared;Mode=ReadWriteCreate;";
        public const string SqlitePragmas = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON; PRAGMA busy_timeout=5000;";
        public const string MySqlPoolingKey = "MySqlPooling";
        public const string MySqlMinPoolSizeKey = "MySqlMinPoolSize";
        public const string MySqlMaxPoolSizeKey = "MySqlMaxPoolSize";
        public const string MySqlConnectionTimeoutSecondsKey = "MySqlConnectionTimeoutSeconds";
        public const string MySqlDefaultCommandTimeoutSecondsKey = "MySqlDefaultCommandTimeoutSeconds";
        public const string MySqlKeepAliveSecondsKey = "MySqlKeepAliveSeconds";
        public const string MySqlConnectionIdleTimeoutSecondsKey = "MySqlConnectionIdleTimeoutSeconds";
        public const string MySqlConnectionLifeTimeSecondsKey = "MySqlConnectionLifeTimeSeconds";
        public const string MySqlConnectionResetKey = "MySqlConnectionReset";
        public const string MySqlAllowUserVariablesKey = "MySqlAllowUserVariables";
        public const string MySqlAllowZeroDatetimeKey = "MySqlAllowZeroDatetime";
        public const string MySqlConvertZeroDatetimeKey = "MySqlConvertZeroDatetime";
        public const string MySqlCharacterSetKey = "MySqlCharacterSet";

        public static DatabaseProviderKind ParseProvider(string provider)
        {
            var normalized = (provider ?? string.Empty).Trim();
            if (normalized.Equals("SQLite", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                return DatabaseProviderKind.Sqlite;
            }

            if (normalized.Equals("MySQL", StringComparison.OrdinalIgnoreCase) ||
                normalized.Equals("MySql", StringComparison.OrdinalIgnoreCase))
            {
                return DatabaseProviderKind.MySql;
            }

            throw new InvalidOperationException($"不支持的数据库类型: {provider}");
        }

        public static string NormalizeProviderName(string provider)
        {
            return ParseProvider(provider) == DatabaseProviderKind.Sqlite ? "Sqlite" : "MySql";
        }

        public static bool IsSqlite(string provider)
        {
            return ParseProvider(provider) == DatabaseProviderKind.Sqlite;
        }

        public static DatabaseConnectionSettings CreateSettings(
            string provider,
            string mySqlConnectionString,
            string sqliteConnectionString,
            string baseDirectory)
        {
            return CreateSettings(
                provider,
                mySqlConnectionString,
                sqliteConnectionString,
                baseDirectory,
                null);
        }

        public static DatabaseConnectionSettings CreateSettings(
            string provider,
            string mySqlConnectionString,
            string sqliteConnectionString,
            string baseDirectory,
            MySqlConnectionOptions mySqlOptions)
        {
            var providerKind = ParseProvider(provider);
            var normalizedProviderName = NormalizeProviderName(provider);

            if (string.IsNullOrWhiteSpace(mySqlConnectionString))
            {
                mySqlConnectionString = DefaultMySqlConnectionString;
            }

            if (string.IsNullOrWhiteSpace(sqliteConnectionString))
            {
                sqliteConnectionString = DefaultSqliteConnectionString;
            }

            string sqliteFilePath = string.Empty;
            string activeConnectionString;
            if (providerKind == DatabaseProviderKind.Sqlite)
            {
                sqliteConnectionString = ResolveSqliteConnectionString(sqliteConnectionString, baseDirectory, out sqliteFilePath);
                activeConnectionString = sqliteConnectionString;
            }
            else
            {
                mySqlConnectionString = NormalizeMySqlConnectionString(mySqlConnectionString, mySqlOptions);
                activeConnectionString = mySqlConnectionString;
            }

            return new DatabaseConnectionSettings(
                providerKind,
                normalizedProviderName,
                mySqlConnectionString,
                sqliteConnectionString,
                activeConnectionString,
                sqliteFilePath);
        }

        public static string ResolveSqliteConnectionString(string connectionString, string baseDirectory, out string sqliteFilePath)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = DefaultSqliteConnectionString;
            }

            var builder = new DbConnectionStringBuilder
            {
                ConnectionString = connectionString
            };

            var dataSourceKey = FindKey(builder, "Data Source") ?? FindKey(builder, "DataSource");
            if (dataSourceKey == null)
            {
                dataSourceKey = "Data Source";
                builder[dataSourceKey] = "..\\Mir2.db";
            }

            var dataSource = Convert.ToString(builder[dataSourceKey]);
            if (!string.IsNullOrWhiteSpace(dataSource) &&
                dataSource != ":memory:" &&
                !Path.IsPathRooted(dataSource))
            {
                var root = string.IsNullOrWhiteSpace(baseDirectory)
                    ? AppContext.BaseDirectory
                    : baseDirectory;
                dataSource = Path.GetFullPath(Path.Combine(root, dataSource));
                builder[dataSourceKey] = dataSource;
            }

            sqliteFilePath = dataSource ?? string.Empty;
            return builder.ConnectionString;
        }

        public static string NormalizeMySqlConnectionString(string connectionString)
        {
            return NormalizeMySqlConnectionString(connectionString, null);
        }

        public static string NormalizeMySqlConnectionString(string connectionString, MySqlConnectionOptions options)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                connectionString = DefaultMySqlConnectionString;
            }

            var builder = new DbConnectionStringBuilder
            {
                ConnectionString = connectionString
            };

            EnsureKey(builder, "server", "127.0.0.1", "host", "data source");
            EnsureKey(builder, "port", "3306");
            EnsureKey(builder, "uid", "root", "user id", "user");
            EnsureKey(builder, "pwd", "root", "password");
            EnsureKey(builder, "database", "Mir2", "initial catalog");
            EnsureKey(builder, "Pooling", "True");
            EnsureKey(builder, "Minimum Pool Size", "0");
            EnsureKey(builder, "Maximum Pool Size", "100");
            EnsureKey(builder, "Connection Timeout", "15", "Connect Timeout");
            EnsureKey(builder, "Default Command Timeout", "30", "Command Timeout");
            EnsureKey(builder, "Keepalive", "30", "Keep Alive");
            EnsureKey(builder, "Connection Idle Timeout", "180", "ConnectionIdleTimeout");
            EnsureKey(builder, "Connection LifeTime", "0", "Connection Lifetime");
            EnsureKey(builder, "Connection Reset", "True");
            EnsureKey(builder, "Allow User Variables", "True");
            EnsureKey(builder, "Allow Zero DateTime", "True", "Allow Zero Datetime");
            EnsureKey(builder, "Convert Zero DateTime", "True", "Convert Zero Datetime");
            EnsureKey(builder, "Character Set", "utf8mb4", "charset");

            ApplyMySqlConnectionOptions(builder, options);

            return builder.ConnectionString;
        }

        public static MySqlConnectionOptions CreateDefaultMySqlConnectionOptions()
        {
            return new MySqlConnectionOptions();
        }

        public static string DescribeProvider(string provider, string connectionString)
        {
            return ParseProvider(provider) == DatabaseProviderKind.Sqlite
                ? $"Provider=Sqlite; Data Source={GetDataSource(connectionString)}"
                : $"Provider=MySql; {DescribeMySql(connectionString)}";
        }

        private static string GetDataSource(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return string.Empty;
            }

            var builder = new DbConnectionStringBuilder
            {
                ConnectionString = connectionString
            };

            var dataSourceKey = FindKey(builder, "Data Source") ?? FindKey(builder, "DataSource");
            return dataSourceKey == null ? string.Empty : Convert.ToString(builder[dataSourceKey]);
        }

        private static string DescribeMySql(string connectionString)
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                return "Server=; Database=";
            }

            var builder = new DbConnectionStringBuilder
            {
                ConnectionString = connectionString
            };

            var serverKey = FindKey(builder, "server") ?? FindKey(builder, "host");
            var databaseKey = FindKey(builder, "database") ?? FindKey(builder, "initial catalog");
            var server = serverKey == null ? string.Empty : Convert.ToString(builder[serverKey]);
            var database = databaseKey == null ? string.Empty : Convert.ToString(builder[databaseKey]);
            return $"Server={server}; Database={database}";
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

        private static void EnsureKey(DbConnectionStringBuilder builder, string preferredKey, string defaultValue, params string[] aliases)
        {
            if (FindKey(builder, preferredKey) != null)
            {
                return;
            }

            if (aliases != null)
            {
                foreach (var alias in aliases)
                {
                    if (FindKey(builder, alias) != null)
                    {
                        return;
                    }
                }
            }

            builder[preferredKey] = defaultValue;
        }

        private static void ApplyMySqlConnectionOptions(DbConnectionStringBuilder builder, MySqlConnectionOptions options)
        {
            if (options == null)
            {
                return;
            }

            if (options.Pooling == 0)
            {
                SetKey(builder, "Pooling", "False");
            }
            else if (options.Pooling == 1)
            {
                SetKey(builder, "Pooling", "True");
            }

            var minPoolSize = Math.Max(0, options.MinimumPoolSize);
            var maxPoolSize = Math.Max(0, options.MaximumPoolSize);
            if (minPoolSize > 0 && maxPoolSize > 0 && minPoolSize > maxPoolSize)
            {
                maxPoolSize = minPoolSize;
            }

            if (minPoolSize > 0)
            {
                SetKey(builder, "Minimum Pool Size", minPoolSize.ToString());
            }

            if (maxPoolSize > 0)
            {
                SetKey(builder, "Maximum Pool Size", maxPoolSize.ToString());
            }

            if (options.ConnectionTimeoutSeconds > 0)
            {
                SetKey(builder, "Connection Timeout", options.ConnectionTimeoutSeconds.ToString(), "Connect Timeout");
            }

            if (options.DefaultCommandTimeoutSeconds > 0)
            {
                SetKey(builder, "Default Command Timeout", options.DefaultCommandTimeoutSeconds.ToString(), "Command Timeout");
            }

            if (options.KeepAliveSeconds > 0)
            {
                SetKey(builder, "Keepalive", options.KeepAliveSeconds.ToString(), "Keep Alive");
            }

            if (options.ConnectionIdleTimeoutSeconds > 0)
            {
                SetKey(builder, "Connection Idle Timeout", options.ConnectionIdleTimeoutSeconds.ToString(), "ConnectionIdleTimeout");
            }

            if (options.ConnectionLifeTimeSeconds > 0)
            {
                SetKey(builder, "Connection LifeTime", options.ConnectionLifeTimeSeconds.ToString(), "Connection Lifetime");
            }

            SetTriStateBoolean(builder, "Connection Reset", options.ConnectionReset);
            SetTriStateBoolean(builder, "Allow User Variables", options.AllowUserVariables);
            SetTriStateBoolean(builder, "Allow Zero DateTime", options.AllowZeroDatetime, "Allow Zero Datetime");
            SetTriStateBoolean(builder, "Convert Zero DateTime", options.ConvertZeroDatetime, "Convert Zero Datetime");

            if (!string.IsNullOrWhiteSpace(options.CharacterSet))
            {
                SetKey(builder, "Character Set", options.CharacterSet.Trim(), "charset");
            }
        }

        private static void SetTriStateBoolean(DbConnectionStringBuilder builder, string preferredKey, int value, params string[] aliases)
        {
            if (value == 0)
            {
                SetKey(builder, preferredKey, "False", aliases);
            }
            else if (value == 1)
            {
                SetKey(builder, preferredKey, "True", aliases);
            }
        }

        private static void SetKey(DbConnectionStringBuilder builder, string preferredKey, string value, params string[] aliases)
        {
            var key = FindKey(builder, preferredKey);
            if (key == null && aliases != null)
            {
                foreach (var alias in aliases)
                {
                    key = FindKey(builder, alias);
                    if (key != null)
                    {
                        break;
                    }
                }
            }

            builder[key ?? preferredKey] = value;
        }
    }

    public sealed class DatabaseConnectionSettings
    {
        public DatabaseConnectionSettings(
            DatabaseProviderKind provider,
            string providerName,
            string mySqlConnectionString,
            string sqliteConnectionString,
            string activeConnectionString,
            string sqliteFilePath)
        {
            Provider = provider;
            ProviderName = providerName;
            MySqlConnectionString = mySqlConnectionString;
            SqliteConnectionString = sqliteConnectionString;
            ActiveConnectionString = activeConnectionString;
            SqliteFilePath = sqliteFilePath;
        }

        public DatabaseProviderKind Provider { get; }

        public string ProviderName { get; }

        public string MySqlConnectionString { get; }

        public string SqliteConnectionString { get; }

        public string ActiveConnectionString { get; }

        public string SqliteFilePath { get; }
    }

    public sealed class MySqlConnectionOptions
    {
        public int Pooling { get; set; } = -1;

        public int MinimumPoolSize { get; set; }

        public int MaximumPoolSize { get; set; }

        public int ConnectionTimeoutSeconds { get; set; }

        public int DefaultCommandTimeoutSeconds { get; set; }

        public int KeepAliveSeconds { get; set; }

        public int ConnectionIdleTimeoutSeconds { get; set; }

        public int ConnectionLifeTimeSeconds { get; set; }

        public int ConnectionReset { get; set; } = -1;

        public int AllowUserVariables { get; set; } = -1;

        public int AllowZeroDatetime { get; set; } = -1;

        public int ConvertZeroDatetime { get; set; } = -1;

        public string CharacterSet { get; set; } = string.Empty;
    }
}
