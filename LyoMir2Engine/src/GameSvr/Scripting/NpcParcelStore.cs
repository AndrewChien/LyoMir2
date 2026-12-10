using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class NpcParcelStore
    {
        private static readonly object ValidationSyncRoot = new object();
        private static DatabaseProviderKind? _validationProvider;
        private static string _validationConnectionString;

        internal static bool HasPersistenceTarget
        {
            get
            {
                if (HasValidationTarget)
                {
                    return true;
                }

                return M2Share.g_Config != null;
            }
        }

        internal static bool HasValidationTarget
        {
            get
            {
                using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 40, "GameSvr/Scripting/NpcParcelStore.cs :: ValidationSyncRoot"))
                {
                    lock (__lyoLockScope.Target)
                    {
                        __lyoLockScope.MarkAcquired();
                        return _validationProvider.HasValue && !string.IsNullOrWhiteSpace(_validationConnectionString);
                    }
                }
            }
        }

        internal static void ConfigureForValidation(DatabaseProviderKind provider, string connectionString)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 40, "GameSvr/Scripting/NpcParcelStore.cs :: ValidationSyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _validationProvider = provider;
                    _validationConnectionString = connectionString;
                }
            }
        }

        internal static void ResetValidationConfiguration()
        {
            var clearSqlitePools = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 40, "GameSvr/Scripting/NpcParcelStore.cs :: ValidationSyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    clearSqlitePools = _validationProvider == DatabaseProviderKind.Sqlite;
                    _validationProvider = null;
                    _validationConnectionString = null;
                }
            }

            if (clearSqlitePools)
            {
                SqliteConnection.ClearAllPools();
            }
        }

        internal static bool TrySave(NpcParcelRecord parcel, out int parcelId, out string message)
        {
            parcelId = 0;
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                EnsureSchema(connection, provider);
                using var command = connection.CreateCommand();
                command.CommandText =
                    "INSERT INTO " + Q(provider, "TBL_NPC_PARCEL") + " (" +
                    Q(provider, "FLD_SENDERNAME") + ", " +
                    Q(provider, "FLD_SENDERKEY") + ", " +
                    Q(provider, "FLD_RECEIVERNAME") + ", " +
                    Q(provider, "FLD_RECEIVERKEY") + ", " +
                    Q(provider, "FLD_GOLD") + ", " +
                    Q(provider, "FLD_COST") + ", " +
                    Q(provider, "FLD_STAMPED") + ", " +
                    Q(provider, "FLD_ITEMS") + ", " +
                    Q(provider, "FLD_CREATED_AT") + ") VALUES (" +
                    "@SenderName, @SenderKey, @ReceiverName, @ReceiverKey, @Gold, @Cost, @Stamped, @Items, " + CurrentTimestamp(provider) + ")";
                AddParameter(command, "@SenderName", parcel.SenderName);
                AddParameter(command, "@SenderKey", NormalizeKey(parcel.SenderName));
                AddParameter(command, "@ReceiverName", parcel.ReceiverName);
                AddParameter(command, "@ReceiverKey", NormalizeKey(parcel.ReceiverName));
                AddParameter(command, "@Gold", parcel.Gold);
                AddParameter(command, "@Cost", parcel.Cost);
                AddParameter(command, "@Stamped", parcel.Stamped ? 1 : 0);
                AddParameter(command, "@Items", SerializeItems(parcel.Items));
                GameDatabaseCommandUtil.ExecuteNonQuery(command);

                using var scalar = connection.CreateCommand();
                scalar.CommandText = provider == DatabaseProviderKind.Sqlite ? "SELECT last_insert_rowid();" : "SELECT LAST_INSERT_ID();";
                parcelId = Convert.ToInt32(GameDatabaseCommandUtil.ExecuteScalar(scalar), CultureInfo.InvariantCulture);
                return parcelId > 0;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryLoadPending(string receiverName, out List<NpcParcelRecord> parcels, out string message)
        {
            parcels = new List<NpcParcelRecord>();
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                EnsureSchema(connection, provider);
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT " +
                    Q(provider, "Id") + ", " +
                    Q(provider, "FLD_SENDERNAME") + ", " +
                    Q(provider, "FLD_RECEIVERNAME") + ", " +
                    Q(provider, "FLD_GOLD") + ", " +
                    Q(provider, "FLD_COST") + ", " +
                    Q(provider, "FLD_STAMPED") + ", " +
                    Q(provider, "FLD_ITEMS") + ", " +
                    Q(provider, "FLD_CREATED_AT") + " FROM " + Q(provider, "TBL_NPC_PARCEL") +
                    " WHERE " + Q(provider, "FLD_RECEIVERKEY") + " = @ReceiverKey ORDER BY " + Q(provider, "Id") +
                    " LIMIT 64";
                AddParameter(command, "@ReceiverKey", NormalizeKey(receiverName));
                using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
                while (reader.Read())
                {
                    parcels.Add(ReadParcel(reader));
                }

                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryQueryPending(string keyword, int take, out List<NpcParcelRecord> parcels, out int totalCount, out string message)
        {
            parcels = new List<NpcParcelRecord>();
            totalCount = 0;
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                EnsureSchema(connection, provider);
                var normalizedKeyword = NormalizeKey(keyword);
                var whereClause = string.IsNullOrWhiteSpace(normalizedKeyword)
                    ? string.Empty
                    : " WHERE ("
                      + Q(provider, "FLD_SENDERKEY") + " LIKE @Keyword"
                      + " OR " + Q(provider, "FLD_RECEIVERKEY") + " LIKE @Keyword"
                      + " OR UPPER(" + Q(provider, "FLD_ITEMS") + ") LIKE @Keyword)";

                using (var countCommand = connection.CreateCommand())
                {
                    countCommand.CommandText = "SELECT COUNT(*) FROM " + Q(provider, "TBL_NPC_PARCEL") + whereClause;
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        AddParameter(countCommand, "@Keyword", "%" + normalizedKeyword + "%");
                    }

                    var countValue = GameDatabaseCommandUtil.ExecuteScalar(countCommand);
                    totalCount = countValue == null || countValue is DBNull
                        ? 0
                        : Convert.ToInt32(countValue, CultureInfo.InvariantCulture);
                }

                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT " +
                    Q(provider, "Id") + ", " +
                    Q(provider, "FLD_SENDERNAME") + ", " +
                    Q(provider, "FLD_RECEIVERNAME") + ", " +
                    Q(provider, "FLD_GOLD") + ", " +
                    Q(provider, "FLD_COST") + ", " +
                    Q(provider, "FLD_STAMPED") + ", " +
                    Q(provider, "FLD_ITEMS") + ", " +
                    Q(provider, "FLD_CREATED_AT") +
                    " FROM " + Q(provider, "TBL_NPC_PARCEL") +
                    whereClause +
                    " ORDER BY " + Q(provider, "FLD_CREATED_AT") + " DESC, " + Q(provider, "Id") + " DESC" +
                    " LIMIT @Take";
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    AddParameter(command, "@Keyword", "%" + normalizedKeyword + "%");
                }

                AddParameter(command, "@Take", Math.Clamp(take, 1, 500));
                using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
                while (reader.Read())
                {
                    parcels.Add(ReadParcel(reader));
                }

                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryDescribePersistenceTarget(out bool available, out string providerName, out string target, out string message)
        {
            available = false;
            providerName = string.Empty;
            target = string.Empty;
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                available = true;
                providerName = provider == DatabaseProviderKind.Sqlite ? "SQLite" : "MySQL";
                target = DescribeConnectionTarget(provider, connectionString);
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryFindCharacter(string characterName, out bool exists, out string storedCharacterName, out string account, out string message)
        {
            exists = false;
            storedCharacterName = string.Empty;
            account = string.Empty;
            message = string.Empty;
            try
            {
                if (string.IsNullOrWhiteSpace(characterName))
                {
                    message = "收件角色不能为空。";
                    return true;
                }

                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT " +
                    Q(provider, "FLD_CharName") + ", " +
                    Q(provider, "FLD_LoginID") +
                    " FROM " + Q(provider, "TBL_CHARACTER") +
                    " WHERE UPPER(" + Q(provider, "FLD_CharName") + ") = @CharacterKey" +
                    " AND IFNULL(" + Q(provider, "FLD_Deleted") + ", 0) = 0" +
                    " LIMIT 1";
                AddParameter(command, "@CharacterKey", NormalizeKey(characterName));
                using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
                if (!reader.Read())
                {
                    return true;
                }

                exists = true;
                storedCharacterName = ReadString(reader, "FLD_CharName");
                account = ReadString(reader, "FLD_LoginID");
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryDelete(int parcelId, out string message)
        {
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                EnsureSchema(connection, provider);
                using var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM " + Q(provider, "TBL_NPC_PARCEL") + " WHERE " + Q(provider, "Id") + " = @Id";
                AddParameter(command, "@Id", parcelId);
                return GameDatabaseCommandUtil.ExecuteNonQuery(command) > 0;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        internal static bool TryClearAll(out string message)
        {
            message = string.Empty;
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString, out message))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                EnsureSchema(connection, provider);
                using var command = connection.CreateCommand();
                command.CommandText = "DELETE FROM " + Q(provider, "TBL_NPC_PARCEL");
                GameDatabaseCommandUtil.ExecuteNonQuery(command);
                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private static bool TryResolveSettings(out DatabaseProviderKind provider, out string connectionString, out string message)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 40, "GameSvr/Scripting/NpcParcelStore.cs :: ValidationSyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_validationProvider.HasValue && !string.IsNullOrWhiteSpace(_validationConnectionString))
                    {
                        provider = _validationProvider.Value;
                        connectionString = _validationConnectionString;
                        message = string.Empty;
                        return true;
                    }
                }
            }

            provider = DatabaseProviderKind.Sqlite;
            connectionString = string.Empty;
            message = string.Empty;
            if (M2Share.g_Config == null)
            {
                return false;
            }

            try
            {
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

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    message = "NPC 邮件数据库连接字符串为空。";
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                message = ex.Message;
                return false;
            }
        }

        private static IDbConnection Open(DatabaseProviderKind provider, string connectionString)
        {
            ScriptMainTickIsolation.RejectDatabaseIo("NpcParcelStore.Open");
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

        private static void EnsureSchema(IDbConnection connection, DatabaseProviderKind provider)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = provider == DatabaseProviderKind.Sqlite
                    ? "CREATE TABLE IF NOT EXISTS " + Q(provider, "TBL_NPC_PARCEL") + " (" +
                      Q(provider, "Id") + " INTEGER PRIMARY KEY AUTOINCREMENT, " +
                      Q(provider, "FLD_SENDERNAME") + " TEXT, " +
                      Q(provider, "FLD_SENDERKEY") + " TEXT, " +
                      Q(provider, "FLD_RECEIVERNAME") + " TEXT, " +
                      Q(provider, "FLD_RECEIVERKEY") + " TEXT, " +
                      Q(provider, "FLD_GOLD") + " INTEGER DEFAULT 0, " +
                      Q(provider, "FLD_COST") + " INTEGER DEFAULT 0, " +
                      Q(provider, "FLD_STAMPED") + " INTEGER DEFAULT 0, " +
                      Q(provider, "FLD_ITEMS") + " TEXT, " +
                      Q(provider, "FLD_CREATED_AT") + " TEXT DEFAULT CURRENT_TIMESTAMP)"
                    : "CREATE TABLE IF NOT EXISTS " + Q(provider, "TBL_NPC_PARCEL") + " (" +
                      Q(provider, "Id") + " INT NOT NULL AUTO_INCREMENT PRIMARY KEY, " +
                      Q(provider, "FLD_SENDERNAME") + " TEXT, " +
                      Q(provider, "FLD_SENDERKEY") + " TEXT, " +
                      Q(provider, "FLD_RECEIVERNAME") + " TEXT, " +
                      Q(provider, "FLD_RECEIVERKEY") + " TEXT, " +
                      Q(provider, "FLD_GOLD") + " INT DEFAULT 0, " +
                      Q(provider, "FLD_COST") + " INT DEFAULT 0, " +
                      Q(provider, "FLD_STAMPED") + " INT DEFAULT 0, " +
                      Q(provider, "FLD_ITEMS") + " TEXT, " +
                      Q(provider, "FLD_CREATED_AT") + " DATETIME DEFAULT CURRENT_TIMESTAMP)";
                GameDatabaseCommandUtil.ExecuteNonQuery(command);
            }

            EnsureIndex(connection, provider, "IX_TBL_NPC_PARCEL_RECEIVER", "FLD_RECEIVERKEY");
            EnsureIndex(connection, provider, "IX_TBL_NPC_PARCEL_CREATED", "FLD_CREATED_AT");
        }

        private static void EnsureIndex(IDbConnection connection, DatabaseProviderKind provider, string indexName, string columnName)
        {
            if (provider == DatabaseProviderKind.MySql && MySqlIndexExists(connection, "TBL_NPC_PARCEL", indexName))
            {
                return;
            }

            using var command = connection.CreateCommand();
            var ifNotExists = provider == DatabaseProviderKind.Sqlite ? "IF NOT EXISTS " : string.Empty;
            var column = Q(provider, columnName);
            if (provider == DatabaseProviderKind.MySql && string.Equals(columnName, "FLD_RECEIVERKEY", StringComparison.OrdinalIgnoreCase))
            {
                column += "(64)";
            }

            command.CommandText = "CREATE INDEX " + ifNotExists + Q(provider, indexName) +
                " ON " + Q(provider, "TBL_NPC_PARCEL") + " (" + column + ")";
            GameDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static bool MySqlIndexExists(IDbConnection connection, string tableName, string indexName)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = @TableName AND INDEX_NAME = @IndexName";
            AddParameter(command, "@TableName", tableName);
            AddParameter(command, "@IndexName", indexName);
            var value = GameDatabaseCommandUtil.ExecuteScalar(command);
            return value != null && value is not DBNull && Convert.ToInt32(value, CultureInfo.InvariantCulture) > 0;
        }

        private static NpcParcelRecord ReadParcel(IDataRecord reader)
        {
            return new NpcParcelRecord
            {
                ParcelId = ReadInt(reader, "Id"),
                SenderName = ReadString(reader, "FLD_SENDERNAME"),
                ReceiverName = ReadString(reader, "FLD_RECEIVERNAME"),
                Gold = ReadUInt(reader, "FLD_GOLD"),
                Cost = ReadUInt(reader, "FLD_COST"),
                Stamped = ReadInt(reader, "FLD_STAMPED") != 0,
                Items = DeserializeItems(ReadString(reader, "FLD_ITEMS")),
                CreatedTick = 0,
                CreatedAtUtc = ReadDateTimeOffset(reader, "FLD_CREATED_AT")
            };
        }

        private static string SerializeItems(IReadOnlyList<TUserItem> items)
        {
            return GameSvr.SellOffSnapshotJson.SerializeUserItems((items ?? Array.Empty<TUserItem>()).ToArray());
        }

        private static List<TUserItem> DeserializeItems(string json)
        {
            return GameSvr.SellOffSnapshotJson.DeserializeUserItems(json)
                .Where(item => item != null && item.wIndex > 0 && item.MakeIndex > 0)
                .Select(CloneItem)
                .ToList();
        }

        private static TUserItem CloneItem(TUserItem source)
        {
            return new TUserItem(source);
        }

        private static int ReadInt(IDataRecord reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static uint ReadUInt(IDataRecord reader, string name)
        {
            var value = reader[name];
            if (value == null || value is DBNull)
            {
                return 0;
            }

            var parsed = Convert.ToUInt64(value, CultureInfo.InvariantCulture);
            return parsed > uint.MaxValue ? uint.MaxValue : (uint)parsed;
        }

        private static string ReadString(IDataRecord reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static DateTimeOffset? ReadDateTimeOffset(IDataRecord reader, string name)
        {
            var value = reader[name];
            if (value == null || value is DBNull)
            {
                return null;
            }

            if (value is DateTimeOffset dateTimeOffset)
            {
                return dateTimeOffset;
            }

            if (value is DateTime dateTime)
            {
                return dateTime.Kind == DateTimeKind.Unspecified
                    ? new DateTimeOffset(DateTime.SpecifyKind(dateTime, DateTimeKind.Utc))
                    : new DateTimeOffset(dateTime.ToUniversalTime());
            }

            var text = Convert.ToString(value, CultureInfo.InvariantCulture);
            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            return DateTimeOffset.TryParse(
                text,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var parsed)
                ? parsed
                : null;
        }

        private static void AddParameter(IDbCommand command, string name, object value)
        {
            GameDatabaseCommandUtil.AddParameter(command, name, value);
        }

        private static string NormalizeKey(string value)
        {
            return (value ?? string.Empty).Trim().ToUpperInvariant();
        }

        private static string CurrentTimestamp(DatabaseProviderKind provider)
        {
            return provider == DatabaseProviderKind.Sqlite ? "CURRENT_TIMESTAMP" : "CURRENT_TIMESTAMP";
        }

        private static string DescribeConnectionTarget(DatabaseProviderKind provider, string connectionString)
        {
            if (provider == DatabaseProviderKind.Sqlite)
            {
                var builder = new SqliteConnectionStringBuilder(connectionString);
                return string.IsNullOrWhiteSpace(builder.DataSource) ? "Mir2.db" : builder.DataSource;
            }

            var normalized = DatabaseConfig.NormalizeMySqlConnectionString(connectionString);
            var builderMySql = new MySqlConnectionStringBuilder(normalized);
            var host = string.IsNullOrWhiteSpace(builderMySql.Server) ? "localhost" : builderMySql.Server;
            var database = string.IsNullOrWhiteSpace(builderMySql.Database) ? "Mir2" : builderMySql.Database;
            return host + "/" + database;
        }

        private static string Q(DatabaseProviderKind provider, string identifier)
        {
            return provider == DatabaseProviderKind.Sqlite
                ? "\"" + identifier.Replace("\"", "\"\"") + "\""
                : "`" + identifier.Replace("`", "``") + "`";
        }
    }
}
