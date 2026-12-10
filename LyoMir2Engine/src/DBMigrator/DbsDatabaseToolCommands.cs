using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using DBSvr;
using DBSvr.DB.Schema;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MySqlConnector;
using SystemModule.Common;

namespace DBMigrator
{
    internal static class DbsDatabaseToolCommands
    {
        public static bool IsCommand(string[] args)
        {
            return HasArgument(args, "--migrate-mysql-to-sqlite") ||
                   HasArgument(args, "--migrate-to-sqlite") ||
                   HasArgument(args, "--migrate-sqlite-to-mysql") ||
                   HasArgument(args, "--migrate-to-mysql") ||
                   HasArgument(args, "--apply-schema-and-exit") ||
                   HasArgument(args, "--validate-db-and-exit") ||
                   HasArgument(args, "--validate-database-and-exit") ||
                   HasArgument(args, "--validate-empty-schema-and-exit") ||
                   HasArgument(args, "--validate-db-migration-roundtrip-and-exit") ||
                   HasArgument(args, "--validate-db-connection-failure-and-exit") ||
                   HasArgument(args, "--validate-db-resilience-and-exit") ||
                   HasArgument(args, "--validate-db-pending-drain-and-exit") ||
                   HasArgument(args, "--validate-play-data-roundtrip-and-exit") ||
                   HasArgument(args, "--cleanup-temp-mysql-databases-and-exit") ||
                   HasArgument(args, "--validate-mysql-connection-options-and-exit") ||
                   HasArgument(args, "--validate-startup-and-exit");
        }

        public static async Task<int> ExecuteAsync(string[] args, Action<string> log)
        {
            log ??= Console.WriteLine;
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            ValidationRuntimeOptions.ApplyPendingSaveDrainPolicy(args, log);

            var runtimeDirectory = ResolveRuntimeDirectory(args);
            var dbServerDirectory = ResolveDbServerDirectory(args, runtimeDirectory);
            var configPath = ResolveConfigPath(args, dbServerDirectory);
            var databaseOptions = CreateDatabaseStartupOptions(args, dbServerDirectory);
            var configManager = new ConfigManager(configPath, loadFile: false)
            {
                DatabaseBaseDirectory = dbServerDirectory
            };

            if (HasUsableConfigFile(configPath))
            {
                configManager.LoadFromFile();
                configManager.LoadConfig();
            }
            else
            {
                log("[DBMigrator] 未找到有效 DBSvr 配置文件，使用默认数据库参数和命令行覆盖项: " + configPath);
            }

            databaseOptions.Apply();
            ValidationRuntimeOptions.ApplySqlOptions(args);

            if (HasArgument(args, "--migrate-mysql-to-sqlite") ||
                HasArgument(args, "--migrate-to-sqlite"))
            {
                log("[Migrate] 开始从 MySQL 迁移到 SQLite...");
                MySqlToSqliteMigrator.MigrateAllTables(
                    DBShare.MySqlConnectionString,
                    DBShare.SqliteConnectionString,
                    log,
                    overwriteSqliteFile: true);

                var sqliteSettings = DatabaseConfig.CreateSettings(
                    DatabaseConfig.DefaultProviderName,
                    DBShare.MySqlConnectionString,
                    DBShare.SqliteConnectionString,
                    dbServerDirectory,
                    DBShare.MySqlConnectionOptions);
                ApplySchemaMigration(DatabaseProviderKind.Sqlite, sqliteSettings.ActiveConnectionString);
                log("[Migrate] 迁移完成，退出。");
                return 0;
            }

            if (HasArgument(args, "--migrate-sqlite-to-mysql") ||
                HasArgument(args, "--migrate-to-mysql"))
            {
                log("[Migrate] 开始从 SQLite 迁移到 MySQL...");
                MySqlToSqliteMigrator.MigrateSqliteToMySql(
                    DBShare.SqliteConnectionString,
                    DBShare.MySqlConnectionString,
                    log,
                    overwriteMySqlTables: true);
                ApplySchemaMigration(DatabaseProviderKind.MySql, DBShare.MySqlConnectionString);
                log("[Migrate] 迁移完成，退出。");
                return 0;
            }

            if (HasArgument(args, "--apply-schema-and-exit"))
            {
                ApplySchemaMigration(DatabaseConfig.ParseProvider(DBShare.DbType), DBShare.DBConnection);
                log("[数据库迁移] Schema 已应用，退出。");
                return 0;
            }

            if (HasArgument(args, "--validate-db-and-exit") ||
                HasArgument(args, "--validate-database-and-exit"))
            {
                return ValidateDatabaseAndExit(
                    DatabaseConfig.ParseProvider(DBShare.DbType),
                    DBShare.DBConnection,
                    HasArgument(args, "--require-basic-data"),
                    log);
            }

            if (HasArgument(args, "--validate-empty-schema-and-exit"))
            {
                return DatabaseVerificationScenarios.ValidateEmptySchema(
                    DatabaseConfig.ParseProvider(DBShare.DbType),
                    DBShare.DBConnection,
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    log);
            }

            if (HasArgument(args, "--validate-db-migration-roundtrip-and-exit"))
            {
                return DatabaseVerificationScenarios.ValidateSqliteMySqlRoundtrip(
                    DBShare.SqliteConnectionString,
                    DBShare.MySqlConnectionString,
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    log);
            }

            if (HasArgument(args, "--validate-db-connection-failure-and-exit"))
            {
                return DatabaseVerificationScenarios.ValidateConnectionFailureDiagnostics(
                    DatabaseConfig.ParseProvider(DBShare.DbType),
                    DBShare.DBConnection,
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    log);
            }

            if (HasArgument(args, "--validate-db-resilience-and-exit"))
            {
                return DatabaseResilienceValidationScenarios.Validate(
                    DatabaseConfig.ParseProvider(DBShare.DbType),
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    log);
            }

            if (HasArgument(args, "--validate-db-pending-drain-and-exit"))
            {
                return DatabasePendingSaveDrainValidationScenarios.Validate(log);
            }

            if (HasArgument(args, "--validate-play-data-roundtrip-and-exit"))
            {
                return DatabaseVerificationScenarios.ValidatePlayDataRoundtrip(
                    DatabaseConfig.ParseProvider(DBShare.DbType),
                    DBShare.DBConnection,
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    log);
            }

            if (HasArgument(args, "--cleanup-temp-mysql-databases-and-exit"))
            {
                return DatabaseVerificationScenarios.CleanupTemporaryMySqlDatabases(
                    DBShare.MySqlConnectionString,
                    log);
            }

            if (HasArgument(args, "--validate-mysql-connection-options-and-exit"))
            {
                return ValidateMySqlConnectionOptionsAndExit(args);
            }

            if (HasArgument(args, "--validate-startup-and-exit"))
            {
                return await ValidateStartupAndExit(args, configManager, databaseOptions).ConfigureAwait(false);
            }

            return 0;
        }

