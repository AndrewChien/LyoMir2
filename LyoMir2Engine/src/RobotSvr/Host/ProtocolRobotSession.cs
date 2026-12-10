using System.Text;
using Robot.Core;
using Robot.ProtocolAdapter;
using SystemModule;

namespace RobotSvr.Host;

public sealed class ProtocolRobotSession : IProtocolRobotSession
{
    private readonly ProtocolGatewayConnection _gameConnection;
    private readonly ProtocolRobotPerceptionState _perceptionState;
    private readonly ProtocolRobotDecisionAdapter _adapter;
    private readonly ProtocolRobotCommandEncoder _encoder = new();
    private long _commandCount;
    private bool _disposed;

    private ProtocolRobotSession(
        ProtocolGatewayConnection gameConnection,
        ProtocolRobotPerceptionState perceptionState,
        ProtocolRobotDecisionAdapter adapter)
    {
        _gameConnection = gameConnection;
        _perceptionState = perceptionState;
        _adapter = adapter;
    }

    static ProtocolRobotSession()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static async Task<ProtocolRobotSession> ConnectAsync(
        ProtocolLoginOptions options,
        RobotConfiguration configuration,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(configuration);
        options.Validate();
        configuration.Validate();

        (string selectHost, int selectPort, int certification) =
            await LoginAsync(options, cancellationToken).ConfigureAwait(false);
        (string gameHost, int gamePort) =
            await SelectCharacterAsync(
                options,
                selectHost,
                selectPort,
                certification,
                cancellationToken).ConfigureAwait(false);

        ProtocolGatewayConnection? game = null;
        try
        {
            game = await ProtocolGatewayConnection.ConnectAsync(
                gameHost,
                gamePort,
                options.OperationTimeoutMilliseconds,
                cancellationToken).ConfigureAwait(false);
            string runLogin = string.Create(
                System.Globalization.CultureInfo.InvariantCulture,
                $"**{options.Account}/{options.Character}/{certification}/{Grobal2.CLIENT_VERSION_NUMBER}/0");
            await game.SendPayloadAsync(EDcode.EncodeString(runLogin), cancellationToken).ConfigureAwait(false);

            ProtocolGatewayMessage logon;
            while (true)
            {
                logon = await ReadMessageAsync(game, options, cancellationToken).ConfigureAwait(false);
                if (logon.Packet.Ident == Grobal2.SM_SENDNOTICE)
                {
                    ClientPacket notice = Grobal2.MakeDefaultMsg(
                        Grobal2.CM_LOGINNOTICEOK,
                        Environment.TickCount,
                        0,
                        0,
                        0);
                    await game.SendPayloadAsync(EDcode.EncodeMessage(notice), cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (logon.Packet.Ident != Grobal2.SM_LOGON)
                {
                    throw Unexpected("GameGate", Grobal2.SM_LOGON, logon.Packet);
                }

                break;
            }

            var runtime = new RobotRuntime(configuration);
            runtime.Start();
            var perceptionState = new ProtocolRobotPerceptionState(logon.Packet.Recog, logon.Packet.Param, logon.Packet.Tag);
            perceptionState.ApplyServerMessage(logon);
            return new ProtocolRobotSession(
                game,
                perceptionState,
                new ProtocolRobotDecisionAdapter(runtime));
        }
        catch
        {
            if (game is not null)
            {
                await game.DisposeAsync().ConfigureAwait(false);
            }
            throw;
        }
    }

    public long CommandCount => Interlocked.Read(ref _commandCount);

    public async Task<bool> RunDecisionOnceAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        RobotPerceptionSnapshot perception = _perceptionState.CaptureNext();
        ProtocolRobotDecisionResult result = _adapter.Decide(perception);
        if (!result.HasCommand)
        {
            return false;
        }

        if (!_encoder.TryEncode(result.Command, perception, out ProtocolWireMessage message))
        {
            return false;
        }

        await _gameConnection.SendPayloadAsync(message.Payload, cancellationToken).ConfigureAwait(false);
        Interlocked.Increment(ref _commandCount);
        _perceptionState.ApplySubmittedPrediction(result.Command, message);
        return true;
    }

    public async Task RunReceiveAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        while (true)
        {
            string payload = await _gameConnection.ReadPayloadAsync(cancellationToken).ConfigureAwait(false);
            _perceptionState.ApplyServerMessage(ProtocolGatewayMessage.Decode(payload));
        }
    }
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _gameConnection.DisposeAsync().ConfigureAwait(false);
    }

    private static async Task<(string Host, int Port, int Certification)> LoginAsync(
        ProtocolLoginOptions options,
        CancellationToken cancellationToken)
    {
        await using ProtocolGatewayConnection login = await ProtocolGatewayConnection.ConnectAsync(
            options.LoginHost,
            options.LoginPort,
            options.OperationTimeoutMilliseconds,
            cancellationToken).ConfigureAwait(false);

        await SendMessageAsync(
            login,
            Grobal2.CM_IDPASSWORD,
            $"{options.Account}/{options.Password}",
            cancellationToken).ConfigureAwait(false);
        ProtocolGatewayMessage passwordAccepted = await ReadExpectedAsync(
            login,
            options,
            "LoginGate",
            Grobal2.SM_PASSOK_SELECTSERVER,
            cancellationToken).ConfigureAwait(false);
        string advertisedServer = FirstPart(passwordAccepted.DecodeBody());
        string server = string.IsNullOrWhiteSpace(options.ServerName)
            ? advertisedServer
            : options.ServerName;
        if (string.IsNullOrWhiteSpace(server))
        {
            throw new InvalidDataException("LoginGate did not advertise a selectable server.");
        }

        await SendMessageAsync(
            login,
            Grobal2.CM_SELECTSERVER,
            server,
            cancellationToken).ConfigureAwait(false);
        ProtocolGatewayMessage selected = await ReadExpectedAsync(
            login,
            options,
            "LoginGate",
            Grobal2.SM_SELECTSERVER_OK,
            cancellationToken).ConfigureAwait(false);
        string[] endpoint = SplitParts(selected.DecodeBody(), 3, "LoginGate selection endpoint");
        return (endpoint[0], ParsePort(endpoint[1]), ParseInteger(endpoint[2], "certification"));
    }

    private static async Task<(string Host, int Port)> SelectCharacterAsync(
        ProtocolLoginOptions options,
        string selectHost,
        int selectPort,
        int certification,
        CancellationToken cancellationToken)
    {
        await using ProtocolGatewayConnection select = await ProtocolGatewayConnection.ConnectAsync(
            selectHost,
            selectPort,
            options.OperationTimeoutMilliseconds,
            cancellationToken).ConfigureAwait(false);
        await SendMessageAsync(
            select,
            Grobal2.CM_QUERYCHR,
            $"{options.Account}/{certification}",
            cancellationToken).ConfigureAwait(false);
        _ = await ReadExpectedAsync(
            select,
            options,
            "SelGate",
            Grobal2.SM_QUERYCHR,
            cancellationToken).ConfigureAwait(false);

        await SendMessageAsync(
            select,
            Grobal2.CM_SELCHR,
            $"{options.Account}/{options.Character}",
            cancellationToken).ConfigureAwait(false);
        ProtocolGatewayMessage started = await ReadExpectedAsync(
            select,
            options,
            "SelGate",
            Grobal2.SM_STARTPLAY,
            cancellationToken).ConfigureAwait(false);
        string[] endpoint = SplitParts(started.DecodeBody(), 2, "GameGate endpoint");
        return (endpoint[0], ParsePort(endpoint[1]));
    }

    private static async ValueTask SendMessageAsync(
        ProtocolGatewayConnection connection,
        int ident,
        string body,
        CancellationToken cancellationToken)
    {
        ClientPacket packet = Grobal2.MakeDefaultMsg(ident, 0, 0, 0, 0);
        string payload = EDcode.EncodeMessage(packet) + EDcode.EncodeString(body);
        await connection.SendPayloadAsync(payload, cancellationToken).ConfigureAwait(false);
    }

    private static async Task<ProtocolGatewayMessage> ReadExpectedAsync(
        ProtocolGatewayConnection connection,
        ProtocolLoginOptions options,
        string stage,
        int expectedIdent,
        CancellationToken cancellationToken)
    {
        ProtocolGatewayMessage message = await ReadMessageAsync(
            connection,
            options,
            cancellationToken).ConfigureAwait(false);
        if (message.Packet.Ident != expectedIdent)
        {
            throw Unexpected(stage, expectedIdent, message.Packet);
        }

        return message;
    }

    private static async Task<ProtocolGatewayMessage> ReadMessageAsync(
        ProtocolGatewayConnection connection,
        ProtocolLoginOptions options,
        CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(options.OperationTimeoutMilliseconds);
        string payload = await connection.ReadPayloadAsync(timeout.Token).ConfigureAwait(false);
        return ProtocolGatewayMessage.Decode(payload);
    }

    private static InvalidDataException Unexpected(
        string stage,
        int expectedIdent,
        ClientPacket actual)
    {
        return new InvalidDataException(
            $"{stage} returned message {actual.Ident}; expected {expectedIdent} (recog={actual.Recog}).");
    }

    private static string FirstPart(string value)
    {
        return value.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? string.Empty;
    }

    private static string[] SplitParts(string value, int minimumCount, string description)
    {
        string[] parts = value.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < minimumCount)
        {
            throw new InvalidDataException($"Invalid {description}: '{value}'.");
        }

        return parts;
    }

    private static int ParsePort(string value)
    {
        int port = ParseInteger(value, "port");
        if (port is < 1 or > ushort.MaxValue)
        {
            throw new InvalidDataException($"Invalid port: '{value}'.");
        }

        return port;
    }

    private static int ParseInteger(string value, string name)
    {
        if (!int.TryParse(
                value,
                System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture,
                out int result))
        {
            throw new InvalidDataException($"Invalid {name}: '{value}'.");
        }

        return result;
    }
}
