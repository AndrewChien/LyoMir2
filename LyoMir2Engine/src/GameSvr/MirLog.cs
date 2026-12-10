using System.Buffers;
using System.Collections.Concurrent;
using SystemModule;
using SystemModule.Common;

namespace GameSvr
{
    /// <summary>
    /// 有界、分级、可批量排空的控制台日志队列。后台管理日志缓冲始终先写入，
    /// 控制台队列过载时仅丢弃非错误日志，错误日志同步回退输出。
    /// </summary>
    public sealed class MirLog : IDisposable
    {
        internal const int DefaultQueueCapacity = 8192;
        internal const int DefaultBatchSize = 256;
        internal const int MaximumQueueCapacity = 65_536;
        internal const int MaximumBatchSize = 4096;

        private readonly ConcurrentQueue<LogRecord> _logQueue;
        private readonly Timer _logTimer;
        private readonly GameAdminLogBuffer _adminLogBuffer;
        private readonly ILogBatchSink _sink;
        private readonly int _queueCapacity;
        private readonly int _batchSize;
        private readonly int _lowLevelSampleRate;
        private readonly StructuredLogSeverity _minimumSeverity;
        private int _queuedCount;
        private int _drainActive;
        private int _disposed;
        private long _droppedCount;
        private long _lowLevelSequence;
        private long _recordSequence;

        public MirLog() : this(new GameAdminLogBuffer())
        {
        }

        public MirLog(GameAdminLogBuffer adminLogBuffer)
            : this(
                adminLogBuffer,
                new ConsoleLogBatchSink(),
                ReadBoundedPositiveEnvironmentValue(
                    "LYOMIR2_LOG_QUEUE_CAPACITY",
                    DefaultQueueCapacity,
                    MaximumQueueCapacity),
                IsBatchingEnabled()
                    ? ReadBoundedPositiveEnvironmentValue(
                        "LYOMIR2_LOG_BATCH_SIZE",
                        DefaultBatchSize,
                        MaximumBatchSize)
                    : 1,
                ReadPositiveEnvironmentValue("LYOMIR2_LOG_LOW_SAMPLE_RATE", 1),
                TimeSpan.FromSeconds(1),
                ReadMinimumSeverity())
        {
        }

        internal MirLog(
            GameAdminLogBuffer adminLogBuffer,
            ILogBatchSink sink,
            int queueCapacity,
            int batchSize,
            int lowLevelSampleRate = 1,
            TimeSpan? flushInterval = null,
            StructuredLogSeverity minimumSeverity = StructuredLogSeverity.Trace)
        {
            _adminLogBuffer = adminLogBuffer ?? throw new ArgumentNullException(nameof(adminLogBuffer));
            _sink = sink ?? throw new ArgumentNullException(nameof(sink));
            if (queueCapacity is <= 0 or > MaximumQueueCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(queueCapacity));
            }
            if (batchSize is <= 0 or > MaximumBatchSize)
            {
                throw new ArgumentOutOfRangeException(nameof(batchSize));
            }
            _queueCapacity = queueCapacity;
            _batchSize = Math.Min(batchSize, _queueCapacity);
            _lowLevelSampleRate = Math.Max(1, lowLevelSampleRate);
            _minimumSeverity = minimumSeverity;
            _logQueue = new ConcurrentQueue<LogRecord>();

            var interval = flushInterval ?? TimeSpan.FromSeconds(1);
            _logTimer = interval == Timeout.InfiniteTimeSpan
                ? new Timer(DrainTimerCallback, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan)
                : new Timer(DrainTimerCallback, null, TimeSpan.Zero, interval);
        }

        internal int QueuedCount => Volatile.Read(ref _queuedCount);
        internal long DroppedCount => Interlocked.Read(ref _droppedCount);

        public void LogInfo(string message, MessageType messageType, MessageLevel messageLevel = MessageLevel.None)
        {
            EnqueueLegacy(message, messageType, messageLevel, ConsoleColor.Black, forceCritical: false);
        }

        public void LogInfo(
            string message,
            MessageType messageType,
            MessageLevel messageLevel = MessageLevel.None,
            ConsoleColor messageColor = ConsoleColor.Black)
        {
            EnqueueLegacy(message, messageType, messageLevel, messageColor, forceCritical: false);
        }

        public void Error(string message, MessageType messageType, MessageLevel messageLevel = MessageLevel.None)
        {
            EnqueueLegacy(message, messageType, messageLevel, ConsoleColor.Black, forceCritical: true);
        }

