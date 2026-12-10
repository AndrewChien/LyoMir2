using System;
using System.Data;
using SystemModule.Common;

namespace LoginSvr
{
    internal static class LoginAccountSchemaInitializer
    {
        public static void EnsureSchema(IDbConnection connection)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            var provider = LoginDatabaseCommandUtil.GetProviderKind(connection);
            CreateAccountTable(connection, provider);
            CreateAccountIndexes(connection, provider);
        }

        private static void CreateAccountTable(IDbConnection connection, DatabaseProviderKind provider)
        {
            using var command = connection.CreateCommand();
            command.CommandText = provider == DatabaseProviderKind.Sqlite
                ? "CREATE TABLE IF NOT EXISTS TBL_ACCOUNT (" +
                  "Id INTEGER PRIMARY KEY AUTOINCREMENT, " +
                  "FLD_LOGINID TEXT, " +
                  "FLD_PASSWORD TEXT, " +
                  "FLD_USERNAME TEXT, " +
                  "FLD_CREATEDATE TEXT, " +
                  "FLD_LASTUPDATE TEXT, " +
                  "FLD_DELETED INTEGER DEFAULT 0, " +
                  "FLD_ERRORCOUNT INTEGER DEFAULT 0, " +
                  "FLD_ACTIONTICK INTEGER DEFAULT 0, " +
                  "FLD_SSNO TEXT, " +
                  "FLD_BIRTHDAY TEXT, " +
                  "FLD_PHONE TEXT, " +
                  "FLD_MOBILEPHONE TEXT, " +
                  "FLD_EMAIL TEXT, " +
                  "FLD_QUIZ1 TEXT, " +
                  "FLD_ANSWER1 TEXT, " +
                  "FLD_QUIZ2 TEXT, " +
                  "FLD_ANSWER2 TEXT)"
                : "CREATE TABLE IF NOT EXISTS TBL_ACCOUNT (" +
                  "Id INT NOT NULL AUTO_INCREMENT PRIMARY KEY, " +
                  "FLD_LOGINID VARCHAR(128), " +
                  "FLD_PASSWORD VARCHAR(128), " +
                  "FLD_USERNAME VARCHAR(128), " +
                  "FLD_CREATEDATE DATETIME NULL, " +
                  "FLD_LASTUPDATE DATETIME NULL, " +
                  "FLD_DELETED INT DEFAULT 0, " +
                  "FLD_ERRORCOUNT INT DEFAULT 0, " +
                  "FLD_ACTIONTICK INT DEFAULT 0, " +
                  "FLD_SSNO VARCHAR(64), " +
                  "FLD_BIRTHDAY VARCHAR(32), " +
                  "FLD_PHONE VARCHAR(64), " +
                  "FLD_MOBILEPHONE VARCHAR(64), " +
                  "FLD_EMAIL VARCHAR(128), " +
                  "FLD_QUIZ1 VARCHAR(255), " +
                  "FLD_ANSWER1 VARCHAR(255), " +
                  "FLD_QUIZ2 VARCHAR(255), " +
                  "FLD_ANSWER2 VARCHAR(255)) CHARACTER SET utf8mb4";
            LoginDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static void CreateAccountIndexes(IDbConnection connection, DatabaseProviderKind provider)
        {
            ExecuteIndex(
                connection,
                provider,
                "IX_TBL_ACCOUNT_LOGINID",
                "FLD_LOGINID",
                unique: false);
            ExecuteIndex(
                connection,
                provider,
                "IX_TBL_ACCOUNT_DELETED",
                "FLD_DELETED",
                unique: false);
        }

        private static void ExecuteIndex(
            IDbConnection connection,
            DatabaseProviderKind provider,
            string indexName,
            string columnName,
            bool unique)
        {
            using var command = connection.CreateCommand();
            if (provider == DatabaseProviderKind.Sqlite)
            {
                command.CommandText =
                    "CREATE " + (unique ? "UNIQUE " : string.Empty) +
                    "INDEX IF NOT EXISTS " + indexName +
                    " ON TBL_ACCOUNT (" + columnName + ")";
                LoginDatabaseCommandUtil.ExecuteNonQuery(command);
                return;
            }

            if (IndexExists(connection, indexName))
            {
                return;
            }

            command.CommandText =
                "CREATE " + (unique ? "UNIQUE " : string.Empty) +
                "INDEX " + indexName +
                " ON TBL_ACCOUNT (" + columnName + ")";
            LoginDatabaseCommandUtil.ExecuteNonQuery(command);
        }

        private static bool IndexExists(IDbConnection connection, string indexName)
        {
            using var command = connection.CreateCommand();
            command.CommandText =
                "SELECT COUNT(*) FROM INFORMATION_SCHEMA.STATISTICS " +
                "WHERE TABLE_SCHEMA = DATABASE() AND TABLE_NAME = 'TBL_ACCOUNT' AND INDEX_NAME = @IndexName";
            LoginDatabaseCommandUtil.AddParameter(command, "@IndexName", indexName);
            var scalar = LoginDatabaseCommandUtil.ExecuteScalar(command);
            return scalar != null && scalar != DBNull.Value && Convert.ToInt32(scalar) > 0;
        }
    }
}
