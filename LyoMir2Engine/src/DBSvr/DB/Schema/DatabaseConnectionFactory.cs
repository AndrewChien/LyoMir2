using System;
using System.Data;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace DBSvr.DB.Schema
{
    internal static class DatabaseConnectionFactory
    {
        public static IDbConnection CreateOpenConnection(DatabaseProviderKind provider, string connectionString)
        {
            IDbConnection connection = provider switch
            {
                DatabaseProviderKind.Sqlite => new SqliteConnection(connectionString),
                DatabaseProviderKind.MySql => new MySqlConnection(connectionString),
                _ => throw new ArgumentOutOfRangeException(nameof(provider), provider, null)
            };

            try
            {
                connection.Open();
            }
            catch (MySqlException ex) when (IsUnknownDatabase(ex))
            {
                connection.Dispose();
                var databaseName = GetMySqlDatabaseName(connectionString);
                if (string.IsNullOrWhiteSpace(databaseName))
                {
                    throw new InvalidOperationException("MySQL 连接串未配置 database，无法自动创建数据库。", ex);
                }

                CreateMySqlDatabase(connectionString, databaseName);
                connection = new MySqlConnection(connectionString);
                connection.Open();
            }
            catch
            {
                connection.Dispose();
                throw;
            }

            if (connection is SqliteConnection sqliteConnection)
            {
                SqliteDbUtil.ApplyPragmas(sqliteConnection);
            }

            return connection;
        }

        private static bool IsUnknownDatabase(MySqlException exception)
        {
            return exception.Number == 1049 ||
                   exception.Message.IndexOf("Unknown database", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   exception.InnerException is MySqlException inner && IsUnknownDatabase(inner);
        }

        private static string GetMySqlDatabaseName(string connectionString)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            return builder.Database;
        }

        private static void CreateMySqlDatabase(string connectionString, string databaseName)
        {
            var builder = new MySqlConnectionStringBuilder(connectionString)
            {
                Database = string.Empty
            };

            using var serverConnection = new MySqlConnection(builder.ConnectionString);
            serverConnection.Open();
            using var command = serverConnection.CreateCommand();
            command.CommandText = "CREATE DATABASE IF NOT EXISTS " + QuoteMySqlIdentifier(databaseName) +
                                  " CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";
            DatabaseCommandUtil.ExecuteNonQuery(command);
            DBShare.MainOutMessage("[数据库迁移] 已创建 MySQL 数据库: " + databaseName);
        }

        private static string QuoteMySqlIdentifier(string identifier)
        {
            if (string.IsNullOrWhiteSpace(identifier))
            {
                throw new ArgumentException("MySQL 数据库名不能为空。", nameof(identifier));
            }

            return "`" + identifier.Replace("`", "``") + "`";
        }
    }
}
