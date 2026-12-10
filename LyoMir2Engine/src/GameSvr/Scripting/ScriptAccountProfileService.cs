using System;
using System.Collections.Concurrent;
using System.Data;
using System.Globalization;
using GameSvr.Runtime;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class ScriptAccountProfileService
    {
        private const int CacheCapacity = 8192;
        private static readonly TimeSpan CacheLifetime = TimeSpan.FromMinutes(5);
        private static readonly BoundedLruCache<string, CacheEntry> Cache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<string, byte> Pending = new(StringComparer.OrdinalIgnoreCase);

        internal sealed class AccountProfile
        {
            public string UserName { get; set; } = string.Empty;
            public string Answer1 { get; set; } = string.Empty;
            public string Answer2 { get; set; } = string.Empty;
            public string BirthDay { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public string IdCard { get; set; } = string.Empty;
            public string MobilePhone { get; set; } = string.Empty;
            public string Password { get; set; } = string.Empty;
            public string Quiz1 { get; set; } = string.Empty;
            public string Quiz2 { get; set; } = string.Empty;
        }

        internal static bool TryLoad(string account, out AccountProfile profile)
        {
            profile = new AccountProfile();
            string key = NormalizeAccount(account);
            if (key.Length == 0)
            {
                return false;
            }

            if (Cache.TryGetValue(key, out CacheEntry cached) && cached.ExpiresAtTicks >= Environment.TickCount64)
            {
                profile = cached.Profile ?? new AccountProfile();
                return cached.Found;
            }

            Cache.Remove(key);
            if (ScriptMainTickIsolation.IsInWorldTick)
            {
                TryQueueRefresh(key);
                return false;
            }

            bool found = TryLoadCore(key, out profile, out _);
            Cache.Set(key, new CacheEntry(found, profile, Environment.TickCount64 + (long)CacheLifetime.TotalMilliseconds), CacheCapacity);
            return found;
        }

        internal static bool TryQueueRefresh(string account)
        {
            string key = NormalizeAccount(account);
            if (key.Length == 0 || !Pending.TryAdd(key, 0))
            {
                return key.Length > 0;
            }

            int payloadBytes = ScriptDatabaseRuntimeService.EstimateUtf8Payload(key, 256);
            bool accepted = M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "account-profile",
                key,
                payloadBytes,
                () =>
                {
                    bool found = TryLoadCore(key, out AccountProfile loaded, out string error);
                    return error.Length == 0
                        ? ScriptDatabaseWorkResult.Succeeded(new LoadResult(found, loaded))
                        : ScriptDatabaseWorkResult.Failed(error);
                },
                result => CompleteRefresh(key, result));
            if (!accepted)
            {
                Pending.TryRemove(key, out _);
            }

            return accepted;
        }

        private static bool TryLoadCore(string account, out AccountProfile profile, out string error)
        {
            profile = new AccountProfile();
            error = string.Empty;
            if (!TryResolveSettings(out var provider, out var connectionString))
            {
                error = "数据库配置不可用。";
                return false;
            }

            try
            {
                using var connection = Open(provider, connectionString);
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT " +
                    Q(provider, "FLD_USERNAME") + ", " +
                    Q(provider, "FLD_ANSWER1") + ", " +
                    Q(provider, "FLD_ANSWER2") + ", " +
                    Q(provider, "FLD_BIRTHDAY") + ", " +
                    Q(provider, "FLD_EMAIL") + ", " +
                    Q(provider, "FLD_SSNO") + ", " +
                    Q(provider, "FLD_MOBILEPHONE") + ", " +
                    Q(provider, "FLD_PASSWORD") + ", " +
                    Q(provider, "FLD_QUIZ1") + ", " +
                    Q(provider, "FLD_QUIZ2") +
                    " FROM " + Q(provider, "TBL_ACCOUNT") +
                    " WHERE LOWER(" + Q(provider, "FLD_LOGINID") + ")=LOWER(@Account)" +
                    " AND (" + Q(provider, "FLD_DELETED") + "=0 OR " + Q(provider, "FLD_DELETED") + " IS NULL)" +
                    " ORDER BY " + Q(provider, "Id") +
                    " LIMIT 1";
                GameDatabaseCommandUtil.AddParameter(command, "@Account", account.Trim());
                using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
                if (!reader.Read())
                {
                    return false;
                }

                profile.UserName = ReadString(reader, "FLD_USERNAME");
                profile.Answer1 = ReadString(reader, "FLD_ANSWER1");
                profile.Answer2 = ReadString(reader, "FLD_ANSWER2");
                profile.BirthDay = ReadString(reader, "FLD_BIRTHDAY");
                profile.Email = ReadString(reader, "FLD_EMAIL");
                profile.IdCard = ReadString(reader, "FLD_SSNO");
                profile.MobilePhone = ReadString(reader, "FLD_MOBILEPHONE");
                profile.Password = ReadString(reader, "FLD_PASSWORD");
                profile.Quiz1 = ReadString(reader, "FLD_QUIZ1");
                profile.Quiz2 = ReadString(reader, "FLD_QUIZ2");
                return true;
            }
            catch (Exception ex)
            {
                profile = new AccountProfile();
                error = ex.Message;
                return false;
            }
        }

        private static void CompleteRefresh(string key, ScriptDatabaseWorkResult result)
        {
            Pending.TryRemove(key, out _);
            if (!result.Success || result.Value is not LoadResult loaded)
            {
                return;
            }

            Cache.Set(
                key,
                new CacheEntry(loaded.Found, loaded.Profile, Environment.TickCount64 + (long)CacheLifetime.TotalMilliseconds),
                CacheCapacity);
        }

        private static string NormalizeAccount(string account) => (account ?? string.Empty).Trim();

        private static bool TryResolveSettings(out DatabaseProviderKind provider, out string connectionString)
        {
            provider = DatabaseProviderKind.Sqlite;
            connectionString = string.Empty;
            if (M2Share.g_Config == null)
            {
                return false;
            }

            provider = DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType);
            if (provider == DatabaseProviderKind.Sqlite)
            {
                connectionString = DatabaseConfig.ResolveSqliteConnectionString(
                    M2Share.g_Config.sSqliteConnctionString,
                    string.IsNullOrWhiteSpace(M2Share.sConfigPath) ? AppContext.BaseDirectory : M2Share.sConfigPath,
                    out _);
            }
            else
            {
                connectionString = DatabaseConfig.NormalizeMySqlConnectionString(
                    M2Share.g_Config.sConnctionString,
                    M2Share.g_Config.MySqlConnectionOptions);
            }

            return !string.IsNullOrWhiteSpace(connectionString);
        }

        private static IDbConnection Open(DatabaseProviderKind provider, string connectionString)
        {
            ScriptMainTickIsolation.RejectDatabaseIo("ScriptAccountProfileService.Open");
            IDbConnection connection = provider == DatabaseProviderKind.Sqlite
                ? new SqliteConnection(connectionString)
                : new MySqlConnection(DatabaseConfig.NormalizeMySqlConnectionString(connectionString));
            try
            {
                connection.Open();
                if (connection is SqliteConnection)
                {
                    using var pragma = connection.CreateCommand();
                    pragma.CommandText = DatabaseConfig.SqlitePragmas;
                    GameDatabaseCommandUtil.ExecuteNonQuery(pragma);
                }

                return connection;
            }
            catch
            {
                connection.Dispose();
                throw;
            }
        }

        private static string Q(DatabaseProviderKind provider, string name)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? "\"" + name.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
                : "`" + name.Replace("`", "``", StringComparison.Ordinal) + "`";
        }

        private static string ReadString(IDataRecord reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull
                ? string.Empty
                : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private sealed record CacheEntry(bool Found, AccountProfile Profile, long ExpiresAtTicks);

        private sealed record LoadResult(bool Found, AccountProfile Profile);
    }
}
