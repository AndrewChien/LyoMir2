using System;
using System.Data;
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using GameSvr.Scripting;
using SystemModule.Common;

namespace GameSvr
{
    internal static class GameDatabaseCommandUtil
    {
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
            ScriptMainTickIsolation.RejectDatabaseIo(nameof(ExecuteNonQuery));
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var affectedRows = command.ExecuteNonQuery();
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return affectedRows;
            }
            catch (Exception ex)
            {
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static object ExecuteScalar(IDbCommand command)
        {
            ScriptMainTickIsolation.RejectDatabaseIo(nameof(ExecuteScalar));
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var value = command.ExecuteScalar();
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return value;
            }
            catch (Exception ex)
            {
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static IDataReader ExecuteReader(IDbCommand command)
        {
            ScriptMainTickIsolation.RejectDatabaseIo(nameof(ExecuteReader));
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var reader = command.ExecuteReader();
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return reader;
            }
            catch (Exception ex)
            {
                GameSqlCommandDiagnostics.Record(provider, GameSqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static IDbDataParameter AddParameter(IDbCommand command, string name, object value)
        {
            return DatabaseParameterUtil.AddParameter(command, name, value);
        }
    }
}
