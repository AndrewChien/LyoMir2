using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using SystemModule.Common;

namespace DBSvr
{
    internal readonly record struct PlayDataSaveBatchMetricsSnapshot(
        long Sequence,
        DatabaseProviderKind Provider,
        string Operation,
        int PlayerId,
        string CharacterName,
        int RowCount,
        int BatchCommandCount,
        int MaxBatchSize,
        int PreparedCommandCount,
        int ParameterReuseCount,
        long SqlDurationMilliseconds,
        long TransactionDurationMilliseconds,
        bool ConnectionPoolingEnabled,
        bool TransactionCommitted,
        string BatchSummary);

    internal static class PlayDataSaveBatchMetrics
    {
        private static readonly object Gate = new object();
        private static long _sequence;
        private static PlayDataSaveBatchMetricsSnapshot _last;

        internal static PlayDataSaveBatchTelemetry Begin(
            DatabaseProviderKind provider,
            string operation,
            int playerId,
            string characterName)
        {
            return new PlayDataSaveBatchTelemetry(
                provider,
                operation,
                playerId,
                characterName,
                provider == DatabaseProviderKind.MySql && DBShare.MySqlConnectionOptions?.Pooling != 0);
        }

        internal static PlayDataSaveBatchMetricsSnapshot Snapshot()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 5, "DBSvr/DB/PlayDataSaveBatching.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    return _last;
                }
            }
        }

        internal static void ResetForValidation()
        {
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 5, "DBSvr/DB/PlayDataSaveBatching.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    _sequence = 0;
                    _last = default;
                }
            }
        }

        internal static void Record(PlayDataSaveBatchMetricsSnapshot snapshot)
        {
            long sequence;
            using (var __lyoLockScope = SystemModule.Common.LockDiagnostics.Track(Gate, 5, "DBSvr/DB/PlayDataSaveBatching.cs :: Gate"))
            {
                lock (__lyoLockScope.Target)
                {
                    __lyoLockScope.MarkAcquired();
                    sequence = ++_sequence;
                    _last = snapshot with { Sequence = sequence };
                }
            }

            if (!snapshot.TransactionCommitted
                || snapshot.TransactionDurationMilliseconds >= 250
                || sequence <= 4
                || sequence % 128 == 0)
            {
                DBShare.MainOutMessage(
                    "[SAVE-BATCH] provider=" + snapshot.Provider
                    + " op=" + snapshot.Operation
                    + " playerId=" + snapshot.PlayerId
                    + " char=" + snapshot.CharacterName
                    + " rows=" + snapshot.RowCount
                    + " batchCommands=" + snapshot.BatchCommandCount
                    + " maxBatch=" + snapshot.MaxBatchSize
                    + " prepared=" + snapshot.PreparedCommandCount
                    + " reused=" + snapshot.ParameterReuseCount
                    + " sqlMs=" + snapshot.SqlDurationMilliseconds
                    + " transactionMs=" + snapshot.TransactionDurationMilliseconds
                    + " pooling=" + snapshot.ConnectionPoolingEnabled
                    + " committed=" + snapshot.TransactionCommitted
                    + " tables=" + snapshot.BatchSummary);
            }
        }
    }

    internal sealed class PlayDataSaveBatchTelemetry
    {
        private readonly DatabaseProviderKind _provider;
        private readonly string _operation;
        private readonly int _playerId;
        private readonly string _characterName;
        private readonly bool _connectionPoolingEnabled;
        private readonly Stopwatch _transactionStopwatch = Stopwatch.StartNew();
        private readonly Dictionary<string, TableBatchMetrics> _tables = new Dictionary<string, TableBatchMetrics>(StringComparer.Ordinal);
        private int _rowCount;
        private int _batchCommandCount;
        private int _maxBatchSize;
        private int _preparedCommandCount;
        private int _parameterReuseCount;
        private long _sqlDurationTicks;
        private bool _completed;

        internal PlayDataSaveBatchTelemetry(
            DatabaseProviderKind provider,
            string operation,
            int playerId,
            string characterName,
            bool connectionPoolingEnabled)
        {
            _provider = provider;
            _operation = operation ?? string.Empty;
            _playerId = playerId;
            _characterName = characterName ?? string.Empty;
            _connectionPoolingEnabled = connectionPoolingEnabled;
        }

        internal void RecordBatch(string tableName, int rowCount, TimeSpan elapsed, bool preparedCommandCreated, bool parametersReused)
        {
            _rowCount += rowCount;
            _batchCommandCount++;
            _maxBatchSize = Math.Max(_maxBatchSize, rowCount);
            _sqlDurationTicks += elapsed.Ticks;
            if (preparedCommandCreated)
            {
                _preparedCommandCount++;
            }

            if (parametersReused)
            {
                _parameterReuseCount++;
            }

            if (!_tables.TryGetValue(tableName, out TableBatchMetrics table))
            {
                table = new TableBatchMetrics();
                _tables.Add(tableName, table);
            }

            table.Rows += rowCount;
            table.Commands++;
            table.MaxBatchSize = Math.Max(table.MaxBatchSize, rowCount);
        }

        internal void Complete(bool committed)
        {
            if (_completed)
            {
                return;
            }

            _completed = true;
            _transactionStopwatch.Stop();
            string summary = string.Join(",", _tables
                .OrderBy(pair => pair.Key, StringComparer.Ordinal)
                .Select(pair => pair.Key + ":rows=" + pair.Value.Rows + "/commands=" + pair.Value.Commands + "/max=" + pair.Value.MaxBatchSize));
            PlayDataSaveBatchMetrics.Record(new PlayDataSaveBatchMetricsSnapshot(
                0,
                _provider,
                _operation,
                _playerId,
                _characterName,
                _rowCount,
                _batchCommandCount,
                _maxBatchSize,
                _preparedCommandCount,
                _parameterReuseCount,
                (long)TimeSpan.FromTicks(_sqlDurationTicks).TotalMilliseconds,
                _transactionStopwatch.ElapsedMilliseconds,
                _connectionPoolingEnabled,
                committed,
                summary));
        }

        private sealed class TableBatchMetrics
        {
            internal int Rows;
            internal int Commands;
            internal int MaxBatchSize;
        }
    }

    internal static class SqlBatchInsertExecutor
    {
        internal const int DefaultBatchSize = 16;

        internal static void Execute<T>(
            IDbConnection connection,
            IDbTransaction transaction,
            string tableName,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> valueExpressions,
            IReadOnlyList<T> rows,
            Action<IDbCommand, string, T> bindRow,
            PlayDataSaveBatchTelemetry telemetry,
            int maxBatchSize = DefaultBatchSize)
        {
            if (rows == null || rows.Count == 0)
            {
                return;
            }

            if (columns == null || valueExpressions == null || columns.Count != valueExpressions.Count || columns.Count == 0)
            {
                throw new ArgumentException("批量 INSERT 的列与值表达式必须一一对应。");
            }

            if (maxBatchSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBatchSize));
            }

            var commands = new Dictionary<int, IDbCommand>();
            try
            {
                for (var offset = 0; offset < rows.Count; offset += maxBatchSize)
                {
                    int count = Math.Min(maxBatchSize, rows.Count - offset);
                    bool commandCreated = !commands.TryGetValue(count, out IDbCommand command);
                    if (commandCreated)
                    {
                        command = CreateCommand(connection, transaction, tableName, columns, valueExpressions, count);
                        commands.Add(count, command);
                    }

                    for (var rowIndex = 0; rowIndex < count; rowIndex++)
                    {
                        bindRow(command, RowSuffix(rowIndex), rows[offset + rowIndex]);
                    }

                    if (commandCreated)
                    {
                        command.Prepare();
                    }

                    var stopwatch = Stopwatch.StartNew();
                    DatabaseCommandUtil.ExecuteNonQuery(command);
                    stopwatch.Stop();
                    telemetry.RecordBatch(tableName, count, stopwatch.Elapsed, commandCreated, !commandCreated);
                }
            }
            finally
            {
                foreach (IDbCommand command in commands.Values)
                {
                    command.Dispose();
                }
            }
        }

        internal static void SetParameter(IDbCommand command, string name, object value)
        {
            if (command.Parameters.Contains(name))
            {
                ((IDataParameter)command.Parameters[name]).Value = value ?? DBNull.Value;
                return;
            }

            DatabaseCommandUtil.AddParameter(command, name, value);
        }

        private static IDbCommand CreateCommand(
            IDbConnection connection,
            IDbTransaction transaction,
            string tableName,
            IReadOnlyList<string> columns,
            IReadOnlyList<string> valueExpressions,
            int rowCount)
        {
            var sql = new StringBuilder();
            sql.Append("INSERT INTO ").Append(tableName).Append('(').Append(string.Join(", ", columns)).Append(") VALUES ");
            for (var rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                if (rowIndex > 0)
                {
                    sql.Append(", ");
                }

                string suffix = RowSuffix(rowIndex);
                sql.Append('(');
                for (var columnIndex = 0; columnIndex < valueExpressions.Count; columnIndex++)
                {
                    if (columnIndex > 0)
                    {
                        sql.Append(", ");
                    }

                    string expression = valueExpressions[columnIndex];
                    sql.Append(expression.StartsWith("@", StringComparison.Ordinal) ? expression + suffix : expression);
                }
                sql.Append(')');
            }

            IDbCommand command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = sql.ToString();
            return command;
        }

        private static string RowSuffix(int rowIndex)
        {
            return "_r" + rowIndex;
        }
    }
}