        private static async Task<int> ValidateStartupAndExit(
            string[] args,
            ConfigManager configManager,
            DbsDatabaseStartupOptions databaseOptions)
        {
            var timeoutSeconds = GetOptionInt(args, "--timeout-seconds", 30);
            var requiredProvider = GetOptionValue(args, "--db-type", "--provider") ?? "Sqlite";
            var state = new StartupValidationState(TimeSpan.FromSeconds(timeoutSeconds), requiredProvider);
            using var cancellationToken = new CancellationTokenSource();
            cancellationToken.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds + 10));

            try
            {
                ApplySchemaMigration(DatabaseConfig.ParseProvider(DBShare.DbType), DBShare.DBConnection);
                DBShare.EnsureInitialized();

                var builder = new HostBuilder()
                    .ConfigureServices((hostContext, services) =>
                    {
                        services.AddSingleton(state);
                        services.AddSingleton(configManager);
                        services.AddSingleton(databaseOptions);
                        AddDbsServices(services);
                        services.AddHostedService<TimedService>();
                        services.AddHostedService<AppService>();
                        services.AddHostedService<StartupValidationHostedService>();
                    });

                await builder.RunConsoleAsync(cancellationToken.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                state.Fail("[StartupValidation] DBSvr Host 启动验收被总超时取消。");
            }
            catch (Exception ex)
            {
                state.Fail("[StartupValidation] DBSvr Host 启动验收异常: " + ex);
            }

            if (!state.Completed)
            {
                state.Fail("[StartupValidation] DBSvr Host 已退出，但未记录启动验收结果。");
            }

            if (!state.Success)
            {
                Console.Error.WriteLine(state.Message);
            }

            return state.Success ? 0 : 1;
        }

