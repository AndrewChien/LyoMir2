using System.Data;
using GameSvr.Runtime;
using SystemModule.Common;

namespace GameSvr.Scripting
{
    internal static class ScriptSqlExecutor
    {
        private const int MaximumSqlBytes = 64 * 1024;

        internal readonly record struct ScalarTarget(
            string PlayerName,
            int PlayerObjectId,
            int PlayerSessionId,
            int NpcObjectId,
            string TargetVariable,
            bool KeepString);

        public static bool TryQueryScalar(string sql, out object value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(sql))
            {
                return false;
            }
            if (ScriptMainTickIsolation.IsInWorldTick)
            {
                ScriptMainTickIsolationMetrics.RecordDatabaseIoRejected();
                return false;
            }

            ScriptDatabaseWorkResult result = ExecuteScalarCore(sql);
            if (!result.Success)
            {
                return false;
            }

            value = result.Value;
            return true;
        }

        internal static bool TryQueueScalar(string sql, in ScalarTarget target)
        {
            int payloadBytes = ScriptDatabaseRuntimeService.EstimateUtf8Payload(sql, 256)
                + ScriptDatabaseRuntimeService.EstimateUtf8Payload(target.PlayerName, 0)
                + ScriptDatabaseRuntimeService.EstimateUtf8Payload(target.TargetVariable, 0);
            if (!IsValidSqlPayload(sql, payloadBytes))
            {
                return false;
            }

            string detachedSql = sql;
            ScalarTarget detachedTarget = target with
            {
                PlayerName = target.PlayerName ?? string.Empty,
                TargetVariable = target.TargetVariable ?? string.Empty
            };
            return M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                "npc-sql-query",
                detachedTarget.PlayerName + '/' + detachedTarget.TargetVariable,
                payloadBytes,
                () => ExecuteScalarCore(detachedSql),
                result => CompleteScalar(detachedTarget, result));
        }

        public static bool ExecuteNonQuery(string sql, out int affectedRows)
        {
            affectedRows = 0;
            if (string.IsNullOrWhiteSpace(sql))
            {
                return false;
            }

            int payloadBytes = ScriptDatabaseRuntimeService.EstimateUtf8Payload(sql);
            if (!IsValidSqlPayload(sql, payloadBytes))
            {
                return false;
            }

            if (ScriptMainTickIsolation.IsInWorldTick)
            {
                string detachedSql = sql;
                return M2Share.RuntimeServices.ScriptDatabase.TryEnqueue(
                    "npc-sql-write",
                    "legacy-script-write",
                    payloadBytes,
                    () => ExecuteNonQueryCore(detachedSql));
            }

            ScriptDatabaseWorkResult result = ExecuteNonQueryCore(sql);
            affectedRows = result.Success && result.Value is int rows ? rows : 0;
            return result.Success;
        }

        private static ScriptDatabaseWorkResult ExecuteScalarCore(string sql)
        {
            try
            {
                var provider = DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType);
                using var connection = OpenConnection(provider);
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                return ScriptDatabaseWorkResult.Succeeded(GameDatabaseCommandUtil.ExecuteScalar(command));
            }
            catch (Exception ex)
            {
                return ScriptDatabaseWorkResult.Failed(ex.Message);
            }
        }

        private static ScriptDatabaseWorkResult ExecuteNonQueryCore(string sql)
        {
            try
            {
                var provider = DatabaseConfig.ParseProvider(M2Share.g_Config.sDBType);
                using var connection = OpenConnection(provider);
                using var command = connection.CreateCommand();
                command.CommandText = sql;
                return ScriptDatabaseWorkResult.Succeeded(GameDatabaseCommandUtil.ExecuteNonQuery(command));
            }
            catch (Exception ex)
            {
                return ScriptDatabaseWorkResult.Failed(ex.Message);
            }
        }

        private static void CompleteScalar(in ScalarTarget target, ScriptDatabaseWorkResult result)
        {
            if (!result.Success)
            {
                return;
            }

            UserEngine userEngine = M2Share.UserEngine;
            TPlayObject player = userEngine?.GetPlayObject(target.PlayerName);
            if (player == null
                || player.ObjectId != target.PlayerObjectId
                || player.m_nSessionID != target.PlayerSessionId)
            {
                return;
            }

            if (userEngine.FindMerchant(target.NpcObjectId) is NormNpc npc)
            {
                npc.ApplyQueuedScriptSqlResult(player, target.TargetVariable, result.Value, target.KeepString);
            }
        }

        private static bool IsValidSqlPayload(string sql, int payloadBytes)
        {
            return !string.IsNullOrWhiteSpace(sql)
                && payloadBytes > 0
                && payloadBytes <= MaximumSqlBytes;
        }

        private static IDbConnection OpenConnection(DatabaseProviderKind provider)
        {
            ScriptMainTickIsolation.RejectDatabaseIo("ScriptSqlExecutor.OpenConnection");
            var connectionString = provider == DatabaseProviderKind.Sqlite
                ? M2Share.g_Config.sSqliteConnctionString
                : M2Share.g_Config.sConnctionString;
            IDbConnection connection = provider == DatabaseProviderKind.Sqlite
                ? new Microsoft.Data.Sqlite.SqliteConnection(connectionString)
                : new MySqlConnector.MySqlConnection(connectionString);
            connection.Open();
            if (connection is Microsoft.Data.Sqlite.SqliteConnection)
            {
                using var pragma = connection.CreateCommand();
                pragma.CommandText = DatabaseConfig.SqlitePragmas;
                GameDatabaseCommandUtil.ExecuteNonQuery(pragma);
            }

            return connection;
        }
    }
}
