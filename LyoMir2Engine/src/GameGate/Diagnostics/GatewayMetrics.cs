using System;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Threading;

namespace GameGate;

internal static class GatewayMetrics
{
    internal const string MeterName = "LyoMir2.GameGate";
    private static readonly Meter Meter = new(MeterName, "1.0.0");
    private static readonly Counter<long> EnqueuedMessages = Meter.CreateCounter<long>("lyomir2.gateway.send.messages.enqueued");
    private static readonly Counter<long> SentMessages = Meter.CreateCounter<long>("lyomir2.gateway.send.messages.sent");
    private static readonly Counter<long> SentBytes = Meter.CreateCounter<long>("lyomir2.gateway.send.bytes", "By");
    private static readonly Histogram<double> SendDuration = Meter.CreateHistogram<double>("lyomir2.gateway.send.duration", "ms");
    private static readonly Counter<long> FlowRejections = Meter.CreateCounter<long>("lyomir2.gateway.flow.rejections");
    private static readonly Counter<long> FlowRejectedBytes = Meter.CreateCounter<long>("lyomir2.gateway.flow.rejected.bytes", "By");
    private static readonly Counter<long> FlowDisconnects = Meter.CreateCounter<long>("lyomir2.gateway.flow.disconnects");
    private static readonly Counter<long> BacklogExpired = Meter.CreateCounter<long>("lyomir2.gateway.flow.backlog.expired");
    private static readonly Counter<long> IngressMessages = Meter.CreateCounter<long>("lyomir2.gateway.ingress.messages.enqueued");
    private static readonly Counter<long> ServerOutputMessages = Meter.CreateCounter<long>("lyomir2.gateway.server.outputs.enqueued");
    private static int _sendQueueDepth;
    private static long _sendQueueBytes;
    private static int _ingressQueueDepth;
    private static long _ingressQueueBytes;
    private static int _serverOutputQueueDepth;
    private static long _serverOutputQueueBytes;

    static GatewayMetrics()
    {
        Meter.CreateObservableGauge("lyomir2.gateway.send.queue.depth", () => Volatile.Read(ref _sendQueueDepth));
        Meter.CreateObservableGauge("lyomir2.gateway.send.queue.bytes", () => Interlocked.Read(ref _sendQueueBytes), "By");
        Meter.CreateObservableGauge("lyomir2.gateway.ingress.queue.depth", () => Volatile.Read(ref _ingressQueueDepth));
        Meter.CreateObservableGauge("lyomir2.gateway.ingress.queue.bytes", () => Interlocked.Read(ref _ingressQueueBytes), "By");
        Meter.CreateObservableGauge("lyomir2.gateway.server.output.queue.depth", () => Volatile.Read(ref _serverOutputQueueDepth));
        Meter.CreateObservableGauge("lyomir2.gateway.server.output.queue.bytes", () => Interlocked.Read(ref _serverOutputQueueBytes), "By");
    }

    public static void MessageEnqueued(int queueDepth)
    {
        EnqueuedMessages.Add(1);
        Volatile.Write(ref _sendQueueDepth, queueDepth);
    }

    public static void ClientOutputEnqueued(int bytes)
    {
        EnqueuedMessages.Add(1);
        Interlocked.Increment(ref _sendQueueDepth);
        Interlocked.Add(ref _sendQueueBytes, bytes);
    }

    public static void MessageSent(int bytes, int queueDepth)
    {
        SentMessages.Add(1);
        SentBytes.Add(bytes);
        Volatile.Write(ref _sendQueueDepth, queueDepth);
    }

    public static void ClientOutputSent(int bytes)
    {
        SentMessages.Add(1);
        SentBytes.Add(bytes);
    }

    public static void ClientOutputReleased(int bytes)
    {
        int depth = Interlocked.Decrement(ref _sendQueueDepth);
        long queuedBytes = Interlocked.Add(ref _sendQueueBytes, -bytes);
        if (depth < 0 || queuedBytes < 0)
        {
            throw new InvalidOperationException("GameGate 客户端发送指标账本失配。");
        }
    }

    public static void IngressEnqueued(int queueDepth, long queuedBytes)
    {
        IngressMessages.Add(1);
        IngressDepthChanged(queueDepth, queuedBytes);
    }

    public static void IngressDepthChanged(int queueDepth, long queuedBytes)
    {
        Volatile.Write(ref _ingressQueueDepth, queueDepth);
        Interlocked.Exchange(ref _ingressQueueBytes, queuedBytes);
    }

    public static void ServerOutputEnqueued(int queueDepth, long queuedBytes)
    {
        ServerOutputMessages.Add(1);
        ServerOutputDepthChanged(queueDepth, queuedBytes);
    }

    public static void ServerOutputDepthChanged(int queueDepth, long queuedBytes)
    {
        Volatile.Write(ref _serverOutputQueueDepth, queueDepth);
        Interlocked.Exchange(ref _serverOutputQueueBytes, queuedBytes);
    }

    public static void FlowRejected(string stage, string reason, int bytes)
    {
        TagList tags = default;
        tags.Add("stage", stage);
        tags.Add("reason", reason);
        FlowRejections.Add(1, tags);
        FlowRejectedBytes.Add(Math.Max(0, bytes), tags);
    }

    public static void ConnectionDisconnected(string reason)
    {
        TagList tags = default;
        tags.Add("reason", reason);
        FlowDisconnects.Add(1, tags);
    }

    public static void BacklogItemExpired(string stage)
    {
        TagList tags = default;
        tags.Add("stage", stage);
        BacklogExpired.Add(1, tags);
    }

    public static SendDurationScope MeasureSend() => new();

    internal readonly struct SendDurationScope : IDisposable
    {
        private readonly long _startedTimestamp;

        public SendDurationScope()
        {
            _startedTimestamp = Stopwatch.GetTimestamp();
        }

        public void Dispose()
        {
            SendDuration.Record(Stopwatch.GetElapsedTime(_startedTimestamp).TotalMilliseconds);
        }
    }
}