        private static void AddDbsServices(IServiceCollection services)
        {
            services.AddSingleton<UserSocService>();
            services.AddSingleton<LoginSvrService>();
            services.AddSingleton<HumDataService>();

            if (DatabaseConfig.ParseProvider(DBShare.DbType) == DatabaseProviderKind.Sqlite)
            {
                services.AddSingleton<IPlayRecordService, SqlitePlayRecordService>();
                services.AddSingleton<IPlayDataService, SqlitePlayDataService>();
            }
            else
            {
                services.AddSingleton<IPlayRecordService, MySqlPlayRecordService>();
                services.AddSingleton<IPlayDataService, MySqlPlayDataService>();
            }
        }

        private static void ApplySchemaMigration(DatabaseProviderKind provider, string connectionString)
        {
            var dialect = SqlDialectFactory.Create(provider);
            using var connection = DatabaseConnectionFactory.CreateOpenConnection(provider, connectionString);
            var migrator = new SchemaMigrator(SchemaMigrator.CreateDefaultMigrations(dialect));
            migrator.ApplyPendingMigrations(connection, dialect);
        }

        private static int ValidateDatabaseAndExit(
            DatabaseProviderKind provider,
            string connectionString,
            bool requireBasicData,
            Action<string> log)
        {
            try
            {
                var dialect = SqlDialectFactory.Create(provider);
                using var connection = DatabaseConnectionFactory.CreateOpenConnection(provider, connectionString);
                var migrator = new SchemaMigrator(SchemaMigrator.CreateDefaultMigrations(dialect));
                migrator.ApplyPendingMigrations(connection, dialect);

                var schemaVersion = ReadScalarInt32(connection, "SELECT MAX(" + dialect.QuoteIdentifier("version") + ") FROM " + dialect.QuoteIdentifier("schema_version"));
                var humRecords = ReadTableCount(connection, dialect, "TBL_HUMRECORD");
                var characters = ReadTableCount(connection, dialect, "TBL_CHARACTER");
                var items = ReadTableCount(connection, dialect, "TBL_ITEM");
                var magics = ReadTableCount(connection, dialect, "TBL_CHARACTER_MAGIC");
                var quests = ReadTableCount(connection, dialect, "TBL_QUEST");
                var baseItems = ReadTableCount(connection, dialect, "TBL_StdItems");
                var baseMonsters = ReadTableCount(connection, dialect, "TBL_Monsters");
                var baseMagics = ReadTableCount(connection, dialect, "TBL_Magics");

                log("[数据库验证] 连接与 Schema 验证成功。 "
                    + DatabaseConfig.DescribeProvider(provider.ToString(), connectionString)
                    + " SchemaVersion=" + schemaVersion
                    + " HumRecords=" + humRecords
                    + " Characters=" + characters
                    + " Items=" + items
                    + " Magics=" + magics
                    + " Quests=" + quests
                    + " BaseItems=" + baseItems
                    + " BaseMonsters=" + baseMonsters
                    + " BaseMagics=" + baseMagics);

                if (requireBasicData && (baseItems <= 0 || baseMonsters <= 0 || baseMagics <= 0))
                {
                    log("[数据库验证] 基础数据表为空，无法作为 GameSvr 基础库使用。"
                        + " Provider=" + provider
                        + " BaseItems=" + baseItems
                        + " BaseMonsters=" + baseMonsters
                        + " BaseMagics=" + baseMagics);
                    return 2;
                }

                return 0;
            }
            catch (Exception ex)
            {
                log("[数据库验证] 连接或 Schema 验证失败。 "
                    + DatabaseConfig.DescribeProvider(provider.ToString(), connectionString)
                    + " Error=" + ex.Message);
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine(ex);
                Console.ResetColor();
                return 1;
            }
        }

        private static int ReadTableCount(IDbConnection connection, ISqlDialect dialect, string tableName)
        {
            return ReadScalarInt32(connection, "SELECT COUNT(*) FROM " + dialect.QuoteIdentifier(tableName));
        }

