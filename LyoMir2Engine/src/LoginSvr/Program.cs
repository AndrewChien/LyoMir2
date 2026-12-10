using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySqlConnector;
using SystemModule.Common;

namespace LoginSvr
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            ApplyPendingSaveDrainPolicy(args, LogQueue.Instance.Enqueue);

            if (HasArgument(args, "--validate-db-resilience-and-exit"))
            {
                Environment.ExitCode = LoginDatabaseResilienceValidationScenarios.Validate(
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-empty-account-schema-and-exit"))
            {
                Environment.ExitCode = LoginDatabaseSchemaValidationScenarios.ValidateEmptyAccountSchema(
                    GetOptionValue(args, "--mysql-connection", "--mysql-connection-string", "--connection", "--connection-string"),
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-account-data-roundtrip-and-exit"))
            {
                var providerName = GetOptionValue(args, "--db-type", "--provider") ?? DatabaseConfig.DefaultProviderName;
                Environment.ExitCode = LoginDatabaseVerificationScenarios.ValidateAccountDataRoundtrip(
                    DatabaseConfig.ParseProvider(providerName),
                    GetOptionValue(args, "--mysql-connection", "--mysql-connection-string", "--connection", "--connection-string"),
                    GetOptionValue(args, "--sqlite-connection", "--sqlite-connection-string"),
                    GetOptionValue(args, "--temp-dir", "--temp-directory"),
                    Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-db-pending-drain-and-exit"))
            {
                Environment.ExitCode = LoginDatabasePendingSaveDrainValidationScenarios.Validate(Console.WriteLine);
                return;
            }

            if (HasArgument(args, "--validate-mysql-connection-options-and-exit"))
            {
                Environment.ExitCode = ValidateMySqlConnectionOptionsAndExit(args);
                return;
            }

            var configPath = GetOptionValue(args, "--config", "--config-path");
            if (!string.IsNullOrWhiteSpace(configPath))
            {
                ConfigManager.ResetInstanceForValidation(configPath);
            }

            var stopWhenFileExists = GetOptionValue(args, "--stop-when-file-exists", "--shutdown-when-file-exists");

            var builder = new HostBuilder()
                .ConfigureLogging(logging => logging.ClearProviders())
                .ConfigureServices((hostContext, services) =>
                {
                    services.AddSingleton<AppServer>();
                    services.AddHostedService<TimedService>();
                    services.AddHostedService<AppService>();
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

        private static bool HasArgument(string[] args, string name)
        {
            return args != null && args.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));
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

        private static int? GetOptionNullableInt(string[] args, params string[] names)
        {
            var value = GetOptionValue(args, names);
            return int.TryParse(value, out var parsed) && parsed >= 0 ? parsed : null;
        }

        private static int ValidateMySqlConnectionOptionsAndExit(string[] args)
        {
            var result = DatabaseConfigSelfTest.ValidateMySqlConnectionOptions();
            ValidateLoginConfigMySqlConnectionOptions(args, result);

            foreach (var line in result.Lines)
            {
                Console.WriteLine("[MySqlConnectionOptions] " + line);
            }

            Console.WriteLine("[MySqlConnectionOptions] 检查完成: errors=" + result.ErrorCount);
            return result.Success ? 0 : 1;
        }

        private static void ValidateLoginConfigMySqlConnectionOptions(string[] args, DatabaseConfigValidationResult result)
        {
            var tempRoot = GetOptionValue(args, "--temp-dir", "--temp-directory");
            var tempDirectory = Path.Combine(
                string.IsNullOrWhiteSpace(tempRoot) ? Path.GetTempPath() : tempRoot,
                "LyoMir2_LoginSvr_MySqlOptions_" + Guid.NewGuid().ToString("N"));

            try
            {
                Directory.CreateDirectory(tempDirectory);
                var configPath = Path.Combine(tempDirectory, "Logsrv.conf");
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

                ConfigManager.ResetInstanceForValidation(configPath);
                ConfigManager.Instance.LoadConfig();
                var config = ConfigManager.Instance.Config;

                if (config.DbType == "MySql")
                {
                    result.Ok("LoginSvr 配置 DbType=MySql。");
                }
                else
                {
                    result.Error("LoginSvr 配置 DbType 期望 MySql，实际 " + config.DbType);
                }

                var settings = DatabaseConfig.CreateSettings(
                    config.DbType,
                    config.ConnctionString,
                    config.SqliteConnctionString,
                    AppContext.BaseDirectory,
                    config.MySqlConnectionOptions);
                if (string.Equals(settings.ActiveConnectionString, settings.MySqlConnectionString, StringComparison.Ordinal))
                {
                    result.Ok("LoginSvr MySQL 模式激活连接串来自 MySQL。");
                }
                else
                {
                    result.Error("LoginSvr MySQL 模式激活连接串不正确。");
                }

                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Pooling", "False");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Minimum Pool Size", "3");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Maximum Pool Size", "3");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Connection Timeout", "9", "Connect Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Default Command Timeout", "19", "Command Timeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Keepalive", "29", "Keep Alive");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Connection Idle Timeout", "39", "ConnectionIdleTimeout");
                DatabaseConfigSelfTest.RequireConnectionStringValue(result, "LoginSvr配置", config.ConnctionString, "Connection LifeTime", "49", "Connection Lifetime");

                if (ConfigManager.Instance.ReadString("DataBase", DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey, "") == "39")
                {
                    result.Ok("LoginSvr 配置缓存写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "=39。");
                }
                else
                {
                    result.Error("LoginSvr 配置缓存未写回 " + DatabaseConfig.MySqlConnectionIdleTimeoutSecondsKey + "。");
                }

                var builder = new MySqlConnectionStringBuilder(config.ConnctionString);
                if (builder.ConnectionIdleTimeout == 39 && builder.ConnectionLifeTime == 49 && builder.Keepalive == 29)
                {
                    result.Ok("LoginSvr MySqlConnector 可解析空闲超时、生命周期与 KeepAlive。");
                }
                else
                {
                    result.Error("LoginSvr MySqlConnector 解析运行参数不符合预期。");
                }
            }
            catch (Exception ex)
            {
                result.Error("LoginSvr MySQL 连接参数配置自检异常: " + ex);
            }
            finally
            {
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

        private static void ApplyPendingSaveDrainPolicy(string[] args, Action<string> log)
        {
            var timeoutMs = GetOptionNullableInt(args, "--pending-save-drain-timeout-ms", "--shutdown-drain-timeout-ms");
            if (timeoutMs.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromMilliseconds(Math.Max(1, timeoutMs.Value)), log);
                return;
            }

            var timeoutSeconds = GetOptionNullableInt(args, "--pending-save-drain-timeout-seconds", "--shutdown-drain-timeout-seconds");
            if (timeoutSeconds.HasValue)
            {
                PendingSaveDrainPolicy.TrySetProcessTimeout(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds.Value)), log);
            }
        }
    }
}