        public bool IsEnabled(StructuredLogSeverity severity)
        {
            return Volatile.Read(ref _disposed) == 0 && severity >= _minimumSeverity;
        }

        public void LogStructured(
            StructuredLogSeverity severity,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default,
            ConsoleColor messageColor = ConsoleColor.White)
        {
            MessageType messageType = severity >= StructuredLogSeverity.Error
                ? MessageType.Error
                : MessageType.Success;
            MessageLevel messageLevel = severity >= StructuredLogSeverity.Critical
                ? MessageLevel.Hihg
                : severity <= StructuredLogSeverity.Debug
                    ? MessageLevel.Low
                    : MessageLevel.None;
            EnqueueCore(
                message,
                messageType,
                messageLevel,
                messageColor,
                severity >= StructuredLogSeverity.Error,
                severity,
                "GameSvr",
                category,
                eventName,
                fields);
        }

        internal int DrainForValidation() => DrainQueue();

        private void EnqueueLegacy(
            string message,
            MessageType messageType,
            MessageLevel messageLevel,
            ConsoleColor messageColor,
            bool forceCritical)
        {
            StructuredLogSeverity severity = ResolveLegacySeverity(messageType, messageLevel, forceCritical);
            EnqueueCore(
                message,
                messageType,
                messageLevel,
                messageColor,
                forceCritical,
                severity,
                "GameSvr",
                "Legacy",
                "Legacy.Message",
                default);
        }

        private void EnqueueCore(
            string message,
            MessageType messageType,
            MessageLevel messageLevel,
            ConsoleColor messageColor,
            bool forceCritical,
            StructuredLogSeverity severity,
            string source,
            string category,
            string eventName,
            StructuredLogFields fields)
        {
            message ??= string.Empty;
            var entry = new StructuredLogEntry(
                DateTimeOffset.UtcNow,
                Interlocked.Increment(ref _recordSequence),
                severity,
                source,
                category,
                eventName,
                message,
                fields);
            var record = new LogRecord(entry, messageType, messageLevel, messageColor);
            _adminLogBuffer.Append(record.Entry, messageType, messageLevel);

            if (Volatile.Read(ref _disposed) != 0)
            {
                return;
            }

            if (severity < _minimumSeverity)
            {
                Interlocked.Increment(ref _droppedCount);
                GameServerMetrics.LogMessageDropped(sampled: true, critical: false);
                return;
            }

            var critical = forceCritical || severity >= StructuredLogSeverity.Error;
            if (!critical
                && severity <= StructuredLogSeverity.Debug
                && _lowLevelSampleRate > 1
                && (Interlocked.Increment(ref _lowLevelSequence) % _lowLevelSampleRate) != 0)
            {
                Interlocked.Increment(ref _droppedCount);
                GameServerMetrics.LogMessageDropped(sampled: true, critical: false);
                return;
            }

            var reservedCount = Interlocked.Increment(ref _queuedCount);
            if (reservedCount <= _queueCapacity)
            {
                _logQueue.Enqueue(record);
                GameServerMetrics.LogQueueReserved();
                return;
            }

            Interlocked.Decrement(ref _queuedCount);
            Interlocked.Increment(ref _droppedCount);
            GameServerMetrics.LogMessageDropped(sampled: false, critical);

            // 非关键日志在过载时按策略丢弃；错误和高级日志绝不静默丢失。
            if (critical)
            {
                var singleRecord = ArrayPool<LogRecord>.Shared.Rent(1);
                try
                {
                    singleRecord[0] = record;
                    WriteBatchWithFailureIsolation(singleRecord.AsSpan(0, 1));
                }
                finally
                {
                    ArrayPool<LogRecord>.Shared.Return(singleRecord, clearArray: true);
                }
            }
        }

        private void DrainTimerCallback(object state)
        {
            DrainQueue();
        }

        private int DrainQueue()
        {
            if (Interlocked.Exchange(ref _drainActive, 1) != 0)
            {
                return 0;
            }

            var drained = 0;
            var batch = ArrayPool<LogRecord>.Shared.Rent(_batchSize);
            try
            {
                var batchCount = 0;
                while (_logQueue.TryDequeue(out var record))
                {
                    Interlocked.Decrement(ref _queuedCount);
                    GameServerMetrics.LogQueueReleased();
                    batch[batchCount++] = record;
                    drained++;

                    if (batchCount == _batchSize)
                    {
                        WriteBatchWithFailureIsolation(batch.AsSpan(0, batchCount));
                        batch.AsSpan(0, batchCount).Clear();
                        batchCount = 0;
                    }
                }

                if (batchCount > 0)
                {
                    WriteBatchWithFailureIsolation(batch.AsSpan(0, batchCount));
                }
            }
            finally
            {
                ArrayPool<LogRecord>.Shared.Return(batch, clearArray: true);
                Volatile.Write(ref _drainActive, 0);
            }

            return drained;
        }

