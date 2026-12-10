using System;
using System.Buffers;
using System.Globalization;
using System.Text;
using System.Threading;

namespace SystemModule.Common
{
    public enum StructuredLogSeverity : byte
    {
        Trace = 0,
        Debug = 1,
        Information = 2,
        Warning = 3,
        Error = 4,
        Critical = 5
    }

    public enum StructuredLogValueKind : byte
    {
        Text = 0,
        Integer = 1,
        FloatingPoint = 2,
        Boolean = 3
    }

    public readonly struct StructuredLogField
    {
        private StructuredLogField(
            string key,
            StructuredLogValueKind kind,
            string textValue,
            long integerValue,
            double floatingPointValue,
            bool booleanValue)
        {
            Key = key ?? string.Empty;
            Kind = kind;
            TextValue = textValue ?? string.Empty;
            IntegerValue = integerValue;
            FloatingPointValue = floatingPointValue;
            BooleanValue = booleanValue;
        }

        public string Key { get; }

        public StructuredLogValueKind Kind { get; }

        public string TextValue { get; }

        public long IntegerValue { get; }

        public double FloatingPointValue { get; }

        public bool BooleanValue { get; }

        public static StructuredLogField Text(string key, string value) =>
            new StructuredLogField(key, StructuredLogValueKind.Text, value, 0, 0, false);

        public static StructuredLogField Integer(string key, long value) =>
            new StructuredLogField(key, StructuredLogValueKind.Integer, string.Empty, value, 0, false);

        public static StructuredLogField FloatingPoint(string key, double value) =>
            new StructuredLogField(key, StructuredLogValueKind.FloatingPoint, string.Empty, 0, value, false);

        public static StructuredLogField Boolean(string key, bool value) =>
            new StructuredLogField(key, StructuredLogValueKind.Boolean, string.Empty, 0, 0, value);

        public string ToInvariantString()
        {
            return Kind switch
            {
                StructuredLogValueKind.Integer => IntegerValue.ToString(CultureInfo.InvariantCulture),
                StructuredLogValueKind.FloatingPoint => FloatingPointValue.ToString("R", CultureInfo.InvariantCulture),
                StructuredLogValueKind.Boolean => BooleanValue ? "true" : "false",
                _ => TextValue ?? string.Empty
            };
        }
    }

    public readonly struct StructuredLogFields
    {
        private readonly StructuredLogField _field0;
        private readonly StructuredLogField _field1;
        private readonly StructuredLogField _field2;
        private readonly StructuredLogField _field3;
        private readonly StructuredLogField _field4;
        private readonly StructuredLogField _field5;

        public StructuredLogFields(StructuredLogField field0)
            : this(field0, default, default, default, default, default, 1)
        {
        }

        public StructuredLogFields(StructuredLogField field0, StructuredLogField field1)
            : this(field0, field1, default, default, default, default, 2)
        {
        }

        public StructuredLogFields(
            StructuredLogField field0,
            StructuredLogField field1,
            StructuredLogField field2)
            : this(field0, field1, field2, default, default, default, 3)
        {
        }

        public StructuredLogFields(
            StructuredLogField field0,
            StructuredLogField field1,
            StructuredLogField field2,
            StructuredLogField field3)
            : this(field0, field1, field2, field3, default, default, 4)
        {
        }

        public StructuredLogFields(
            StructuredLogField field0,
            StructuredLogField field1,
            StructuredLogField field2,
            StructuredLogField field3,
            StructuredLogField field4)
            : this(field0, field1, field2, field3, field4, default, 5)
        {
        }

        public StructuredLogFields(
            StructuredLogField field0,
            StructuredLogField field1,
            StructuredLogField field2,
            StructuredLogField field3,
            StructuredLogField field4,
            StructuredLogField field5)
            : this(field0, field1, field2, field3, field4, field5, 6)
        {
        }

        private StructuredLogFields(
            StructuredLogField field0,
            StructuredLogField field1,
            StructuredLogField field2,
            StructuredLogField field3,
            StructuredLogField field4,
            StructuredLogField field5,
            byte count)
        {
            _field0 = field0;
            _field1 = field1;
            _field2 = field2;
            _field3 = field3;
            _field4 = field4;
            _field5 = field5;
            Count = count;
        }

        public int Count { get; }

        public StructuredLogField this[int index] => index switch
        {
            0 when Count > 0 => _field0,
            1 when Count > 1 => _field1,
            2 when Count > 2 => _field2,
            3 when Count > 3 => _field3,
            4 when Count > 4 => _field4,
            5 when Count > 5 => _field5,
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };
    }

