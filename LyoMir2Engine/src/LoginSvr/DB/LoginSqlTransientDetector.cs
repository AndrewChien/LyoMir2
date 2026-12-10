using System;
using System.IO;
using System.Net.Sockets;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace LoginSvr
{
    internal static class LoginSqlTransientDetector
    {
        public static bool IsTransient(DatabaseProviderKind provider, Exception exception)
        {
            if (exception == null)
            {
                return false;
            }

            if (exception is AggregateException aggregateException)
            {
                foreach (var innerException in aggregateException.InnerExceptions)
                {
                    if (IsTransient(provider, innerException))
                    {
                        return true;
                    }
                }
            }

            for (var current = exception; current != null; current = current.InnerException)
            {
                if (IsKnownTransient(provider, current))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsKnownTransient(DatabaseProviderKind provider, Exception exception)
        {
            if (exception is TimeoutException ||
                exception is IOException ||
                exception is SocketException)
            {
                return true;
            }

            if (provider == DatabaseProviderKind.Sqlite && exception is SqliteException sqliteException)
            {
                return IsSqliteBusyOrLocked(sqliteException.SqliteErrorCode) ||
                       IsSqliteBusyOrLocked(sqliteException.SqliteExtendedErrorCode);
            }

            if (provider == DatabaseProviderKind.MySql && exception is MySqlException mySqlException)
            {
                return IsMySqlTransientNumber(mySqlException.Number);
            }

            return IsTransientMessage(exception.Message);
        }

        private static bool IsSqliteBusyOrLocked(int errorCode)
        {
            return errorCode == 5 ||
                   errorCode == 6 ||
                   errorCode == 261 ||
                   errorCode == 262 ||
                   errorCode == 517;
        }

        private static bool IsMySqlTransientNumber(int number)
        {
            return number == 1040 ||
                   number == 1042 ||
                   number == 1043 ||
                   number == 1053 ||
                   number == 1152 ||
                   number == 1153 ||
                   number == 1158 ||
                   number == 1159 ||
                   number == 1160 ||
                   number == 1161 ||
                   number == 1205 ||
                   number == 1213 ||
                   number == 2002 ||
                   number == 2003 ||
                   number == 2006 ||
                   number == 2013;
        }

        private static bool IsTransientMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return false;
            }

            return message.IndexOf("database is locked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("database is busy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("busy", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("locked", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("timed out", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("deadlock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("lock wait timeout", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("connection lost", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("lost connection", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("server has gone away", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("unable to connect", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("can't connect", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   message.IndexOf("too many connections", StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
