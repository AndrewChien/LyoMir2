using System;
using System.Threading;
using SystemModule.Common;

namespace SelGate
{
    public class LogQueue : IDisposable
    {
        public const int QueueCapacity = 100;
        private readonly ConfigManager _configManager;
        private readonly StructuredConsoleLogQueue _pipeline;
        private long _reportedDrops;
        private long _reportedSamples;

        public LogQueue(ConfigManager configManager)
        {
            _configManager = configManager;
            _pipeline = new StructuredConsoleLogQueue(
                QueueCapacity,
                batchSize: 64,
                lowSeveritySampleRate: ReadDebugSampleRate(),
                flushInterval: Timeout.InfiniteTimeSpan);
        }

        public bool ShowDebugLog => _configManager.GateConfig.ShowDebugLog;
        public int ShowLogLevel => _configManager.GateConfig.m_nShowLogLevel;

        public void Enqueue(string msg, int msgLevel)
        {
            if (ShowLogLevel >= msgLevel)
            {
                _pipeline.Write(
                    msgLevel >= 5 ? StructuredLogSeverity.Debug : StructuredLogSeverity.Information,
                    "SelGate",
                    "Gateway",
                    "Legacy.Message",
                    msg,
                    new StructuredLogFields(StructuredLogField.Integer("legacyLevel", msgLevel)));
            }
        }

        public void Enqueue(Exception ex)
        {
            _pipeline.WriteException("SelGate", "Gateway", "Gateway.Exception", ex);
        }

        public void EnqueueDebugging(string msg)
        {
            if (ShowDebugLog)
            {
                _pipeline.Write(
                    StructuredLogSeverity.Debug,
                    "SelGate",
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
                "SelGate",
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
                "SelGate",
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
