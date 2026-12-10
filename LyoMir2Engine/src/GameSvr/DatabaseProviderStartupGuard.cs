using System;
using System.IO;
using System.Text;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    internal static class DatabaseProviderStartupGuard
    {
        public static void EnsureGameAndDbServerProvidersMatch(
            string gameProvider,
            string gameConfigPath,
            string expectedDbServerProvider = null)
        {
            var normalizedGameProvider = NormalizeProviderOrThrow("GameSvr", gameProvider, "Server.conf");
            if (!string.IsNullOrWhiteSpace(expectedDbServerProvider))
            {
                var normalizedExpectedProvider = NormalizeProviderOrThrow("DBSvr", expectedDbServerProvider, "command line");
                EnsureProvidersMatch(normalizedGameProvider, normalizedExpectedProvider, "命令行覆盖");
                return;
            }

            var dbServerConfigPath = ResolveDbServerConfigPath(gameConfigPath);
            if (!File.Exists(dbServerConfigPath))
            {
                M2Share.MainOutMessage("[数据库] 未找到 DBServer 配置，跳过 provider 一致性检查: " + dbServerConfigPath);
                return;
            }

            var dbServerProvider = ReadDbServerProvider(dbServerConfigPath);
            if (string.IsNullOrWhiteSpace(dbServerProvider))
            {
                M2Share.MainOutMessage("[数据库] DBServer 配置未声明 [DataBase] DbType，跳过 provider 一致性检查: " + dbServerConfigPath);
                return;
            }

            var normalizedDbServerProvider = NormalizeProviderOrThrow("DBSvr", dbServerProvider, dbServerConfigPath);
            EnsureProvidersMatch(normalizedGameProvider, normalizedDbServerProvider, dbServerConfigPath);
        }

        private static void EnsureProvidersMatch(string normalizedGameProvider, string normalizedDbServerProvider, string source)
        {
            if (!string.Equals(normalizedGameProvider, normalizedDbServerProvider, StringComparison.OrdinalIgnoreCase))
            {
                var message = "[数据库] GameSvr 与 DBSvr 的 DbType 不一致，已阻止启动。"
                    + " GameSvr=" + normalizedGameProvider
                    + " DBSvr=" + normalizedDbServerProvider
                    + " Source=" + source;
                WriteFatal(message);
                throw new InvalidOperationException(message);
            }

            M2Share.MainOutMessage("[数据库] GameSvr/DBSvr provider 一致: " + normalizedGameProvider);
        }

        private static string ResolveDbServerConfigPath(string gameConfigPath)
        {
            var basePath = string.IsNullOrWhiteSpace(gameConfigPath)
                ? AppContext.BaseDirectory
                : gameConfigPath;

            return Path.GetFullPath(Path.Combine(basePath, "..", "DBServer", "dbsvr.conf"));
        }

        private static string NormalizeProviderOrThrow(string serviceName, string provider, string source)
        {
            try
            {
                return DatabaseConfig.NormalizeProviderName(provider);
            }
            catch (Exception ex)
            {
                var message = "[数据库] " + serviceName + " DbType 配置无效，已阻止启动。"
                    + " DbType=" + (provider ?? string.Empty)
                    + " Source=" + source
                    + " Error=" + ex.Message;
                WriteFatal(message);
                throw new InvalidOperationException(message, ex);
            }
        }

        private static string ReadDbServerProvider(string configPath)
        {
            var currentSection = string.Empty;
            foreach (var rawLine in File.ReadLines(configPath, LegacyProtocolEncoding.Gb2312))
            {
                var line = rawLine?.Trim().TrimStart('\uFEFF');
                if (string.IsNullOrEmpty(line) || line.StartsWith(";", StringComparison.Ordinal))
                {
                    continue;
                }

                if (line.StartsWith("[", StringComparison.Ordinal) && line.Contains("]", StringComparison.Ordinal))
                {
                    var sectionEnd = line.IndexOf(']');
                    currentSection = sectionEnd > 1 ? line.Substring(1, sectionEnd - 1).Trim() : string.Empty;
                    continue;
                }

                if (!string.Equals(currentSection, "DataBase", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var commentIndex = line.IndexOf(";;", StringComparison.Ordinal);
                if (commentIndex >= 0)
                {
                    line = line.Substring(0, commentIndex).Trim();
                }

                var separatorIndex = line.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key = line.Substring(0, separatorIndex).Trim();
                if (!string.Equals(key, "DbType", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                return line.Substring(separatorIndex + 1).Trim();
            }

            return null;
        }

        private static void WriteFatal(string message)
        {
            var oldColor = Console.ForegroundColor;
            try
            {
                Console.ForegroundColor = ConsoleColor.Red;
                M2Share.MainOutMessage(message);
            }
            finally
            {
                Console.ForegroundColor = oldColor;
            }
        }
    }
}
