using System.Text;
using SystemModule;

namespace RobotSvr.Host;

public readonly record struct ProtocolGatewayMessage
{
    public ProtocolGatewayMessage(ClientPacket packet, string encodedBody)
        : this(packet, (encodedBody ?? string.Empty).AsMemory())
    {
    }

    private ProtocolGatewayMessage(ClientPacket packet, ReadOnlyMemory<char> encodedBody)
    {
        Packet = packet;
        EncodedBody = encodedBody;
    }

    public ClientPacket Packet { get; }
    public ReadOnlyMemory<char> EncodedBody { get; }

    static ProtocolGatewayMessage()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public string DecodeBody()
    {
        return EncodedBody.IsEmpty ? string.Empty : EDcode.DeCodeString(EncodedBody.Span);
    }

    public static ProtocolGatewayMessage Decode(string payload)
    {
        ArgumentNullException.ThrowIfNull(payload);
        if (payload.Length < Grobal2.DEFBLOCKSIZE)
        {
            throw new InvalidDataException("Gateway message does not contain a complete default packet.");
        }

        if (!EDcode.TryDecodePacket(payload.AsSpan(0, Grobal2.DEFBLOCKSIZE), out ClientPacket packet))
        {
            throw new InvalidDataException("Gateway message contains an invalid default packet.");
        }

        return new ProtocolGatewayMessage(packet, payload.AsMemory(Grobal2.DEFBLOCKSIZE));
    }
}
