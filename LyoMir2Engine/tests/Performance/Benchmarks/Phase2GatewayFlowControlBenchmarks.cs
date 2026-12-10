using System.Buffers;
using System.Threading.Channels;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using GameGate;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2GatewayFlowControlBenchmarks
{
    private const int Operations = 64;
    private readonly byte[] _payload = Enumerable.Range(0, 256)
        .Select(static value => (byte)(value * 17))
        .ToArray();
    private Channel<TMessageData> _legacy = null!;
    private SessionManager _sessions = null!;
    private ServerManager _bounded = null!;
    private TSessionInfo _session = null!;

    [GlobalSetup]
    public void Setup()
    {
        _legacy = Channel.CreateUnbounded<TMessageData>();
        _sessions = new SessionManager(ArrayPool<byte>.Shared);
        var options = new GatewayFlowControlOptions
        {
            Enabled = true,
            IngressQueueCapacity = 8_192,
            IngressCommandsPerConnection = 64,
            IngressMaxFrameBytes = 10_240,
            ServerMessageQueueCapacity = 128,
            ClientSendQueueCapacity = 128,
            OutboundMessagesPerConnection = 64,
            OutboundBytesPerConnection = 8 * 1024 * 1024,
            OutboundGlobalBytes = 64 * 1024 * 1024,
            OutboundMaxFrameBytes = 4 * 1024 * 1024,
            BacklogTimeout = TimeSpan.FromSeconds(5)
        };
        _bounded = new ServerManager(options, _sessions);
        _session = new TSessionInfo { SessionId = 1 };

        LegacyUnboundedIngressRoundTrip();
        BoundedPerConnectionIngressRoundTrip();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _bounded.Stop();
        _sessions.Stop();
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = Operations)]
    public int LegacyUnboundedIngressRoundTrip()
    {
        int consumed = 0;
        for (int index = 0; index < Operations; index++)
        {
            byte[] owned = new byte[_payload.Length];
            Buffer.BlockCopy(_payload, 0, owned, 0, owned.Length);
            if (!_legacy.Writer.TryWrite(new TMessageData
                {
                    MessageId = 1,
                    Buffer = owned,
                    BufferLen = owned.Length
                })
                || !_legacy.Reader.TryRead(out TMessageData message))
            {
                throw new InvalidOperationException("Legacy channel round trip failed.");
            }
            consumed += message.BufferLen;
        }
        return consumed;
    }

    [Benchmark(OperationsPerInvoke = Operations)]
    public int BoundedPerConnectionIngressRoundTrip()
    {
        int consumed = 0;
        for (int index = 0; index < Operations; index++)
        {
            if (!_bounded.TrySendQueue(_session, _payload)
                || !_bounded.TryReadForValidation(out TMessageData message))
            {
                throw new InvalidOperationException("Bounded ingress round trip failed.");
            }
            consumed += message.BufferLen;
        }
        return consumed;
    }
}
