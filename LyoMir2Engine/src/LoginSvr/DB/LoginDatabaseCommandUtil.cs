using System;
using System.Data;
using System.Diagnostics;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace LoginSvr
{
    internal enum LoginSqlCommandKind
    {
        Execute = 1,
        Scalar = 2,
        Reader = 3
    }

    internal static class LoginDatabaseCommandUtil
    {
        public static int SlowCommandThresholdMs
        {
            get => LoginSqlCommandDiagnostics.SlowCommandThresholdMs;
            set => LoginSqlCommandDiagnostics.SlowCommandThresholdMs = value;
        }

        public static bool LogAllCommands
        {
            get => LoginSqlCommandDiagnostics.LogAllCommands;
            set => LoginSqlCommandDiagnostics.LogAllCommands = value;
        }

        public static IDbDataParameter AddParameter(IDbCommand command, string name, object value)
        {
            return DatabaseParameterUtil.AddParameter(command, name, value);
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
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return affectedRows;
            }
            catch (Exception ex)
            {
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Execute, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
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
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return value;
            }
            catch (Exception ex)
            {
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Scalar, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }

        public static IDataReader ExecuteReader(IDbCommand command)
        {
            if (command == null)
            {
                throw new ArgumentNullException(nameof(command));
            }

            var provider = GetProviderKind(command.Connection);
            var stopwatch = Stopwatch.StartNew();
            try
            {
                var reader = command.ExecuteReader();
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds);
                return reader;
            }
            catch (Exception ex)
            {
                LoginSqlCommandDiagnostics.Record(provider, LoginSqlCommandKind.Reader, command.CommandText, command.Parameters, stopwatch.ElapsedMilliseconds, ex);
                throw;
            }
        }
    }
}
