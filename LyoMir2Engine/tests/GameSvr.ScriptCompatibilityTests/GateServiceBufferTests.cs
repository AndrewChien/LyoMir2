using SystemModule;
using SystemModule.Packages;

namespace GameSvr.ScriptCompatibilityTests;

public sealed class GateServiceBufferTests
{
    [Fact]
    public void ReadPacketHeaderMatchesPacketBinaryLayout()
    {
        PacketHeader expected = new()
        {
            PacketCode = 0xAA55CC33,
            Socket = -123456,
            SocketIdx = 43210,
            Ident = 32100,
            UserIndex = 987654321,
            PackLength = 4096
        };

        byte[] buffer = expected.GetBuffer();
        PacketHeader actual = GateService.ReadPacketHeader(buffer);

        Assert.Equal(PacketHeader.PacketSize, buffer.Length);
        Assert.Equal(expected.PacketCode, actual.PacketCode);
        Assert.Equal(expected.Socket, actual.Socket);
        Assert.Equal(expected.SocketIdx, actual.SocketIdx);
        Assert.Equal(expected.Ident, actual.Ident);
        Assert.Equal(expected.UserIndex, actual.UserIndex);
        Assert.Equal(expected.PackLength, actual.PackLength);
    }

    [Fact]
    public void ReadPacketHeaderHonorsSpanOffset()
    {
        PacketHeader expected = new()
        {
            PacketCode = Grobal2.RUNGATECODE,
            Socket = 42,
            SocketIdx = 7,
            Ident = Grobal2.GM_DATA,
            UserIndex = 99,
            PackLength = 128
        };
        byte[] packet = expected.GetBuffer();
        byte[] combined = new byte[packet.Length + 6];
        packet.CopyTo(combined, 3);

        PacketHeader actual = GateService.ReadPacketHeader(combined.AsSpan(3, PacketHeader.PacketSize));

        Assert.Equal(expected.PacketCode, actual.PacketCode);
        Assert.Equal(expected.Socket, actual.Socket);
        Assert.Equal(expected.SocketIdx, actual.SocketIdx);
        Assert.Equal(expected.Ident, actual.Ident);
        Assert.Equal(expected.UserIndex, actual.UserIndex);
        Assert.Equal(expected.PackLength, actual.PackLength);
    }
}