    public readonly struct StructuredLogEntry
    {
        public StructuredLogEntry(
            DateTimeOffset timestampUtc,
            long sequence,
            StructuredLogSeverity severity,
            string source,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default)
        {
            TimestampUtc = timestampUtc;
            Sequence = sequence;
            Severity = severity;
            Source = source ?? string.Empty;
            Category = category ?? string.Empty;
            EventName = eventName ?? string.Empty;
            Message = message ?? string.Empty;
            Fields = fields;
        }

        public DateTimeOffset TimestampUtc { get; }

        public long Sequence { get; }

        public StructuredLogSeverity Severity { get; }

        public string Source { get; }

        public string Category { get; }

        public string EventName { get; }

        public string Message { get; }

        public StructuredLogFields Fields { get; }
    }

    public static class StructuredLogJsonFormatter
    {
        public static string Format(in StructuredLogEntry entry)
        {
            var builder = new StringBuilder(256);
            AppendEntry(builder, entry);
            builder.AppendLine();
            return builder.ToString();
        }

        public static string FormatBatch(ReadOnlySpan<StructuredLogEntry> entries)
        {
            if (entries.IsEmpty)
            {
                return string.Empty;
            }

            var builder = new StringBuilder(Math.Max(256, entries.Length * 192));
            for (var index = 0; index < entries.Length; index++)
            {
                AppendEntry(builder, entries[index]);
                builder.AppendLine();
            }

            return builder.ToString();
        }

        private static void AppendEntry(StringBuilder builder, in StructuredLogEntry entry)
        {
            builder.Append('{');
            AppendTextProperty(builder, "timestampUtc", entry.TimestampUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
            builder.Append(',');
            AppendIntegerProperty(builder, "sequence", entry.Sequence);
            builder.Append(',');
            AppendTextProperty(builder, "severity", SeverityName(entry.Severity));
            builder.Append(',');
            AppendTextProperty(builder, "source", entry.Source);
            builder.Append(',');
            AppendTextProperty(builder, "category", entry.Category);
            builder.Append(',');
            AppendTextProperty(builder, "event", entry.EventName);
            builder.Append(',');
            AppendTextProperty(builder, "message", entry.Message);
            builder.Append(",\"properties\":{");

            for (var index = 0; index < entry.Fields.Count; index++)
            {
                if (index > 0)
                {
                    builder.Append(',');
                }

                StructuredLogField field = entry.Fields[index];
                AppendEscapedString(builder, field.Key);
                builder.Append(':');
                AppendFieldValue(builder, field);
            }

            builder.Append("}}");
        }

        private static void AppendTextProperty(StringBuilder builder, string name, string value)
        {
            AppendEscapedString(builder, name);
            builder.Append(':');
            AppendEscapedString(builder, value ?? string.Empty);
        }

        private static void AppendIntegerProperty(StringBuilder builder, string name, long value)
        {
            AppendEscapedString(builder, name);
            builder.Append(':').Append(value.ToString(CultureInfo.InvariantCulture));
        }

        private static void AppendFieldValue(StringBuilder builder, in StructuredLogField field)
        {
            switch (field.Kind)
            {
                case StructuredLogValueKind.Integer:
                    builder.Append(field.IntegerValue.ToString(CultureInfo.InvariantCulture));
                    break;
                case StructuredLogValueKind.FloatingPoint:
                    if (double.IsNaN(field.FloatingPointValue) || double.IsInfinity(field.FloatingPointValue))
                    {
                        builder.Append("null");
                    }
                    else
                    {
                        builder.Append(field.FloatingPointValue.ToString("R", CultureInfo.InvariantCulture));
                    }
                    break;
                case StructuredLogValueKind.Boolean:
                    builder.Append(field.BooleanValue ? "true" : "false");
                    break;
                default:
                    AppendEscapedString(builder, field.TextValue ?? string.Empty);
                    break;
            }
        }

        private static void AppendEscapedString(StringBuilder builder, string value)
        {
            builder.Append('"');
            if (!string.IsNullOrEmpty(value))
            {
                for (var index = 0; index < value.Length; index++)
                {
                    char character = value[index];
                    switch (character)
                    {
                        case '"':
                            builder.Append("\\\"");
                            break;
                        case '\\':
                            builder.Append("\\\\");
                            break;
                        case '\b':
                            builder.Append("\\b");
                            break;
                        case '\f':
                            builder.Append("\\f");
                            break;
                        case '\n':
                            builder.Append("\\n");
                            break;
                        case '\r':
                            builder.Append("\\r");
                            break;
                        case '\t':
                            builder.Append("\\t");
                            break;
                        default:
                            if (character < ' ')
                            {
                                builder.Append("\\u")
                                    .Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                            }
                            else if (char.IsHighSurrogate(character))
                            {
                                if (index + 1 < value.Length && char.IsLowSurrogate(value[index + 1]))
                                {
                                    builder.Append(character).Append(value[++index]);
                                }
                                else
                                {
                                    builder.Append("\\ufffd");
                                }
                            }
                            else if (char.IsLowSurrogate(character))
                            {
                                builder.Append("\\ufffd");
                            }
                            else
                            {
                                builder.Append(character);
                            }
                            break;
                    }
                }
            }

            builder.Append('"');
        }

        private static string SeverityName(StructuredLogSeverity severity)
        {
            return severity switch
            {
                StructuredLogSeverity.Trace => "Trace",
                StructuredLogSeverity.Debug => "Debug",
                StructuredLogSeverity.Warning => "Warning",
                StructuredLogSeverity.Error => "Error",
                StructuredLogSeverity.Critical => "Critical",
                _ => "Information"
            };
        }
    }

