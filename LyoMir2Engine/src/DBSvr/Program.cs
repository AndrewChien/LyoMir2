using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DBSvr.DB.Schema;
using SystemModule.Common;
using AdminContracts;

namespace DBSvr
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            try
            {

                if (DbsDatabaseToolCompatibility.IsDatabaseToolCommand(args))
                {
                    DBShare.LogStructured(
                        StructuredLogSeverity.Error,
                        "Startup",
                        "Startup.DatabaseToolCommandRejected",
                        "请改用 DBMigrator.exe 执行当前参数；DBSvr 仅保留服务启动职责。");
                    Environment.ExitCode = 2;
                    return;
                }

            ValidationRuntimeOptions.ApplyPendingSaveDrainPolicy(args, DBShare.MainOutMessage);

            var databaseOptions = CreateDatabaseStartupOptions(args);
            var configManager = new ConfigManager(ResolveConfigPath(args));
            configManager.LoadConfig();
            databaseOptions.Apply();
            ValidationRuntimeOptions.ApplySqlOptions(args);
            PlayDataSaveBatchSizeRuntime.InitializeFromEnvironment();

            ApplySchemaMigration(DatabaseConfig.ParseProvider(DBShare.DbType), DBShare.DBConnection);
            ValidationRuntimeOptions.StartSqlBackgroundOptions();
            DBShare.EnsureInitialized();

            var stopWhenFileExists = GetOptionValue(args, "--stop-when-file-exists", "--shutdown-when-file-exists");
            var adminServerOptions = CreateAdminServerOptions(args);

                var builder = new HostBuilder()
                .ConfigureLogging(logging => logging.ClearProviders())
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddSingleton(configManager);
                    services.AddSingleton(databaseOptions);
                    AddDbsServices(services);
                    services.AddSingleton(adminServerOptions);
                    services.AddSingleton<DbsRuntimeTuningService>();
                    services.AddHostedService<TimedService>();
                    services.AddHostedService<AppService>();
                    if (adminServerOptions.Enabled)
                    {
                        services.AddHostedService<DbsAdminHostedService>();
                    }
                    if (!string.IsNullOrWhiteSpace(stopWhenFileExists))
                    {
                        services.AddSingleton(new ValidationShutdownOptions
                        {
                            StopWhenFileExists = stopWhenFileExists
                        });
                        services.AddHostedService<ValidationShutdownHostedService>();
                    }
                });

                await builder.RunConsoleAsync();
            }
            finally
            {
                DBShare.DisposeLogging();
            }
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

        private static string ResolveConfigPath(string[] args)
        {
            var configPath = GetOptionValue(args, "--config", "--config-path");
            return string.IsNullOrWhiteSpace(configPath)
                ? Path.Combine(AppContext.BaseDirectory, "dbsvr.conf")
                : Path.GetFullPath(configPath);
        }

        private static DbsDatabaseStartupOptions CreateDatabaseStartupOptions(string[] args)
        {
            return new DbsDatabaseStartupOptions
            {
                Provider = GetOptionValue(args, "--db-type", "--provider"),
                MySqlConnectionString = GetOptionValue(args, "--mysql-connection", "--mysql-connection-string"),
                SqliteConnectionString = GetOptionValue(args, "--sqlite-connection", "--sqlite-connection-string"),
                ActiveConnectionString = GetOptionValue(args, "--connection", "--connection-string"),
                BaseDirectory = AppContext.BaseDirectory
            };
        }

        private static string GetOptionValue(string[] args, params string[] names)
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

        private static DbsAdminServerOptions CreateAdminServerOptions(string[] args)
        {
            bool disabled = HasArgument(args, "--disable-admin-api", "--disable-db-admin-api");
            string token = GetOptionValue(args, "--admin-api-token", "--db-admin-api-token");
            string tokenFilePath = GetOptionValue(args, "--admin-api-token-file", "--db-admin-api-token-file");
            string url = GetOptionValue(args, "--admin-api-url", "--db-admin-api-url");
            if (!disabled && string.IsNullOrWhiteSpace(token) && string.IsNullOrWhiteSpace(tokenFilePath))
            {
                tokenFilePath = GameServerAdminApiTokenFile.ResolveDirectoryTokenFilePath(AppContext.BaseDirectory);
            }

            string resolvedToken = disabled
                ? string.Empty
                : GameServerAdminApiTokenFile.ResolveToken(token, tokenFilePath);
            return new DbsAdminServerOptions
            {
                Enabled = !disabled,
                Url = string.IsNullOrWhiteSpace(url) ? "http://127.0.0.1:18082" : url,
                Token = resolvedToken,
                TokenFilePath = tokenFilePath ?? string.Empty
            };
        }

        private static bool HasArgument(string[] args, params string[] names)
        {
            return args != null
                && names != null
                && args.Any(arg => names.Any(name => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase)));
        }
    }
}
