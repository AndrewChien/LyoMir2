using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using SystemModule.Sockets;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class Phase2ModernClientSocketTransportTests
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);

    [Fact]
    public void FeatureDefaultsToSaeaAndRetainsExplicitApmRollback()
    {
        Assert.Equal(
            ClientSocketTransportMode.SocketAsyncEventArgs,
            ClientSocketTransportFeature.Parse(null));
        Assert.Equal(
            ClientSocketTransportMode.SocketAsyncEventArgs,
            ClientSocketTransportFeature.Parse("saea"));
        Assert.Equal(
            ClientSocketTransportMode.SocketAsyncEventArgs,
            ClientSocketTransportFeature.Parse("unknown"));
        foreach (string value in new[] { "apm", "legacy", "0", "false", "off" })
        {
            Assert.Equal(
                ClientSocketTransportMode.LegacyApm,
                ClientSocketTransportFeature.Parse(value));
        }
    }

    [Fact]
    public async Task SaeaTransportConnectsReceivesOwnedDatagramsAndSignalsRemoteCloseOnce()
    {
        using var listener = CreateListener();
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var connected = NewCompletionSource();
        var disconnected = NewCompletionSource();
        var received = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        int disconnectCount = 0;
        int errorCount = 0;
        client.OnConnected += (_, _) => connected.TrySetResult();
        client.OnDisconnected += (_, _) =>
        {
            Interlocked.Increment(ref disconnectCount);
            disconnected.TrySetResult();
        };
        client.OnError += (_, _) => Interlocked.Increment(ref errorCount);
        client.ReceivedDatagram += (_, e) => received.TrySetResult(e.Buff);

        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        await connected.Task.WaitAsync(Timeout);
        byte[] expected = Enumerable.Range(0, 700).Select(static value => (byte)value).ToArray();

        await SendAllAsync(server, expected);
        byte[] actual = await received.Task.WaitAsync(Timeout);
        expected.AsSpan().Fill(0xCC);

        Assert.Equal(ClientSocketTransportMode.SocketAsyncEventArgs, client.TransportMode);
        Assert.Equal(700, actual.Length);
        Assert.Equal(Enumerable.Range(0, 700).Select(static value => (byte)value), actual);

        server.Shutdown(SocketShutdown.Both);
        server.Close();
        await disconnected.Task.WaitAsync(Timeout);
        await Task.Delay(50);

        Assert.Equal(1, Volatile.Read(ref disconnectCount));
        Assert.Equal(0, Volatile.Read(ref errorCount));
        Assert.False(client.IsConnected);
        client.Disconnect();
    }

    [Fact]
    public async Task SaeaSendPumpCompletesLargePartialSendBeforeFollowingFrame()
    {
        using var listener = CreateListener();
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var connected = NewCompletionSource();
        client.OnConnected += (_, _) => connected.TrySetResult();

        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        server.ReceiveBufferSize = 1024;
        await connected.Task.WaitAsync(Timeout);

        byte[] first = GC.AllocateUninitializedArray<byte>(4 * 1024 * 1024);
        for (int i = 0; i < first.Length; i++)
        {
            first[i] = (byte)(i * 31);
        }
        byte[] second = Enumerable.Range(0, 257).Select(static value => (byte)(255 - value)).ToArray();
        byte[] expected = new byte[first.Length + second.Length];
        first.CopyTo(expected, 0);
        second.CopyTo(expected, first.Length);

        client.Send(first);
        client.Send(second);
        await Task.Delay(50);
        byte[] actual = await ReceiveExactlyAsync(server, expected.Length);

        Assert.Equal(expected, actual);
        client.Disconnect();
    }

    [Fact]
    public async Task SaeaTransportCanReconnectWithoutOldCompletionCorruptingNewConnection()
    {
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        int connectedCount = 0;
        var secondConnected = NewCompletionSource();
        var received = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.OnConnected += (_, _) =>
        {
            if (Interlocked.Increment(ref connectedCount) == 2)
            {
                secondConnected.TrySetResult();
            }
        };
        client.ReceivedDatagram += (_, e) => received.TrySetResult(e.Buff);

        using (var firstListener = CreateListener())
        {
            client.Connect("127.0.0.1", GetPort(firstListener));
            using Socket firstServer = await firstListener.AcceptSocketAsync().WaitAsync(Timeout);
            await WaitUntilAsync(() => Volatile.Read(ref connectedCount) == 1);
            client.Disconnect();
        }

        using var secondListener = CreateListener();
        client.Connect("127.0.0.1", GetPort(secondListener));
        using Socket secondServer = await secondListener.AcceptSocketAsync().WaitAsync(Timeout);
        await secondConnected.Task.WaitAsync(Timeout);
        byte[] expected = { 9, 8, 7, 6, 5 };
        await SendAllAsync(secondServer, expected);

        Assert.Equal(expected, await received.Task.WaitAsync(Timeout));
        Assert.True(client.IsConnected);
        client.Disconnect();
    }

    [Fact]
    public async Task SaeaConnectFailureRaisesOneErrorAndAllowsReconnect()
    {
        int unavailablePort;
        using (var unavailable = CreateListener())
        {
            unavailablePort = GetPort(unavailable);
        }

        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var failed = NewCompletionSource();
        var connected = NewCompletionSource();
        int errorCount = 0;
        int disconnectCount = 0;
        client.OnError += (_, _) =>
        {
            Interlocked.Increment(ref errorCount);
            failed.TrySetResult();
        };
        client.OnDisconnected += (_, _) => Interlocked.Increment(ref disconnectCount);
        client.OnConnected += (_, _) => connected.TrySetResult();

        client.Connect("127.0.0.1", unavailablePort);
        await failed.Task.WaitAsync(Timeout);
        await Task.Delay(50);

        Assert.Equal(1, Volatile.Read(ref errorCount));
        Assert.Equal(0, Volatile.Read(ref disconnectCount));
        Assert.False(client.IsBusy);
        Assert.False(client.IsConnected);

        using var listener = CreateListener();
        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        await connected.Task.WaitAsync(Timeout);

        Assert.True(client.IsConnected);
        Assert.False(client.IsBusy);
        client.Disconnect();
    }

    [Fact]
    public async Task SaeaSendPumpRejectsBoundedOverflowInsteadOfGrowingWithoutLimit()
    {
        using var listener = CreateListener();
        listener.Server.ReceiveBufferSize = 1024;
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var connected = NewCompletionSource();
        var disconnected = NewCompletionSource();
        var failed = NewCompletionSource();
        int errorCount = 0;
        client.OnConnected += (_, _) => connected.TrySetResult();
        client.OnDisconnected += (_, _) => disconnected.TrySetResult();
        client.OnError += (_, e) =>
        {
            if (e.ErrorCode == SocketError.NoBufferSpaceAvailable)
            {
                Interlocked.Increment(ref errorCount);
                failed.TrySetResult();
            }
        };

        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        server.ReceiveBufferSize = 1024;
        await connected.Task.WaitAsync(Timeout);

        byte[] frame = GC.AllocateUninitializedArray<byte>(4 * 1024 * 1024);
        for (int i = 0; i < 256 && !failed.Task.IsCompleted; i++)
        {
            client.Send(frame);
        }

        await failed.Task.WaitAsync(Timeout);
        await disconnected.Task.WaitAsync(Timeout);
        Assert.Equal(1, Volatile.Read(ref errorCount));
        Assert.False(client.IsConnected);
        client.Disconnect();
    }

    [Fact]
    public async Task SaeaSendPumpSerializesConcurrentProducersWithoutInterleavingBuffers()
    {
        const int producerCount = 256;
        const int recordLength = 257;
        using var listener = CreateListener();
        var client = new IClientScoket(ClientSocketTransportMode.SocketAsyncEventArgs);
        var connected = NewCompletionSource();
        client.OnConnected += (_, _) => connected.TrySetResult();

        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        await connected.Task.WaitAsync(Timeout);

        var records = new byte[producerCount][];
        for (int id = 0; id < records.Length; id++)
        {
            byte[] record = GC.AllocateUninitializedArray<byte>(recordLength);
            BinaryPrimitives.WriteInt32LittleEndian(record, id);
            record.AsSpan(sizeof(int)).Fill((byte)id);
            records[id] = record;
        }

        await Task.Run(() => Parallel.For(
            0,
            producerCount,
            id => client.Send(records[id])));
        byte[] received = await ReceiveExactlyAsync(server, producerCount * recordLength);

        var seen = new bool[producerCount];
        for (int offset = 0; offset < received.Length; offset += recordLength)
        {
            ReadOnlySpan<byte> record = received.AsSpan(offset, recordLength);
            int id = BinaryPrimitives.ReadInt32LittleEndian(record);
            Assert.InRange(id, 0, producerCount - 1);
            Assert.False(seen[id], $"Duplicate producer record {id}.");
            seen[id] = true;
            Assert.True(
                record.Slice(sizeof(int)).IndexOfAnyExcept((byte)id) < 0,
                $"Producer record {id} was interleaved or corrupted.");
        }

        Assert.DoesNotContain(seen, static value => !value);
        client.Disconnect();
    }

    [Fact]
    public async Task LegacyApmRollbackStillConnectsSendsAndReceives()
    {
        using var listener = CreateListener();
        var client = new IClientScoket(ClientSocketTransportMode.LegacyApm);
        var connected = NewCompletionSource();
        var received = new TaskCompletionSource<byte[]>(TaskCreationOptions.RunContinuationsAsynchronously);
        client.OnConnected += (_, _) => connected.TrySetResult();
        client.ReceivedDatagram += (_, e) => received.TrySetResult(e.Buff);

        client.Connect("127.0.0.1", GetPort(listener));
        using Socket server = await listener.AcceptSocketAsync().WaitAsync(Timeout);
        await connected.Task.WaitAsync(Timeout);
        byte[] outbound = { 1, 3, 5, 7, 9 };
        byte[] inbound = { 2, 4, 6, 8 };

        client.Send(outbound);
        Assert.Equal(outbound, await ReceiveExactlyAsync(server, outbound.Length));
        await SendAllAsync(server, inbound);
        Assert.Equal(inbound, await received.Task.WaitAsync(Timeout));

        Assert.Equal(ClientSocketTransportMode.LegacyApm, client.TransportMode);
        client.Disconnect();
    }

    [Fact]
    public void SourceAuditKeepsSaeaAsDefaultAndApmOnlyAsRollback()
    {
        string facade = Read("src", "SystemModule", "Sockets", "AsyncSocketClient", "IClientScoket.cs");
        string modern = Read(
            "src", "SystemModule",
            "Sockets",
            "AsyncSocketClient",
            "IClientScoket.SocketAsyncEventArgs.cs");
        string feature = Read(
            "src", "SystemModule",
            "Sockets",
            "AsyncSocketClient",
            "ClientSocketTransportFeature.cs");

        Assert.Contains(": this(ClientSocketTransportFeature.CurrentMode)", facade, StringComparison.Ordinal);
        Assert.Contains("ConnectModern(ip, port);", facade, StringComparison.Ordinal);
        Assert.Contains("SendModern(buffer);", facade, StringComparison.Ordinal);
        Assert.Contains("DisconnectModern();", facade, StringComparison.Ordinal);
        Assert.Contains("SocketAsyncEventArgs", modern, StringComparison.Ordinal);
        Assert.Contains("Socket.ConnectAsync(state.ConnectArgs)", modern, StringComparison.Ordinal);
        Assert.Contains("Socket.ReceiveAsync(state.ReceiveArgs)", modern, StringComparison.Ordinal);
        Assert.Contains("Socket.SendAsync(state.SendArgs)", modern, StringComparison.Ordinal);
        Assert.Contains("state.AdvanceSend(e.BytesTransferred);", modern, StringComparison.Ordinal);
        Assert.Contains("ModernMaximumPendingSendCount = 1024", modern, StringComparison.Ordinal);
        Assert.Contains("ModernMaximumPendingSendBytes = 16 * 1024 * 1024", modern, StringComparison.Ordinal);
        Assert.Contains("SocketError.NoBufferSpaceAvailable", modern, StringComparison.Ordinal);
        Assert.Contains("ConcurrentQueue<byte[]>", modern, StringComparison.Ordinal);
        Assert.Contains("PendingSendCountUnit = 1L << 32", modern, StringComparison.Ordinal);
        Assert.Contains("Interlocked.CompareExchange(ref _pendingSendBudget", modern, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_CLIENT_SOCKET_TRANSPORT", feature, StringComparison.Ordinal);
        Assert.Contains("this.cli.BeginConnect", facade, StringComparison.Ordinal);
        Assert.Contains("soc.BeginReceive", facade, StringComparison.Ordinal);
        Assert.Contains("this.cli.BeginSend", facade, StringComparison.Ordinal);
    }

    [Fact]
    public void ArchitectureInventoryAndPerformanceEvidenceDescribeTheCompletedMigration()
    {
        string inventory = Read(
            "docs", "Architecture",
            "Inventories",
            "GameClientGateGameSvrNetworkFlow.json");
        string adr = Read(
            "docs", "Architecture",
            "ADR",
            "ADR-0105-phase2-saea-client-transport.md");
        string report = Read(
            "tests", "Performance",
            "Baselines",
            "phase2-saea-client-transport-20260714.md");
        string todo = Read("极致性能与统一假人架构改造TODO.md");

        Assert.Contains("\"schemaVersion\": 10", inventory, StringComparison.Ordinal);
        Assert.Contains("\"receiveStateMachine\"", inventory, StringComparison.Ordinal);
        Assert.Contains("\"clientSocketTransport\"", inventory, StringComparison.Ordinal);
        Assert.DoesNotContain("\"id\": \"GAP-03\"", inventory, StringComparison.Ordinal);
        Assert.Contains("LYOMIR2_CLIENT_SOCKET_TRANSPORT", adr, StringComparison.Ordinal);
        Assert.Contains("1,024", adr, StringComparison.Ordinal);
        Assert.Contains("16 MiB", adr, StringComparison.Ordinal);
        Assert.Contains("39.4%", report, StringComparison.Ordinal);
        Assert.Contains("99.9% 区间分离", report, StringComparison.Ordinal);
        Assert.Contains("不把它外推为生产", report, StringComparison.Ordinal);
        Assert.Contains("被拒绝的中间实现", report, StringComparison.Ordinal);
        Assert.Contains("不声明池化接收状态机", report, StringComparison.Ordinal);
        Assert.Contains(
            "- [x] 将旧 `BeginReceive`/回调链统一到现代 `SocketAsyncEventArgs` 或 `System.IO.Pipelines`。",
            todo,
            StringComparison.Ordinal);
    }

    private static TcpListener CreateListener()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }

    private static int GetPort(TcpListener listener) =>
        ((IPEndPoint)listener.LocalEndpoint).Port;

    private static TaskCompletionSource NewCompletionSource() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static async Task SendAllAsync(Socket socket, byte[] buffer)
    {
        int offset = 0;
        while (offset < buffer.Length)
        {
            int sent = await socket.SendAsync(buffer.AsMemory(offset), SocketFlags.None)
                .AsTask()
                .WaitAsync(Timeout);
            Assert.True(sent > 0);
            offset += sent;
        }
    }

    private static async Task<byte[]> ReceiveExactlyAsync(Socket socket, int length)
    {
        var result = new byte[length];
        int offset = 0;
        while (offset < result.Length)
        {
            int received = await socket.ReceiveAsync(result.AsMemory(offset), SocketFlags.None)
                .AsTask()
                .WaitAsync(Timeout);
            Assert.True(received > 0);
            offset += received;
        }
        return result;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        using var cancellation = new CancellationTokenSource(Timeout);
        while (!condition())
        {
            await Task.Delay(10, cancellation.Token);
        }
    }

    private static string Read(params string[] segments) =>
        File.ReadAllText(Path.Combine(new[] { FindRepositoryRoot() }.Concat(segments).ToArray()));

    private static string FindRepositoryRoot()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory);
             directory is not null;
             directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "LyoMir2.sln")))
            {
                return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Unable to locate the repository root.");
    }
}