    public static class StructuredLogMessageFormatter
    {
        public static string Format(in StructuredLogEntry entry)
        {
            return entry.Message + Environment.NewLine;
        }

        public static string FormatBatch(ReadOnlySpan<StructuredLogEntry> entries)
        {
            if (entries.IsEmpty)
            {
                return string.Empty;
            }

            var builder = new StringBuilder(Math.Max(64, entries.Length * 64));
            for (var index = 0; index < entries.Length; index++)
            {
                builder.Append(entries[index].Message).AppendLine();
            }

            return builder.ToString();
        }
    }

    public sealed class StructuredConsoleLogQueue : IDisposable
    {
        public const int MaximumQueueCapacity = 65_536;
        public const int MaximumBatchSize = 4096;

        private readonly BoundedConcurrentQueue<StructuredLogEntry> _queue;
        private readonly Timer _flushTimer;
        private readonly int _batchSize;
        private readonly int _lowSeveritySampleRate;
        private readonly StructuredLogSeverity _minimumSeverity;
        private long _sequence;
        private long _lowSeveritySequence;
        private long _sampledOutCount;
        private long _filteredCount;
        private long _writeFailureCount;
        private int _drainActive;
        private int _disposed;

        public StructuredConsoleLogQueue(
            int queueCapacity,
            int batchSize,
            int lowSeveritySampleRate = 1,
            StructuredLogSeverity minimumSeverity = StructuredLogSeverity.Trace,
            TimeSpan? flushInterval = null)
        {
            if (queueCapacity <= 0 || queueCapacity > MaximumQueueCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(queueCapacity));
            }

            if (batchSize <= 0 || batchSize > MaximumBatchSize)
            {
                throw new ArgumentOutOfRangeException(nameof(batchSize));
            }

