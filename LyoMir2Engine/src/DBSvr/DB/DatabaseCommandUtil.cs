using System;
using System.Data;
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace DBSvr
{
    internal static class DatabaseCommandUtil
    {
        public static long GetLastInsertId(IDbConnection connection, IDbTransaction transaction = null)
        {
            if (connection is SqliteConnection)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "SELECT last_insert_rowid();";
                var value = ExecuteScalar(command);
                return value == null || value is DBNull ? 0 : Convert.ToInt64(value);
            }

            if (connection is MySqlConnection)
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = "SELECT LAST_INSERT_ID();";
                var value = ExecuteScalar(command);
                return value == null || value is DBNull ? 0 : Convert.ToInt64(value);
            }

            throw new NotSupportedException("不支持的数据库连接类型: " + connection.GetType().FullName);
        }

        public static DatabaseProviderKind GetProviderKind(IDbConnection connection)
        {
            if (connection is SqliteConnection)
            {
                return DatabaseProviderKind.Sqlite;
            }

            if (connection is MySqlConnection)
            {
                return DatabaseProviderKind.MySql;
            }

            throw new NotSupportedException("不支持的数据库连接类型: " + connection.GetType().FullName);
        }

        public static int ExecuteNonQuery(IDbCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var affectedRows = command.ExecuteNonQuery();
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return affectedRows;
            }
            catch (Exception ex)
            {
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static IDataReader ExecuteReader(IDbCommand command)
        {
            return ExecuteReader(command, CommandBehavior.Default);
        }

        public static IDataReader ExecuteReader(IDbCommand command, CommandBehavior behavior)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var reader = command.ExecuteReader(behavior);
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return reader;
            }
            catch (Exception ex)
            {
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static object ExecuteScalar(IDbCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var value = command.ExecuteScalar();
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return value;
            }
            catch (Exception ex)
            {
                SqlCommandDiagnostics.Record(provider, SqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static IDbCommand CreateCommand(IDbConnection connection, string sql)
        {
            return CreateCommand(connection, null, sql);
        }

        public static IDbCommand CreateCommand(IDbConnection connection, IDbTransaction transaction, string sql)
        {
            if (connection == null)
            {
                throw new ArgumentNullException(nameof(connection));
            }

            var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql;
            return command;
        }

        public static IDbDataParameter AddParameter(IDbCommand command, string name, object value)
        {
            return DatabaseParameterUtil.AddParameter(command, name, value);
        }

        public static void AddParameters(IDbCommand command, params (string Name, object Value)[] parameters)
        {
            if (parameters == null)
            {
                return;
            }

            foreach (var parameter in parameters)
            {
                AddParameter(command, parameter.Name, parameter.Value);
            }
        }
    }
}
