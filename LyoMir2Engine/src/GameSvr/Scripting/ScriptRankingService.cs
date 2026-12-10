using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class ScriptRankingService
    {
        private static readonly object ValidationSyncRoot = new object();
        private static DatabaseProviderKind? _validationProvider;
        private static string _validationConnectionString;
        private static IReadOnlyList<RankEntry>[] _rankSnapshots = CreateEmptyRankSnapshots();
        private static IReadOnlyList<RankEntry>[] _databaseRankSnapshots = CreateEmptyRankSnapshots();
        private static RankEntry[] _onlineRankEntries = Array.Empty<RankEntry>();

        internal const int LevelRank = 1;
        internal const int WarriorRank = 2;
        internal const int WizardRank = 3;
        internal const int TaoistRank = 4;

        internal sealed class RankEntry
        {
            public string Name;
            public int Level;
            public int Exp;
            public byte Job;
            public int RankNo;
        }

        internal static bool IsSupportedRankType(int rankType)
        {
            return rankType is LevelRank or WarriorRank or WizardRank or TaoistRank;
        }

        internal static void ConfigureForValidation(DatabaseProviderKind provider, string connectionString)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 47, "GameSvr/Scripting/ScriptRankingService.cs :: ValidationSyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _validationProvider = provider;
                    _validationConnectionString = connectionString;
                }
            }

            ClearPublishedRankSnapshots();
        }

        internal static void ResetValidationConfiguration()
        {
            var clearSqlitePools = false;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 47, "GameSvr/Scripting/ScriptRankingService.cs :: ValidationSyncRoot"))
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

            ClearPublishedRankSnapshots();
        }

        internal static bool TryGetRankNo(string playerName, int rankType, out int rankNo, out int level)
        {
            rankNo = 0;
            level = 0;
            if (string.IsNullOrWhiteSpace(playerName))
            {
                return false;
            }

            var ranks = SnapshotRank(rankType);
            for (var i = 0; i < ranks.Count; i++)
            {
                var entry = ranks[i];
                if (string.Equals(entry.Name, playerName, StringComparison.OrdinalIgnoreCase))
                {
                    rankNo = entry.RankNo;
                    level = entry.Level;
                    return true;
                }
            }

            return false;
        }

        internal static bool TryGetRankEntryByNo(int rankType, int rankNo, out RankEntry entry)
        {
            entry = null;
            if (rankNo <= 0)
            {
                return false;
            }

            var ranks = SnapshotRank(rankType);
            if (rankNo > ranks.Count)
            {
                return false;
            }

            entry = ranks[rankNo - 1];
            return true;
        }

        internal static IReadOnlyList<RankEntry> SnapshotRank(int rankType)
        {
            if (!IsSupportedRankType(rankType))
            {
                return Array.Empty<RankEntry>();
            }

            var snapshots = Volatile.Read(ref _rankSnapshots);
            return snapshots[rankType];
        }

        internal static void PublishOnlineSnapshot(IEnumerable<TPlayObject> players)
        {
            var entries = new List<RankEntry>();
            if (players != null)
            {
                foreach (var player in players)
                {
                    if (player?.m_Abil == null
                        || string.IsNullOrWhiteSpace(player.m_sCharName)
                        || player.m_boGhost)
                    {
                        continue;
                    }

                    entries.Add(new RankEntry
                    {
                        Name = player.m_sCharName.Trim(),
                        Level = player.m_Abil.Level,
                        Exp = player.m_Abil.Exp,
                        Job = player.m_btJob
                    });
                }
            }

            Volatile.Write(ref _onlineRankEntries, entries.ToArray());
        }

        internal static void RefreshRankSnapshots()
        {
            var onlineEntries = Volatile.Read(ref _onlineRankEntries);
            var previousDatabaseSnapshots = Volatile.Read(ref _databaseRankSnapshots);
            var nextDatabaseSnapshots = CreateEmptyRankSnapshots();
            var nextRankSnapshots = BuildRankSnapshots(
                onlineEntries,
                includeDatabase: true,
                previousDatabaseSnapshots,
                nextDatabaseSnapshots);
            Volatile.Write(ref _databaseRankSnapshots, nextDatabaseSnapshots);
            Volatile.Write(ref _rankSnapshots, nextRankSnapshots);
        }

        internal static void PublishRankSnapshotsForValidation(params RankEntry[] onlineEntries)
        {
            Volatile.Write(
                ref _rankSnapshots,
                BuildRankSnapshots(CloneEntries(onlineEntries), includeDatabase: false));
        }

        internal static void RefreshRankSnapshotsForValidation()
        {
            Volatile.Write(
                ref _rankSnapshots,
                BuildRankSnapshots(Volatile.Read(ref _onlineRankEntries), includeDatabase: false));
        }

        internal static void ClearPublishedRankSnapshots()
        {
            Volatile.Write(ref _onlineRankEntries, Array.Empty<RankEntry>());
            Volatile.Write(ref _databaseRankSnapshots, CreateEmptyRankSnapshots());
            Volatile.Write(ref _rankSnapshots, CreateEmptyRankSnapshots());
        }

        private static bool TrySnapshotDatabaseRank(int rankType, byte? jobFilter, out List<RankEntry> result)
        {
            result = new List<RankEntry>();
            try
            {
                if (!TryResolveSettings(out var provider, out var connectionString)
                    || string.IsNullOrWhiteSpace(connectionString))
                {
                    return false;
                }

                using var connection = Open(provider, connectionString);
                using var command = connection.CreateCommand();
                command.CommandText =
                    "SELECT " +
                    "C." + Q(provider, "FLD_CharName") + " AS FLD_CharName, " +
                    "C." + Q(provider, "FLD_Job") + " AS FLD_Job, " +
                    "COALESCE(A." + Q(provider, "FLD_Level") + ", C." + Q(provider, "FLD_Level") + ", 0) AS FLD_Level, " +
                    "COALESCE(A." + Q(provider, "FLD_Exp") + ", 0) AS FLD_Exp" +
                    " FROM " + Q(provider, "TBL_CHARACTER") + " C" +
                    " LEFT JOIN " + Q(provider, "TBL_CHARACTER_ABLITY") + " A" +
                    " ON A." + Q(provider, "FLD_PlayerId") + " = C." + Q(provider, "Id") +
                    " WHERE COALESCE(C." + Q(provider, "FLD_Deleted") + ", 0) = 0" +
                    " AND C." + Q(provider, "FLD_CharName") + " IS NOT NULL" +
                    " AND C." + Q(provider, "FLD_CharName") + " <> @EmptyName";
                GameDatabaseCommandUtil.AddParameter(command, "@EmptyName", string.Empty);
                if (jobFilter.HasValue)
                {
                    command.CommandText += " AND C." + Q(provider, "FLD_Job") + " = @Job";
                    GameDatabaseCommandUtil.AddParameter(command, "@Job", jobFilter.Value);
                }

                using var reader = GameDatabaseCommandUtil.ExecuteReader(command);
                while (reader.Read())
                {
                    var name = ReadString(reader, "FLD_CharName").Trim();
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        continue;
                    }

                    AddOrReplaceRankEntry(result, new RankEntry
                    {
                        Name = name,
                        Job = (byte)Math.Clamp(ReadInt(reader, "FLD_Job"), 0, byte.MaxValue),
                        Level = ReadInt(reader, "FLD_Level"),
                        Exp = ReadInt(reader, "FLD_Exp")
                    });
                }

                return true;
            }
            catch
            {
                result.Clear();
                return false;
            }
        }

        private static void MergeOnlineRankEntries(List<RankEntry> result, IEnumerable<RankEntry> entries, byte? jobFilter)
        {
            foreach (var entry in entries)
            {
                if (entry == null
                    || string.IsNullOrWhiteSpace(entry.Name)
                    || (jobFilter.HasValue && entry.Job != jobFilter.Value))
                {
                    continue;
                }

                AddOrReplaceRankEntry(result, CloneEntry(entry));
            }
        }

        private static void AddOrReplaceRankEntry(List<RankEntry> result, RankEntry entry)
        {
            for (var i = 0; i < result.Count; i++)
            {
                if (string.Equals(result[i].Name, entry.Name, StringComparison.OrdinalIgnoreCase))
                {
                    result[i] = entry;
                    return;
                }
            }

            result.Add(entry);
        }

        private static void SortAndAssignRankNo(List<RankEntry> result)
        {
            result.Sort(CompareRankEntries);
            for (var i = 0; i < result.Count; i++)
            {
                result[i].RankNo = i + 1;
            }
        }

        private static IReadOnlyList<RankEntry>[] BuildRankSnapshots(
            RankEntry[] onlineEntries,
            bool includeDatabase,
            IReadOnlyList<RankEntry>[] previousDatabaseSnapshots = null,
            IReadOnlyList<RankEntry>[] nextDatabaseSnapshots = null)
        {
            var snapshots = CreateEmptyRankSnapshots();
            for (var rankType = LevelRank; rankType <= TaoistRank; rankType++)
            {
                if (!TryGetJobFilter(rankType, out var jobFilter))
                {
                    continue;
                }

                var databaseEntries = Array.Empty<RankEntry>();
                if (includeDatabase)
                {
                    if (!TrySnapshotDatabaseRank(rankType, jobFilter, out var loadedDatabaseEntries))
                    {
                        loadedDatabaseEntries = previousDatabaseSnapshots?[rankType]
                            ?.Select(CloneEntry)
                            .ToList()
                            ?? new List<RankEntry>();
                    }

                    databaseEntries = loadedDatabaseEntries.ToArray();
                    if (nextDatabaseSnapshots != null)
                    {
                        nextDatabaseSnapshots[rankType] = databaseEntries;
                    }
                }

                var result = new List<RankEntry>(databaseEntries.Select(CloneEntry));
                MergeOnlineRankEntries(result, onlineEntries, jobFilter);
                SortAndAssignRankNo(result);
                snapshots[rankType] = result.ToArray();
            }

            return snapshots;
        }

        private static IReadOnlyList<RankEntry>[] CreateEmptyRankSnapshots()
        {
            var snapshots = new IReadOnlyList<RankEntry>[TaoistRank + 1];
            for (var i = 0; i < snapshots.Length; i++)
            {
                snapshots[i] = Array.Empty<RankEntry>();
            }

            return snapshots;
        }

        private static RankEntry[] CloneEntries(IEnumerable<RankEntry> entries)
        {
            return entries?.Where(entry => entry != null).Select(CloneEntry).ToArray()
                ?? Array.Empty<RankEntry>();
        }

        private static RankEntry CloneEntry(RankEntry entry)
        {
            return new RankEntry
            {
                Name = entry.Name,
                Level = entry.Level,
                Exp = entry.Exp,
                Job = entry.Job,
                RankNo = entry.RankNo
            };
        }

        private static int CompareRankEntries(RankEntry left, RankEntry right)
        {
            var compare = right.Level.CompareTo(left.Level);
            if (compare != 0)
            {
                return compare;
            }

            compare = right.Exp.CompareTo(left.Exp);
            if (compare != 0)
            {
                return compare;
            }

            return StringComparer.OrdinalIgnoreCase.Compare(left.Name, right.Name);
        }

        private static bool TryResolveSettings(out DatabaseProviderKind provider, out string connectionString)
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(ValidationSyncRoot, 47, "GameSvr/Scripting/ScriptRankingService.cs :: ValidationSyncRoot"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    if (_validationProvider.HasValue && !string.IsNullOrWhiteSpace(_validationConnectionString))
                    {
                        provider = _validationProvider.Value;
                        connectionString = _validationConnectionString;
                        return true;
                    }
                }
            }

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
                    out var sqliteFilePath);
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
            ScriptMainTickIsolation.RejectDatabaseIo("ScriptRankingService.Open");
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
                ? "\"" + name.Replace("\"", "\"\"") + "\""
                : "`" + name.Replace("`", "``") + "`";
        }

        private static int ReadInt(IDataRecord reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? 0 : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }

        private static string ReadString(IDataRecord reader, string name)
        {
            var value = reader[name];
            return value == null || value is DBNull ? string.Empty : Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty;
        }

        private static bool TryGetJobFilter(int rankType, out byte? jobFilter)
        {
            switch (rankType)
            {
                case LevelRank:
                    jobFilter = null;
                    return true;
                case WarriorRank:
                    jobFilter = M2Share.jWarr;
                    return true;
                case WizardRank:
                    jobFilter = M2Share.jWizard;
                    return true;
                case TaoistRank:
                    jobFilter = M2Share.jTaos;
                    return true;
                default:
                    jobFilter = null;
                    return false;
            }
        }
    }
}