            _queue = new BoundedConcurrentQueue<StructuredLogEntry>(queueCapacity);
            _batchSize = Math.Min(batchSize, queueCapacity);
            _lowSeveritySampleRate = Math.Max(1, lowSeveritySampleRate);
            _minimumSeverity = minimumSeverity;
            TimeSpan interval = flushInterval ?? TimeSpan.FromMilliseconds(100);
            _flushTimer = interval == Timeout.InfiniteTimeSpan
                ? new Timer(DrainTimerCallback, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan)
                : new Timer(DrainTimerCallback, null, interval, interval);
        }

        public int QueuedCount => _queue.Count;

        public long DroppedCount => _queue.DroppedCount;

        public long SampledOutCount => Interlocked.Read(ref _sampledOutCount);

        public long FilteredCount => Interlocked.Read(ref _filteredCount);

        public long WriteFailureCount => Interlocked.Read(ref _writeFailureCount);

        public bool Write(
            StructuredLogSeverity severity,
            string source,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default)
        {
            if (Volatile.Read(ref _disposed) != 0)
            {
                return false;
            }

            if (severity < _minimumSeverity)
            {
                Interlocked.Increment(ref _filteredCount);
                return true;
            }

            if (severity <= StructuredLogSeverity.Debug
                && _lowSeveritySampleRate > 1
                && Interlocked.Increment(ref _lowSeveritySequence) % _lowSeveritySampleRate != 0)
            {
                Interlocked.Increment(ref _sampledOutCount);
                return true;
            }

            var entry = new StructuredLogEntry(
                DateTimeOffset.UtcNow,
                Interlocked.Increment(ref _sequence),
                severity,
                source,
                category,
                eventName,
                message,
                fields);
            if (_queue.TryEnqueue(entry))
            {
                return true;
            }

            if (severity >= StructuredLogSeverity.Error)
            {
                WriteCriticalFallback(entry);
                return true;
            }

            return false;
        }

        public bool WriteException(string source, string category, string eventName, Exception exception)
        {
            if (exception == null)
            {
                return Write(StructuredLogSeverity.Error, source, category, eventName, string.Empty);
            }

            var fields = new StructuredLogFields(
                StructuredLogField.Text("exceptionType", exception.GetType().FullName ?? exception.GetType().Name),
                StructuredLogField.Integer("hResult", exception.HResult));
            return Write(StructuredLogSeverity.Error, source, category, eventName, exception.ToString(), fields);
        }

        public int DrainToConsole()
        {
            if (Interlocked.Exchange(ref _drainActive, 1) != 0)
            {
                return 0;
            }

            int drained = 0;
            StructuredLogEntry[] batch = ArrayPool<StructuredLogEntry>.Shared.Rent(_batchSize);
            try
            {
                int batchCount = 0;
                while (_queue.TryDequeue(out StructuredLogEntry entry))
                {
                    batch[batchCount++] = entry;
                    drained++;
                    if (batchCount == _batchSize)
                    {
                        WriteBatch(batch.AsSpan(0, batchCount));
                        batch.AsSpan(0, batchCount).Clear();
                        batchCount = 0;
                    }
                }

                if (batchCount > 0)
                {
                    WriteBatch(batch.AsSpan(0, batchCount));
                }
            }
            finally
            {
                ArrayPool<StructuredLogEntry>.Shared.Return(batch, clearArray: true);
                Volatile.Write(ref _drainActive, 0);
            }

            return drained;
        }

        private void DrainTimerCallback(object state)
        {
            DrainToConsole();
        }

        private void WriteBatch(ReadOnlySpan<StructuredLogEntry> entries)
        {
            try
            {
                Console.Out.Write(StructuredLogMessageFormatter.FormatBatch(entries));
            }
            catch
            {
                Interlocked.Increment(ref _writeFailureCount);
            }
        }

        private void WriteCriticalFallback(in StructuredLogEntry entry)
        {
            try
            {
                Console.Error.Write(StructuredLogMessageFormatter.Format(entry));
            }
            catch
            {
                Interlocked.Increment(ref _writeFailureCount);
            }
        }

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0)
            {
                return;
            }

            _flushTimer.Dispose();
            var spinWait = new SpinWait();
            while (Volatile.Read(ref _drainActive) != 0)
            {
                spinWait.SpinOnce();
            }

            DrainToConsole();
        }
    }
}
