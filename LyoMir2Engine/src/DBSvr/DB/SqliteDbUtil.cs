using Microsoft.Data.Sqlite;
using System;
using SystemModule.Common;

namespace DBSvr
{
    internal static class SqliteDbUtil
    {
        public static int? BusyTimeoutOverrideMsForValidation { get; set; }

        public static void ApplyPragmas(SqliteConnection connection)
        {
            using (var busyTimeout = connection.CreateCommand())
            {
                busyTimeout.CommandText = "PRAGMA busy_timeout=" + Math.Max(1, BusyTimeoutOverrideMsForValidation ?? 5000) + ";";
                DatabaseCommandUtil.ExecuteNonQuery(busyTimeout);
            }

            using var pragma = connection.CreateCommand();
            pragma.CommandText = BusyTimeoutOverrideMsForValidation.HasValue
                ? "PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;"
                : "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL; PRAGMA foreign_keys=ON;";
            DatabaseCommandUtil.ExecuteNonQuery(pragma);
        }

        public static long GetLastInsertRowId(SqliteConnection connection)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT last_insert_rowid();";
            var scalar = DatabaseCommandUtil.ExecuteScalar(cmd);
            if (scalar == null || scalar is DBNull)
            {
                return 0;
            }
            return Convert.ToInt64(scalar);
        }
    }
}
