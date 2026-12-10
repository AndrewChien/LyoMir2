using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Robot.Core;
using RobotSvr.Host;
using SystemModule;

namespace Robot.Core.Tests;

public sealed class ProtocolRobotEndToEndAcceptanceTests
{
    static ProtocolRobotEndToEndAcceptanceTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public async Task RealSocketLifecycleLogsInMovesFightsReconnectsAndStopsGracefully()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var loginListener = StartListener();
        using var selectListener = StartListener();
        using var gameListener = StartListener();
        int loginPort = LocalPort(loginListener);
        int selectPort = LocalPort(selectListener);
        int gamePort = LocalPort(gameListener);

        Task loginGate = RunRepeatedLoginGateAsync(loginListener, selectPort, 2, timeout.Token);
        Task selectGate = RunRepeatedSelectGateAsync(selectListener, gamePort, 2, timeout.Token);
        var firstMove = NewSignal<ClientPacket>();
        var firstAttack = NewSignal<ClientPacket>();
        var secondMove = NewSignal<ClientPacket>();
        var gracefulClose = NewSignal();
        Task gameGate = RunGameGateLifecycleAsync(
            gameListener,
            firstMove,
            firstAttack,
            secondMove,
            gracefulClose,
            timeout.Token);

        var login = new ProtocolLoginOptions(
            "127.0.0.1",
            loginPort,
            "robot-account",
            "robot-password",
            "robot-character",
            null,
            DecisionIntervalMilliseconds: 10,
            OperationTimeoutMilliseconds: 5000,
            ReconnectMaxAttempts: 3,
            ReconnectBaseDelayMilliseconds: 10);
        var configuration = new RobotConfiguration(
            new RobotIdentity(77),
            42,
            new RobotBehaviorConfig
            {
                WanderIntervalTicks = 1,
                WanderRadius = 3,
                AttackRange = 1
            });

        await using ResilientProtocolRobotSession session =
            await ResilientProtocolRobotSession.ConnectAsync(login, configuration, timeout.Token);
        using var receiveStop = CancellationTokenSource.CreateLinkedTokenSource(timeout.Token);
        Task receive = session.RunReceiveAsync(receiveStop.Token);

        await DriveDecisionsUntilAsync(session, firstMove.Task, timeout.Token);
        Assert.Equal(Grobal2.CM_WALK, (await firstMove.Task).Ident);

        await DriveDecisionsUntilAsync(session, firstAttack.Task, timeout.Token);
        Assert.Equal(Grobal2.CM_HIT, (await firstAttack.Task).Ident);

        await DriveDecisionsUntilAsync(session, secondMove.Task, timeout.Token);
        Assert.Equal(Grobal2.CM_WALK, (await secondMove.Task).Ident);
        Assert.Equal(1, session.ReconnectCount);
        Assert.True(session.CommandCount >= 3);