        private static int ReadScalarInt32(IDbConnection connection, string sql)
        {
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            var value = DatabaseCommandUtil.ExecuteScalar(command);
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value);
        }

        private static int ValidateMySqlConnectionOptionsAndExit(string[] args)
        {
            var result = DatabaseConfigSelfTest.ValidateMySqlConnectionOptions();
            ValidateDbsConfigMySqlConnectionOptions(args, result);

            foreach (var line in result.Lines)
            {
                Console.WriteLine("[MySqlConnectionOptions] " + line);
            }

            Console.WriteLine("[MySqlConnectionOptions] 检查完成: errors=" + result.ErrorCount);
            return result.Success ? 0 : 1;
        }

        private static void ValidateDbsConfigMySqlConnectionOptions(string[] args, DatabaseConfigValidationResult result)
        {
            var originalProvider = DBShare.DbType;
            var originalMySqlConnectionString = DBShare.MySqlConnectionString;
            var originalSqliteConnectionString = DBShare.SqliteConnectionString;
            var originalActiveConnectionString = DBShare.DBConnection;
            var originalOptions = DBShare.MySqlConnectionOptions;
            var tempRoot = GetOptionValue(args, "--temp-dir", "--temp-directory");
            var tempDirectory = Path.Combine(
                string.IsNullOrWhiteSpace(tempRoot) ? Path.GetTempPath() : tempRoot,
                "LyoMir2_DBSvr_MySqlOptions_" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempDirectory);
                var configPath = Path.Combine(tempDirectory, "dbsvr.conf");
                File.WriteAllText(
                    configPath,
                    "[DataBase]\r\n" +
                    "DbType=MySql\r\n" +
                    "ConnctionString=server=127.0.0.1;uid=root;pwd=root;database=Mir2;\r\n" +
                    "SqliteConnctionString=Data Source=.\\unused.db;Cache=Shared;Mode=ReadWriteCreate;\r\n" +
                    DatabaseConfig.MySqlPoolingKey + "=0\r\n" +
                    DatabaseConfig.MySqlMinPoolSizeKey + "=3\r\n" +
                    DatabaseConfig.MySqlMaxPoolSizeKey + "=2\r\n" +
                    DatabaseConfig.MySqlConnectionTimeoutSecondsKey + "=9\r\n" +
                    DatabaseConfig.MySqlDefaultCommandTimeoutSecondsKey + "=19\r\n" +
                    DatabaseConfig.MySqlKeepAliveSecondsKey + "=29\r\n" +
                    DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "=39\r\n" +
                    DatabaseConfig.MySqlConnectionLifeTimeSecondsKey + "=49\r\n" +
                    DatabaseConfig.MySqlConnectionResetKey + "=0\r\n" +
                    DatabaseConfig.MySqlAllowUserVariablesKey + "=1\r\n" +
                    DatabaseConfig.MySqlAllowZeroDatetimeKey + "=1\r\n" +
                    DatabaseConfig.MySqlConvertZeroDatetimeKey + "=1\r\n" +
                    DatabaseConfig.MySqlCharacterSetKey + "=utf8mb4\r\n",
                    new UTF8Encoding(false));

                var configManager = new ConfigManager(configPath, loadFile: false)
                {
                    DatabaseBaseDirectory = tempDirectory
                };
                configManager.LoadFromFile();
                configManager.LoadConfig();

                if (DBShare.DbType == "MySql")
                {
                    result.Ok("DBSvr 配置 DbType=MySql。");
                }
                else
                {
                    result.Error("DBSvr 配置 DbType 期望 MySql，实际 " + DBShare.DbType);
                }

                if (string.Equals(DBShare.DBConnection, DBShare.MySqlConnectionString, StringComparison.Ordinal))
                {
                    result.Ok("DBSvr MySQL 模式激活连接串来自 MySQL。");
                }
                else
                {
                    result.Error("DBSvr MySQL 模式激活连接串不正确。");
                }

                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Pooling", "False");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Minimum Pool Size", "3");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Maximum Pool Size", "3");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Connection Timeout", "9", "Connect Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Default Command Timeout", "19", "Command Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Keepalive", "29", "Keep Alive");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Connection Idle Timeout", "39", "ConnectionIdleTimeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "DBSvr配置", DBShare.MySqlConnectionString, "Connection LifeTime", "49", "Connection Lifetime");

                if (configManager.ReadString("DataBase", DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey, "") == "39")
                {
                    result.Ok("DBSvr 配置缓存写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "=39。");
                }
                else
                {
                    result.Error("DBSvr 配置缓存未写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "。");
                }

                var builder = new MySqlConnectionStringBuilder(DBShare.MySqlConnectionString);
                if (builder.ConnectionIdleTimeout == 39 && builder.ConnectionLifeTime == 49 && builder.Keepalive == 29)
                {
                    result.Ok("DBSvr MySqlConnector 可解析空闲超时、生命周期与 KeepAlive。");
                }
                else
                {
                    result.Error("DBSvr MySqlConnector 解析运行参数不符合预期。");
                }
            }
            catch (Exception ex)
            {
                result.Error("DBSvr MySQL 连接参数配置自检异常: " + ex);
            }
            finally
            {
                DBShare.DbType = originalProvider;
                DBShare.MySqlConnectionString = originalMySqlConnectionString;
                DBShare.SqliteConnectionString = originalSqliteConnectionString;
                DBShare.DBConnection = originalActiveConnectionString;
                DBShare.MySqlConnectionOptions = originalOptions;

                try
                {
                    if (Directory.Exists(tempDirectory))
                    {
                        Directory.Delete(tempDirectory, true);
                    }
                }
                catch
                {
                }
            }
        }

        private static string ResolveRuntimeDirectory(string[] args)
        {
            var runtimeDirectory = GetOptionValue(args, "--runtime-dir", "--runtime-directory", "--base-dir", "--base-directory");
            return string.IsNullOrWhiteSpace(runtimeDirectory)
                ? Directory.GetCurrentDirectory()
                : Path.GetFullPath(runtimeDirectory);
        }

        private static bool HasUsableConfigFile(string configPath)
        {
            if (string.IsNullOrWhiteSpace(configPath) || !File.Exists(configPath))
            {
                return false;
            }

            return new FileInfo(configPath).Length > 0;
        }

        private static string ResolveDbServerDirectory(string[] args, string runtimeDirectory)
        {
            var dbServerDirectory = GetOptionValue(args, "--dbserver-dir", "--dbserver-directory", "--db-server-dir", "--db-server-directory");
            if (!string.IsNullOrWhiteSpace(dbServerDirectory))
            {
                return Path.GetFullPath(Path.Combine(runtimeDirectory, dbServerDirectory));
            }

            var defaultPath = Path.Combine(runtimeDirectory, "DBServer");
            return Directory.Exists(defaultPath) ? defaultPath : runtimeDirectory;
        }

        private static string ResolveConfigPath(string[] args, string dbServerDirectory)
        {
            var configPath = GetOptionValue(args, "--config", "--config-path");
            if (string.IsNullOrWhiteSpace(configPath))
            {
                configPath = Path.Combine(dbServerDirectory, "dbsvr.conf");
            }

            return Path.GetFullPath(Path.Combine(dbServerDirectory, configPath));
        }

        private static DbsDatabaseStartupOptions CreateDatabaseStartupOptions(string[] args, string dbServerDirectory)
        {
            return new DbsDatabaseStartupOptions
            {
                Provider = GetOptionValue(args, "--db-type", "--provider"),
                MySqlConnectionString = GetOptionValue(args, "--mysql-connection", "--mysql-connection-string"),
                SqliteConnectionString = GetOptionValue(args, "--sqlite-connection", "--sqlite-connection-string"),
                ActiveConnectionString = GetOptionValue(args, "--connection", "--connection-string"),
                BaseDirectory = dbServerDirectory
            };
        }

        private static bool HasArgument(string[] args, string name)
        {
            return args != null && args.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));
        }

        private static string? GetOptionValue(string[] args, params string[] names)
        {
            if (args == null || names == null || names.Length == 0)
            {
                return null;
            }

            for (var i = 0; i < args.Length; i++)
            {
                foreach (var name in names)
                {
                    if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    {
                        return i + 1 < args.Length ? args[i + 1] : null;
                    }

                    var prefix = name + "=";
                    if (args[i].StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        return args[i].Substring(prefix.Length);
                    }
                }
            }

            return null;
        }

        private static int GetOptionInt(string[] args, string name, int defaultValue)
        {
            var value = GetOptionValue(args, name);
            return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : defaultValue;
        }
    }
}
