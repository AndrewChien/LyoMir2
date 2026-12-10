using LoginGate.Conf;
using System;
using System.Threading;
using SystemModule.Common;

namespace LoginGate
{
    public class LogQueue : IDisposable
    {
        public const int QueueCapacity = 100;
        private ConfigManager _configManager => ConfigManager.Instance;
        private readonly StructuredConsoleLogQueue _pipeline = new StructuredConsoleLogQueue(
            QueueCapacity,
            batchSize: 64,
            lowSeveritySampleRate: ReadDebugSampleRate(),
            flushInterval: Timeout.InfiniteTimeSpan);
        private long _reportedDrops;
        private long _reportedSamples;

        private static readonly LogQueue instance = new LogQueue();

        public static LogQueue Instance
        {
            get { return instance; }
        }

        public LogQueue()
        {

        }

        public bool ShowDebugLog => _configManager.GateConfig.ShowDebugLog;
        public int ShowLogLevel => _configManager.GateConfig.m_nShowLogLevel;

        public void Enqueue(string msg, int msgLevel)
        {
            if (ShowLogLevel >= msgLevel)
            {
                _pipeline.Write(
                    msgLevel >= 5 ? StructuredLogSeverity.Debug : StructuredLogSeverity.Information,
                    "LoginGate",
                    "Gateway",
                    "Legacy.Message",
                    msg,
                    new StructuredLogFields(StructuredLogField.Integer("legacyLevel", msgLevel)));
            }
        }

        public void Enqueue(Exception ex)
        {
            _pipeline.WriteException("LoginGate", "Gateway", "Gateway.Exception", ex);
        }

        public void EnqueueDebugging(string msg)
        {
            if (ShowDebugLog)
            {
                _pipeline.Write(
                    StructuredLogSeverity.Debug,
                    "LoginGate",
                    "Gateway.Debug",
                    "Gateway.DebugMessage",
                    msg);
            }
        }

        public int DrainToConsole() => _pipeline.DrainToConsole();

        public bool EnqueueStructured(
            StructuredLogSeverity severity,
            string category,
            string eventName,
            string message,
            StructuredLogFields fields = default)
        {
            return _pipeline.Write(
                severity,
                "LoginGate",
                category,
                eventName,
                message,
                fields);
        }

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
                "LoginGate",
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
