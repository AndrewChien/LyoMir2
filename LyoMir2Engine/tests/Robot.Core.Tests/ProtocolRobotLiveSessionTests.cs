using System.Net;
using System.Net.Sockets;
using System.Text;
using Robot.Core;
using RobotSvr.Host;
using SystemModule;

namespace Robot.Core.Tests;

public sealed class ProtocolRobotLiveSessionTests
{
    static ProtocolRobotLiveSessionTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public async Task SessionUsesRealLoginSelectionAndGameGateTcpBeforeSendingCoreCommand()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var loginListener = StartListener();
        using var selectListener = StartListener();
        using var gameListener = StartListener();
        int loginPort = LocalPort(loginListener);
        int selectPort = LocalPort(selectListener);
        int gamePort = LocalPort(gameListener);

        Task login = RunLoginGateAsync(loginListener, selectPort, timeout.Token);
        Task select = RunSelectGateAsync(selectListener, gamePort, timeout.Token);
        Task<ClientPacket> game = RunGameGateAsync(gameListener, timeout.Token);

        var options = new ProtocolLoginOptions(
            "127.0.0.1",
            loginPort,
            "robot-account",
            "robot-password",
            "robot-character",
            null,
            20,
            5000);
        var configuration = new RobotConfiguration(new RobotIdentity(77), 42);

        await using ProtocolRobotSession session = await ProtocolRobotSession.ConnectAsync(
            options,
            configuration,
            timeout.Token);
        bool submitted = false;
        for (var attempt = 0; attempt < 50 && !submitted; attempt++)
        {
            submitted = await session.RunDecisionOnceAsync(timeout.Token);
        }