        receiveStop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => receive);
        await session.DisposeAsync();
        await gracefulClose.Task.WaitAsync(timeout.Token);
        await Task.WhenAll(loginGate, selectGate, gameGate);
    }

    [Fact]
    public async Task ReconnectBackoffHonorsCancellationBeforeNextAttempt()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var loginListener = StartListener();
        using var selectListener = StartListener();
        using var gameListener = StartListener();
        int selectPort = LocalPort(selectListener);
        int gamePort = LocalPort(gameListener);

        Task loginGate = RunRepeatedLoginGateAsync(loginListener, selectPort, 1, timeout.Token);
        Task selectGate = RunRepeatedSelectGateAsync(selectListener, gamePort, 1, timeout.Token);
        Task gameGate = RunDisconnectingGameGateAsync(gameListener, timeout.Token);
        var login = new ProtocolLoginOptions(
            "127.0.0.1",
            LocalPort(loginListener),
            "robot-account",
            "robot-password",
            "robot-character",
            null,
            10,
            5000,
            ReconnectMaxAttempts: 100,
            ReconnectBaseDelayMilliseconds: 1000);

        await using ResilientProtocolRobotSession session = await ResilientProtocolRobotSession.ConnectAsync(
            login,
            new RobotConfiguration(new RobotIdentity(88), 7),
            timeout.Token);
        using var receiveStop = new CancellationTokenSource();
        Task receive = session.RunReceiveAsync(receiveStop.Token);
        await gameGate;
        receiveStop.CancelAfter(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => receive);
        Assert.Equal(0, session.ReconnectCount);
        await Task.WhenAll(loginGate, selectGate);
    }

    [Fact]
    public async Task ReconnectFailsExplicitlyAfterConfiguredAttemptsAreExhausted()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var loginListener = StartListener();
        using var selectListener = StartListener();
        using var gameListener = StartListener();
        int selectPort = LocalPort(selectListener);
        int gamePort = LocalPort(gameListener);

        Task loginGate = RunRepeatedLoginGateAsync(loginListener, selectPort, 1, timeout.Token);
        Task selectGate = RunRepeatedSelectGateAsync(selectListener, gamePort, 1, timeout.Token);
        Task gameGate = RunDisconnectingGameGateAsync(gameListener, timeout.Token);
        var login = new ProtocolLoginOptions(
            "127.0.0.1",
            LocalPort(loginListener),
            "robot-account",
            "robot-password",
            "robot-character",
            null,
            10,
            5000,
            ReconnectMaxAttempts: 2,
            ReconnectBaseDelayMilliseconds: 10);

        await using ResilientProtocolRobotSession session = await ResilientProtocolRobotSession.ConnectAsync(
            login,
            new RobotConfiguration(new RobotIdentity(89), 8),
            timeout.Token);
        await Task.WhenAll(loginGate, selectGate, gameGate);
        loginListener.Stop();

        IOException failure = await Assert.ThrowsAsync<IOException>(
            () => session.RunReceiveAsync(timeout.Token));

        Assert.Contains("2 attempts", failure.Message, StringComparison.Ordinal);
        Assert.Equal(0, session.ReconnectCount);
    }
    private static async Task DriveDecisionsUntilAsync(
        IProtocolRobotSession session,
        Task signal,
        CancellationToken cancellationToken)
    {
        while (!signal.IsCompleted)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = await session.RunDecisionOnceAsync(cancellationToken);
            await Task.Delay(5, cancellationToken);
        }

        await signal.WaitAsync(cancellationToken);
    }

    private static async Task RunRepeatedLoginGateAsync(
        TcpListener listener,
        int selectPort,
        int count,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < count; index++)
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
            var peer = new FakeGatewayPeer(client);
            AssertMessage(
                await peer.ReadClientPayloadAsync(cancellationToken),
                Grobal2.CM_IDPASSWORD,
                "robot-account/robot-password");
            await peer.SendServerMessageAsync(
                Grobal2.SM_PASSOK_SELECTSERVER,
                EDcode.EncodeString("TestServer/"),
                cancellationToken: cancellationToken);
            AssertMessage(
                await peer.ReadClientPayloadAsync(cancellationToken),
                Grobal2.CM_SELECTSERVER,
                "TestServer");
            await peer.SendServerMessageAsync(
                Grobal2.SM_SELECTSERVER_OK,
                EDcode.EncodeString($"127.0.0.1/{selectPort}/12345"),
                cancellationToken: cancellationToken);
        }
    }

    private static async Task RunRepeatedSelectGateAsync(
        TcpListener listener,
        int gamePort,
        int count,
        CancellationToken cancellationToken)
    {
        for (var index = 0; index < count; index++)
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
            var peer = new FakeGatewayPeer(client);
            AssertMessage(
                await peer.ReadClientPayloadAsync(cancellationToken),
                Grobal2.CM_QUERYCHR,
                "robot-account/12345");
            await peer.SendServerMessageAsync(
                Grobal2.SM_QUERYCHR,
                EDcode.EncodeString("robot-character/0/0/1/0/"),
                cancellationToken: cancellationToken);
            AssertMessage(
                await peer.ReadClientPayloadAsync(cancellationToken),
                Grobal2.CM_SELCHR,
                "robot-account/robot-character");
            await peer.SendServerMessageAsync(
                Grobal2.SM_STARTPLAY,
                EDcode.EncodeString($"127.0.0.1/{gamePort}"),
                cancellationToken: cancellationToken);
        }
    }

    private static async Task RunGameGateLifecycleAsync(
        TcpListener listener,
        TaskCompletionSource<ClientPacket> firstMove,
        TaskCompletionSource<ClientPacket> firstAttack,
        TaskCompletionSource<ClientPacket> secondMove,
        TaskCompletionSource gracefulClose,
        CancellationToken cancellationToken)
    {
        using (TcpClient first = await listener.AcceptTcpClientAsync(cancellationToken))
        {
            var peer = new FakeGatewayPeer(first);
            await AcceptGameLoginAsync(peer, cancellationToken);
            ClientPacket move = await peer.ReadClientPacketAsync(cancellationToken);
            firstMove.TrySetResult(move);

            byte[] descriptor = new byte[8];
            BinaryPrimitives.WriteInt32LittleEndian(descriptor, Grobal2.MakeMonsterFeature(20, 0, 1));
            await peer.SendServerMessageAsync(
                Grobal2.SM_TURN,
                EDcode.EncodeBuffer(descriptor, descriptor.Length),
                recog: 700,
                param: 101,
                tag: 100,
                cancellationToken: cancellationToken);
            ClientPacket attack = await peer.ReadClientPacketAsync(cancellationToken);
            firstAttack.TrySetResult(attack);
        }

        using TcpClient second = await listener.AcceptTcpClientAsync(cancellationToken);
        var secondPeer = new FakeGatewayPeer(second);
        await AcceptGameLoginAsync(secondPeer, cancellationToken);
        secondMove.TrySetResult(await secondPeer.ReadClientPacketAsync(cancellationToken));
        await secondPeer.WaitForCloseAsync(cancellationToken);
        gracefulClose.TrySetResult();
    }

    private static async Task RunDisconnectingGameGateAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        var peer = new FakeGatewayPeer(client);
        await AcceptGameLoginAsync(peer, cancellationToken);
    }

    private static async Task AcceptGameLoginAsync(
        FakeGatewayPeer peer,
        CancellationToken cancellationToken)
    {
        string payload = await peer.ReadClientPayloadAsync(cancellationToken);
        Assert.Equal(
            $"**robot-account/robot-character/12345/{Grobal2.CLIENT_VERSION_NUMBER}/0",
            EDcode.DeCodeString(payload));
        await peer.SendServerMessageAsync(
            Grobal2.SM_LOGON,
            string.Empty,
            recog: 9001,
            param: 100,
            tag: 100,
            cancellationToken: cancellationToken);
    }

    private static void AssertMessage(string payload, int ident, string body)
    {
        ClientPacket packet = EDcode.DecodePacket(payload[..Grobal2.DEFBLOCKSIZE]);
        Assert.Equal(ident, packet.Ident);
        Assert.Equal(body, EDcode.DeCodeString(payload[Grobal2.DEFBLOCKSIZE..]));
    }

    private static TaskCompletionSource NewSignal() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static TaskCompletionSource<T> NewSignal<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private static TcpListener StartListener()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }

    private static int LocalPort(TcpListener listener) =>
        ((IPEndPoint)listener.LocalEndpoint).Port;

    private sealed class FakeGatewayPeer
    {
        private readonly NetworkStream _stream;
        private readonly List<byte> _pending = [];
        private readonly Encoding _encoding = Encoding.GetEncoding("gb2312");

        public FakeGatewayPeer(TcpClient client)
        {
            _stream = client.GetStream();
        }

        public async Task<ClientPacket> ReadClientPacketAsync(CancellationToken cancellationToken)
        {
            string payload = await ReadClientPayloadAsync(cancellationToken);
            return EDcode.DecodePacket(payload[..Grobal2.DEFBLOCKSIZE]);
        }

        public async Task<string> ReadClientPayloadAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                int start = _pending.IndexOf((byte)'#');
                if (start >= 0)
                {
                    int end = _pending.IndexOf((byte)'!', start + 1);
                    if (end >= 0)
                    {
                        byte[] frame = _pending.GetRange(start + 1, end - start - 1).ToArray();
                        _pending.RemoveRange(0, end + 1);
                        Assert.True(frame.Length >= 1);
                        return _encoding.GetString(frame, 1, frame.Length - 1);
                    }
                }

                byte[] buffer = new byte[1024];
                int read = await _stream.ReadAsync(buffer, cancellationToken);
                if (read == 0)
                {
                    throw new EndOfStreamException();
                }

                for (var index = 0; index < read; index++)
                {
                    _pending.Add(buffer[index]);
                }
            }
        }

        public async Task SendServerMessageAsync(
            int ident,
            string encodedBody,
            int recog = 0,
            int param = 0,
            int tag = 0,
            int series = 0,
            CancellationToken cancellationToken = default)
        {
            ClientPacket packet = Grobal2.MakeDefaultMsg(ident, recog, param, tag, series);
            string payload = EDcode.EncodeMessage(packet) + encodedBody;
            byte[] bytes = _encoding.GetBytes($"#{payload}!");
            await _stream.WriteAsync(bytes, cancellationToken);
            await _stream.FlushAsync(cancellationToken);
        }

        public async Task WaitForCloseAsync(CancellationToken cancellationToken)
        {
            byte[] buffer = new byte[1];
            while (await _stream.ReadAsync(buffer, cancellationToken) != 0)
            {
            }
        }
    }
}
