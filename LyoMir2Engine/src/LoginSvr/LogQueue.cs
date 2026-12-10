using System;
using System.Threading;
using SystemModule.Common;

namespace LoginSvr
{
    public class LogQueue : IDisposable
    {
        public const int QueueCapacity = 100;
        private readonly StructuredConsoleLogQueue _pipeline = new StructuredConsoleLogQueue(
            QueueCapacity,
            batchSize: 64,
            lowSeveritySampleRate: ReadDebugSampleRate(),
            flushInterval: Timeout.InfiniteTimeSpan);
        private static readonly LogQueue instance = new LogQueue();
        private long _reportedDrops;
        private long _reportedSamples;

        public static LogQueue Instance
        {
            get { return instance; }
        }

        public void Enqueue(string msg)
        {
            _pipeline.Write(
                StructuredLogSeverity.Information,
                "LoginSvr",
                "Login",
                "Legacy.Message",
                msg);
        }

        public void Enqueue(Exception ex)
        {
            _pipeline.WriteException("LoginSvr", "Login", "Login.Exception", ex);
        }

        public void EnqueueDebugging(string msg)
        {
            _pipeline.Write(
                StructuredLogSeverity.Debug,
                "LoginSvr",
                "Login.Debug",
                "Login.DebugMessage",
                msg);
        }

        public bool EnqueueStructured(
            StructuredLogSeverity severity,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default)
        {
            return _pipeline.Write(
                severity,
                "LoginSvr",
                category,
                eventName,
                message,
                fields);
        }

        public int DrainToConsole() => _pipeline.DrainToConsole();

        public bool TryReadDroppedDelta(out long messageDropped, out long debugDropped)
        {
            long messageTotal = _pipeline.DroppedCount;
            long debugTotal = _pipeline.SampledOutCount;
            messageDropped = messageTotal - Interlocked.Exchange(ref _reportedDrops, messageTotal);
            debugDropped = debugTotal - Interlocked.Exchange(ref _reportedSamples, debugTotal);
            return messageDropped != 0 || debugDropped != 0;
        }

        public void EnqueueDropSummary(long messageDropped, long debugSampled)
        {
            _pipeline.Write(
                StructuredLogSeverity.Warning,
                "LoginSvr",
                "Logging",
                "Logging.QueueDrops",
                "日志队列发生丢弃或采样。",
                new StructuredLogFields(
                    StructuredLogField.Integer("dropped", messageDropped),
                    StructuredLogField.Integer("sampled", debugSampled),
                    StructuredLogField.Integer("capacity", QueueCapacity)));
        }

        public void Dispose() => _pipeline.Dispose();

        private static int ReadDebugSampleRate()
        {
            return int.TryParse(Environment.GetEnvironmentVariable("LYOMIR2_GATE_DEBUG_SAMPLE_RATE"), out int rate)
                && rate > 0
                    ? rate
                    : 1;
        }
    }
}
