using System;
using System.Data;
using System.Linq;
using SystemModule.Common;

namespace DBSvr
{
    internal enum SqlCommandKind
    {
        Execute = 1,
        Scalar = 2,
        Reader = 3
    }

    internal sealed class SqlCommandStatsSnapshot
    {
        public long TotalCommands { get; init; }

        public long TotalDurationMs { get; init; }

        public long SlowCommands { get; init; }

        public long SlowDurationMs { get; init; }

        public long ErrorCommands { get; init; }
    }

    internal sealed class SqlCommandStats
    {
        private const int TotalCommandsIndex = 0;
        private const int TotalDurationMsIndex = 1;
        private const int SlowCommandsIndex = 2;
        private const int SlowDurationMsIndex = 3;
        private const int ErrorCommandsIndex = 4;
        private readonly StripedLongCounterSet _counters = new StripedLongCounterSet(5);

        public void Record(long durationMs, bool slow, bool error)
        {
            _counters.Increment(TotalCommandsIndex);
            _counters.Add(TotalDurationMsIndex, durationMs);

            if (slow)
            {
                _counters.Increment(SlowCommandsIndex);
                _counters.Add(SlowDurationMsIndex, durationMs);
            }

            if (error)
            {
                _counters.Increment(ErrorCommandsIndex);
            }
        }

        public SqlCommandStatsSnapshot Snapshot()
        {
            return new SqlCommandStatsSnapshot
            {
                TotalCommands = _counters.Read(TotalCommandsIndex),
                TotalDurationMs = _counters.Read(TotalDurationMsIndex),
                SlowCommands = _counters.Read(SlowCommandsIndex),
                SlowDurationMs = _counters.Read(SlowDurationMsIndex),
                ErrorCommands = _counters.Read(ErrorCommandsIndex)
            };
        }
    }

    internal static class SqlCommandDiagnostics
    {
        public static int SlowCommandThresholdMs { get; set; } = 200;

        public static bool LogAllCommands { get; set; }

        public static SqlCommandStats Stats { get; } = new SqlCommandStats();

        public static void Record(
            DatabaseProviderKind provider,
            SqlCommandKind kind,
            string sql,
            IDataParameterCollection parameters,
            long durationMs,
            Exception exception = null)
        {
            var slowThreshold = SlowCommandThresholdMs <= 0 ? 200 : SlowCommandThresholdMs;
            var slow = durationMs >= slowThreshold;
            var error = exception != null;
            Stats.Record(durationMs, slow, error);

            if (!LogAllCommands && !slow && !error)
            {
                return;
            }

            var sqlText = NormalizeSql(sql, 600);
            var parameterNames = GetParameterNames(parameters);
            var parameterText = parameterNames.Length == 0 ? string.Empty : string.Join(", ", parameterNames);

            if (error)
            {
                DBShare.LogStructured(
                    StructuredLogSeverity.Error,
                    "Database.Sql",
                    "Sql.CommandFailed",
                    exception.Message,
                    CreateFields(provider, kind, durationMs, parameterText, sqlText, exception));
                return;
            }

            if (slow)
            {
                DBShare.LogStructured(
                    StructuredLogSeverity.Warning,
                    "Database.Sql",
                    "Sql.SlowCommand",
                    CreateSlowCommandMessage(provider, kind, durationMs, slowThreshold, sqlText),
                    CreateFields(provider, kind, durationMs, parameterText, sqlText));
                return;
            }

            DBShare.LogStructured(
                StructuredLogSeverity.Debug,
                "Database.Sql",
                "Sql.CommandCompleted",
                "SQL 命令执行完成。",
                CreateFields(provider, kind, durationMs, parameterText, sqlText));
        }

        internal static string CreateSlowCommandMessage(
            DatabaseProviderKind provider,
            SqlCommandKind kind,
            long durationMs,
            int slowThresholdMs,
            string sql)
        {
            string consoleSql = NormalizeSql(sql, 240).Trim();
            if (consoleSql.Length == 0)
            {
                consoleSql = "(空)";
            }

            return $"SQL 慢命令: 提供程序={provider}, 类型={kind}, 耗时={durationMs}ms, " +
                   $"阈值={slowThresholdMs}ms, SQL={consoleSql}";
        }

        private static StructuredLogFields CreateFields(
            DatabaseProviderKind provider,
            SqlCommandKind kind,
            long durationMs,
            string parameterText,
            string sqlText,
            Exception exception = null)
        {
            return exception == null
                ? new StructuredLogFields(
                    StructuredLogField.Text("provider", provider.ToString()),
                    StructuredLogField.Text("commandKind", kind.ToString()),
                    StructuredLogField.Integer("durationMs", durationMs),
                    StructuredLogField.Text("parameters", parameterText),
                    StructuredLogField.Text("sql", sqlText))
                : new StructuredLogFields(
                    StructuredLogField.Text("provider", provider.ToString()),
                    StructuredLogField.Text("commandKind", kind.ToString()),
                    StructuredLogField.Integer("durationMs", durationMs),
                    StructuredLogField.Text("parameters", parameterText),
                    StructuredLogField.Text("sql", sqlText),
                    StructuredLogField.Text("exceptionType", exception.GetType().FullName ?? exception.GetType().Name));
        }

        private static string NormalizeSql(string sql, int maxChars)
        {
            if (string.IsNullOrWhiteSpace(sql))
            {
                return string.Empty;
            }

            sql = sql.Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            while (sql.Contains("  ", StringComparison.Ordinal))
            {
                sql = sql.Replace("  ", " ", StringComparison.Ordinal);
            }

            if (maxChars > 0 && sql.Length > maxChars)
            {
                return sql.Substring(0, maxChars) + "...";
            }

            return sql;
        }

        private static string[] GetParameterNames(IDataParameterCollection parameters)
        {
            if (parameters == null || parameters.Count == 0)
            {
                return Array.Empty<string>();
            }

            try
            {
                return parameters
                    .Cast<object>()
                    .OfType<IDbDataParameter>()
                    .Select(parameter => parameter.ParameterName)
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                    .Take(30)
                    .ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }
        }
    }
}
