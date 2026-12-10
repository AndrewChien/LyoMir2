using System;
using System.Buffers.Binary;
using SystemModule;
using SystemModule.Packages;

namespace GameSvr.Transport
{
    public enum InternalGatewayPacketParseStatus
    {
        Complete,
        InvalidHeader,
        InvalidLength,
        HandlerRejected
    }

    public readonly struct InternalGatewayPacketHeader
    {
        public InternalGatewayPacketHeader(
            uint packetCode,
            int socket,
            ushort socketIdx,
            ushort ident,
            int userIndex,
            int packLength)
        {
            PacketCode = packetCode;
            Socket = socket;
            SocketIdx = socketIdx;
            Ident = ident;
            UserIndex = userIndex;
            PackLength = packLength;
        }

        public uint PacketCode { get; }

        public int Socket { get; }

        public ushort SocketIdx { get; }

        public ushort Ident { get; }

        public int UserIndex { get; }

        public int PackLength { get; }

        public static bool TryRead(
            ReadOnlySpan<byte> source,
            out InternalGatewayPacketHeader header)
        {
            if (source.Length < PacketHeader.PacketSize)
            {
                header = default;
                return false;
            }

            header = new InternalGatewayPacketHeader(
                BinaryPrimitives.ReadUInt32LittleEndian(source),
                BinaryPrimitives.ReadInt32LittleEndian(source.Slice(4, 4)),
                BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(8, 2)),
                BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(10, 2)),
                BinaryPrimitives.ReadInt32LittleEndian(source.Slice(12, 4)),
                BinaryPrimitives.ReadInt32LittleEndian(source.Slice(16, 4)));
            return true;
        }

        public static InternalGatewayPacketHeader Read(ReadOnlySpan<byte> source)
        {
            if (!TryRead(source, out InternalGatewayPacketHeader header))
            {
                throw new ArgumentException("网关协议头长度不足。", nameof(source));
            }
            return header;
        }
    }

    public delegate bool InternalGatewayPacketHandler(
        InternalGatewayPacketHeader header,
        ReadOnlySpan<byte> body);

    /// <summary>
    /// 直接借用连续 payload 解析内部逻辑包。先验证整个 payload，再执行 handler，避免畸形尾包造成部分执行。
    /// </summary>
    public static class InternalGatewayLogicalPacketParser
    {
        public static InternalGatewayPacketParseStatus Consume(
            ReadOnlySpan<byte> payload,
            InternalGatewayPacketHandler handler,
            int maximumPacketLength = int.MaxValue)
        {
            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }
            if (maximumPacketLength < PacketHeader.PacketSize)
            {
                throw new ArgumentOutOfRangeException(nameof(maximumPacketLength));
            }

            InternalGatewayPacketParseStatus validation = Validate(
                payload,
                maximumPacketLength);
            if (validation != InternalGatewayPacketParseStatus.Complete)
            {
                return validation;
            }

            int offset = 0;
            while (offset < payload.Length)
            {
                InternalGatewayPacketHeader header =
                    InternalGatewayPacketHeader.Read(payload.Slice(offset));
                int bodyLength = Math.Abs(header.PackLength);
                ReadOnlySpan<byte> body = payload.Slice(
                    offset + PacketHeader.PacketSize,
                    bodyLength);
                if (!handler(header, body))
                {
                    return InternalGatewayPacketParseStatus.HandlerRejected;
                }
                offset += PacketHeader.PacketSize + bodyLength;
            }

            return InternalGatewayPacketParseStatus.Complete;
        }

        private static InternalGatewayPacketParseStatus Validate(
            ReadOnlySpan<byte> payload,
            int maximumPacketLength)
        {
            int offset = 0;
            while (payload.Length - offset >= PacketHeader.PacketSize)
            {
                InternalGatewayPacketHeader header =
                    InternalGatewayPacketHeader.Read(payload.Slice(offset));
                if (header.PacketCode != Grobal2.RUNGATECODE)
                {
                    return InternalGatewayPacketParseStatus.InvalidHeader;
                }
                if (header.PackLength == int.MinValue)
                {
                    return InternalGatewayPacketParseStatus.InvalidLength;
                }

                int bodyLength = Math.Abs(header.PackLength);
                int remaining = payload.Length - offset;
                if (bodyLength > remaining - PacketHeader.PacketSize
                    || bodyLength > maximumPacketLength - PacketHeader.PacketSize)
                {
                    return InternalGatewayPacketParseStatus.InvalidLength;
                }
                offset += PacketHeader.PacketSize + bodyLength;
            }

            return offset == payload.Length && offset > 0
                ? InternalGatewayPacketParseStatus.Complete
                : InternalGatewayPacketParseStatus.InvalidLength;
        }
    }
}