        Assert.True(submitted);
        ClientPacket command = await game;
        await Task.WhenAll(login, select);
        Assert.Equal(Grobal2.CM_WALK, command.Ident);
        int x = command.Recog & ushort.MaxValue;
        int y = (int)((uint)command.Recog >> 16);
        Assert.InRange(Math.Abs(x - 100), 0, 1);
        Assert.InRange(Math.Abs(y - 100), 0, 1);
        Assert.NotEqual((100, 100), (x, y));
    }

    [Fact]
    public void LiveOptionsRequireExplicitModeAndCredentials()
    {
        Assert.False(RobotHostOptions.TryParse(
            ["--account", "a"],
            out _,
            out string implicitError));
        Assert.Contains("--live", implicitError, StringComparison.Ordinal);

        Assert.False(RobotHostOptions.TryParse(
            ["--live", "--account", "a", "--password", "p"],
            out _,
            out string missingError));
        Assert.Contains("--character", missingError, StringComparison.Ordinal);

        Assert.True(RobotHostOptions.TryParse(
            ["--live", "--account", "a", "--password", "p", "--character", "c"],
            out RobotHostOptions options,
            out string error),
            error);
        Assert.NotNull(options.Live);
        Assert.Equal("127.0.0.1", options.Live.LoginHost);
        Assert.Equal(7000, options.Live.LoginPort);
        Assert.False(options.UseBuiltInScenario);
    }

    [Fact]
    public void LiveOptionsExposeValidatedReconnectPolicy()
    {
        Assert.True(RobotHostOptions.TryParse(
            [
                "--live",
                "--account", "a",
                "--password", "p",
                "--character", "c",
                "--reconnect-max-attempts", "7",
                "--reconnect-base-delay-ms", "125"
            ],
            out RobotHostOptions options,
            out string error),
            error);

        Assert.NotNull(options.Live);
        Assert.Equal(7, options.Live.LoginTemplate.ReconnectMaxAttempts);
        Assert.Equal(125, options.Live.LoginTemplate.ReconnectBaseDelayMilliseconds);

        Assert.False(RobotHostOptions.TryParse(
            [
                "--live",
                "--account", "a",
                "--password", "p",
                "--character", "c",
                "--reconnect-max-attempts", "101"
            ],
            out _,
            out string attemptsError));
        Assert.Contains("0..100", attemptsError, StringComparison.Ordinal);
    }
    private static async Task RunLoginGateAsync(
        TcpListener listener,
        int selectPort,
        CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        var peer = new FakeGatewayPeer(client);
        string login = await peer.ReadClientPayloadAsync(cancellationToken);
        AssertMessage(login, Grobal2.CM_IDPASSWORD, "robot-account/robot-password");
        await peer.SendServerMessageAsync(
            Grobal2.SM_PASSOK_SELECTSERVER,
            "TestServer/",
            cancellationToken: cancellationToken);

        string select = await peer.ReadClientPayloadAsync(cancellationToken);
        AssertMessage(select, Grobal2.CM_SELECTSERVER, "TestServer");
        await peer.SendServerMessageAsync(
            Grobal2.SM_SELECTSERVER_OK,
            $"127.0.0.1/{selectPort}/12345",
            cancellationToken: cancellationToken);
    }

    private static async Task RunSelectGateAsync(
        TcpListener listener,
        int gamePort,
        CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        var peer = new FakeGatewayPeer(client);
        string query = await peer.ReadClientPayloadAsync(cancellationToken);
        AssertMessage(query, Grobal2.CM_QUERYCHR, "robot-account/12345");
        await peer.SendServerMessageAsync(
            Grobal2.SM_QUERYCHR,
            "robot-character/0/0/1/0/",
            cancellationToken: cancellationToken);

        string select = await peer.ReadClientPayloadAsync(cancellationToken);
        AssertMessage(select, Grobal2.CM_SELCHR, "robot-account/robot-character");
        await peer.SendServerMessageAsync(
            Grobal2.SM_STARTPLAY,
            $"127.0.0.1/{gamePort}",
            cancellationToken: cancellationToken);
    }

    private static async Task<ClientPacket> RunGameGateAsync(
        TcpListener listener,
        CancellationToken cancellationToken)
    {
        using TcpClient client = await listener.AcceptTcpClientAsync(cancellationToken);
        var peer = new FakeGatewayPeer(client);
        string runLoginPayload = await peer.ReadClientPayloadAsync(cancellationToken);
        Assert.Equal(
            $"**robot-account/robot-character/12345/{Grobal2.CLIENT_VERSION_NUMBER}/0",
            EDcode.DeCodeString(runLoginPayload));
        await peer.SendServerMessageAsync(
            Grobal2.SM_LOGON,
            string.Empty,
            recog: 9001,
            param: 100,
            tag: 100,
            cancellationToken: cancellationToken);

        string commandPayload = await peer.ReadClientPayloadAsync(cancellationToken);
        return EDcode.DecodePacket(commandPayload[..Grobal2.DEFBLOCKSIZE]);
    }

    private static void AssertMessage(string payload, int ident, string body)
    {
        ClientPacket packet = EDcode.DecodePacket(payload[..Grobal2.DEFBLOCKSIZE]);
        Assert.Equal(ident, packet.Ident);
        Assert.Equal(body, EDcode.DeCodeString(payload[Grobal2.DEFBLOCKSIZE..]));
    }

    private static TcpListener StartListener()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return listener;
    }

    private static int LocalPort(TcpListener listener)
    {
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private sealed class FakeGatewayPeer
    {
        private readonly NetworkStream _stream;
        private readonly List<byte> _pending = [];
        private readonly Encoding _encoding = Encoding.GetEncoding("gb2312");

        public FakeGatewayPeer(TcpClient client)
        {
            _stream = client.GetStream();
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
            string body,
            int recog = 0,
            int param = 0,
            int tag = 0,
            int series = 0,
            CancellationToken cancellationToken = default)
        {
            ClientPacket packet = Grobal2.MakeDefaultMsg(ident, recog, param, tag, series);
            string payload = EDcode.EncodeMessage(packet) +
                (body.Length == 0 ? string.Empty : EDcode.EncodeString(body));
            byte[] bytes = _encoding.GetBytes($"#{payload}!");
            await _stream.WriteAsync(bytes, cancellationToken);
            await _stream.FlushAsync(cancellationToken);
        }
    }
}
