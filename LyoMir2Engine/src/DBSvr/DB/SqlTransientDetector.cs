using System;
using System.IO;
using System.Net.Sockets;
using Microsoft.Data.Sqlite;
using MySqlConnector;
using SystemModule.Common;

namespace DBSvr
{
    internal static class SqlTransientDetector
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
                if (IsMySqlTransientNumber(mySqlException.Number))
                {
                    return true;
                }
            }

            return IsTransientMessage(exception.Message);
        }

        private static bool IsSqliteBusyOrLocked(int errorCode)
        {
            return errorCode == 5 ||   // SQLITE_BUSY
                   errorCode == 6 ||   // SQLITE_LOCKED
                   errorCode == 261 || // SQLITE_BUSY_RECOVERY
                   errorCode == 262 || // SQLITE_LOCKED_SHAREDCACHE
                   errorCode == 517;   // SQLITE_BUSY_SNAPSHOT
        }

        private static bool IsMySqlTransientNumber(int number)
        {
            return number == 1040 || // Too many connections
                   number == 1042 || // Unable to connect to host
                   number == 1043 || // Bad handshake
                   number == 1053 || // Server shutdown in progress
                   number == 1152 ||
                   number == 1153 ||
                   number == 1158 ||
                   number == 1159 ||
                   number == 1160 ||
                   number == 1161 ||
                   number == 1205 || // Lock wait timeout
                   number == 1213 || // Deadlock
                   number == 2002 ||
                   number == 2003 ||
                   number == 2006 || // MySQL server has gone away
                   number == 2013;   // Lost connection during query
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