        private void WriteBatchWithFailureIsolation(ReadOnlySpan<LogRecord> records)
        {
            if (records.IsEmpty)
            {
                return;
            }

            try
            {
                _sink.Write(records);
                GameServerMetrics.LogBatchWritten(records.Length);
            }
            catch
            {
                GameServerMetrics.LogWriteFailed(records.Length);
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _logTimer.Dispose();
            var spinner = new SpinWait();
            while (Volatile.Read(ref _drainActive) != 0)
            {
                spinner.SpinOnce();
            }

            DrainQueue();
        }

        private static bool IsBatchingEnabled()
        {
            var value = Environment.GetEnvironmentVariable("LYOMIR2_BATCHED_LOGGING");
            return !string.Equals(value, "0", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "false", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(value, "off", StringComparison.OrdinalIgnoreCase);
        }

        private static int ReadPositiveEnvironmentValue(string name, int fallback)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(name), out var value) && value > 0
                ? value
                : fallback;
        }

        private static int ReadBoundedPositiveEnvironmentValue(string name, int fallback, int maximum)
        {
            return int.TryParse(Environment.GetEnvironmentVariable(name), out var value)
                && value > 0
                && value <= maximum
                    ? value
                    : fallback;
        }

        private static StructuredLogSeverity ReadMinimumSeverity()
        {
            string value = Environment.GetEnvironmentVariable("LYOMIR2_LOG_MIN_LEVEL");
            if (string.IsNullOrWhiteSpace(value))
            {
                return StructuredLogSeverity.Trace;
            }

            return value.Trim().ToUpperInvariant() switch
            {
                "TRACE" => StructuredLogSeverity.Trace,
                "DEBUG" => StructuredLogSeverity.Debug,
                "INFO" or "INFORMATION" => StructuredLogSeverity.Information,
                "WARN" or "WARNING" => StructuredLogSeverity.Warning,
                "ERROR" => StructuredLogSeverity.Error,
                "CRITICAL" or "FATAL" => StructuredLogSeverity.Critical,
                _ => StructuredLogSeverity.Trace
            };
        }

        private static StructuredLogSeverity ResolveLegacySeverity(
            MessageType messageType,
            MessageLevel messageLevel,
            bool forceCritical)
        {
            if (forceCritical || messageType == MessageType.Error)
            {
                return StructuredLogSeverity.Error;
            }

            return messageLevel switch
            {
                MessageLevel.Hihg => StructuredLogSeverity.Critical,
                MessageLevel.Low => StructuredLogSeverity.Debug,
                _ => StructuredLogSeverity.Information
            };
        }
    }

    internal readonly struct LogRecord
    {
        public LogRecord(
            StructuredLogEntry entry,
            MessageType messageType,
            MessageLevel messageLevel,
            ConsoleColor messageColor)
        {
            Entry = entry;
            MessageType = messageType;
            MessageLevel = messageLevel;
            MessageColor = messageColor;
        }

        public StructuredLogEntry Entry { get; }
        public DateTimeOffset Timestamp => Entry.TimestampUtc;
        public string Message => Entry.Message;
        public MessageType MessageType { get; }
        public MessageLevel MessageLevel { get; }
        public ConsoleColor MessageColor { get; }
    }

    internal interface ILogBatchSink
    {
        void Write(ReadOnlySpan<LogRecord> records);
    }

    internal sealed class ConsoleLogBatchSink : ILogBatchSink
    {
        private readonly BoundedSerialExecutor _writeExecutor = new(1024);

        public void Write(ReadOnlySpan<LogRecord> records)
        {
            var batch = records.ToArray();
            _writeExecutor.Execute(() =>
            {
                StructuredLogEntry[] entries = ArrayPool<StructuredLogEntry>.Shared.Rent(batch.Length);
                try
                {
                    for (var index = 0; index < batch.Length; index++)
                    {
                        entries[index] = batch[index].Entry;
                    }

                    Console.Write(StructuredLogMessageFormatter.FormatBatch(entries.AsSpan(0, batch.Length)));
                }
                finally
                {
                    ArrayPool<StructuredLogEntry>.Shared.Return(entries, clearArray: true);
                }
            });
        }
    }
}
