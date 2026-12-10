using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using System.Net;
using System.Net.Sockets;
using SystemModule.Sockets;

namespace Performance.Benchmarks;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
public class Phase2ClientSocketTransportBenchmarks
{
    private LoopbackTransportPair _legacy = null!;
    private LoopbackTransportPair _modern = null!;

    [GlobalSetup]
    public void Setup()
    {
        _legacy = LoopbackTransportPair.CreateAsync(ClientSocketTransportMode.LegacyApm)
            .GetAwaiter()
            .GetResult();
        _modern = LoopbackTransportPair.CreateAsync(ClientSocketTransportMode.SocketAsyncEventArgs)
            .GetAwaiter()
            .GetResult();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _legacy.Dispose();
        _modern.Dispose();
    }

    [Benchmark(Baseline = true)]
    public Task<int> LegacyApmRoundTrip() => _legacy.RoundTripAsync();

    [Benchmark]
    public Task<int> SocketAsyncEventArgsRoundTrip() => _modern.RoundTripAsync();

    private sealed class LoopbackTransportPair : IDisposable
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);
        private readonly TcpListener _listener;
        private readonly IClientScoket _client;
        private readonly CancellationTokenSource _stopping;
        private readonly Task _echoTask;
        private readonly byte[] _payload;
        private RoundTripWaiter? _pending;

        private LoopbackTransportPair(
            TcpListener listener,
            IClientScoket client,
            CancellationTokenSource stopping,
            Task echoTask)
        {
            _listener = listener;
            _client = client;
            _stopping = stopping;
            _echoTask = echoTask;
            _payload = Enumerable.Range(0, 256).Select(static value => (byte)value).ToArray();
            _client.ReceivedDatagram += OnReceived;
            _client.OnDisconnected += OnDisconnected;
            _client.OnError += OnError;
        }

        public static async Task<LoopbackTransportPair> CreateAsync(ClientSocketTransportMode mode)
        {
            var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            var stopping = new CancellationTokenSource();
            Task echoTask = EchoAsync(listener, stopping.Token);
            var client = new IClientScoket(mode);
            var connected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            client.OnConnected += (_, _) => connected.TrySetResult();
            int port = ((IPEndPoint)listener.LocalEndpoint).Port;
            client.Connect("127.0.0.1", port);
            await connected.Task.WaitAsync(Timeout);
            return new LoopbackTransportPair(listener, client, stopping, echoTask);
        }

        public Task<int> RoundTripAsync()
        {
            var waiter = new RoundTripWaiter(_payload.Length);
            if (Interlocked.CompareExchange(ref _pending, waiter, null) != null)
            {
                throw new InvalidOperationException("Only one benchmark round trip may be active per transport.");
            }

            _client.Send(_payload);
            return waiter.Completion.Task.WaitAsync(Timeout);
        }

        public void Dispose()
        {
            _client.Disconnect();
            _stopping.Cancel();
            _listener.Stop();
            try
            {
                _echoTask.Wait(Timeout);
            }
            catch (AggregateException exception) when (
                exception.InnerExceptions.All(static inner =>
                    inner is OperationCanceledException || inner is SocketException))
            {
            }
            _stopping.Dispose();
        }

        private void OnReceived(object sender, DSCClientDataInEventArgs e)
        {
            RoundTripWaiter? waiter = Volatile.Read(ref _pending);
            if (waiter == null || !waiter.Add(e.BuffLen))
            {
                return;
            }

            if (ReferenceEquals(Interlocked.CompareExchange(ref _pending, null, waiter), waiter))
            {
                waiter.Completion.TrySetResult(waiter.ReceivedBytes);
            }
        }

        private void OnDisconnected(object sender, DSCClientConnectedEventArgs e)
        {
            RoundTripWaiter? waiter = Interlocked.Exchange(ref _pending, null);
            waiter?.Completion.TrySetException(new IOException("Loopback transport disconnected."));
        }

        private void OnError(object sender, DSCClientErrorEventArgs e)
        {
            RoundTripWaiter? waiter = Interlocked.Exchange(ref _pending, null);
            waiter?.Completion.TrySetException(e.exception);
        }

        private static async Task EchoAsync(TcpListener listener, CancellationToken cancellationToken)
        {
            using Socket socket = await listener.AcceptSocketAsync(cancellationToken);
            var buffer = new byte[4096];
            while (!cancellationToken.IsCancellationRequested)
            {
                int received = await socket.ReceiveAsync(
                    buffer.AsMemory(),
                    SocketFlags.None,
                    cancellationToken);
                if (received == 0)
                {
                    return;
                }

                int offset = 0;
                while (offset < received)
                {
                    int sent = await socket.SendAsync(
                        buffer.AsMemory(offset, received - offset),
                        SocketFlags.None,
                        cancellationToken);
                    if (sent == 0)
                    {
                        return;
                    }
                    offset += sent;
                }
            }
        }

        private sealed class RoundTripWaiter
        {
            private readonly int _expectedBytes;
            private int _receivedBytes;

            public RoundTripWaiter(int expectedBytes)
            {
                _expectedBytes = expectedBytes;
                Completion = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            public TaskCompletionSource<int> Completion { get; }

            public int ReceivedBytes => Volatile.Read(ref _receivedBytes);

            public bool Add(int bytes)
            {
                int received = Interlocked.Add(ref _receivedBytes, bytes);
                if (received < _expectedBytes)
                {
                    return false;
                }

                return received >= _expectedBytes;
            }
        }
    }
}
