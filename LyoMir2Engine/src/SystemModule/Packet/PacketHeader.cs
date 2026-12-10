using System;
using System.Buffers.Binary;
using System.IO;

namespace SystemModule.Packages
{
    /// <summary>
    /// 封包消息头
    /// </summary>
    public class PacketHeader : Packets
    {
        public uint PacketCode;
        public int Socket;
        public ushort SocketIdx;
        public ushort Ident;
        public int UserIndex;
        public int PackLength;

        public const int PacketSize = 20;

        public static bool TryRead(ReadOnlySpan<byte> source, out PacketHeader packet)
        {
            if (source.Length < PacketSize)
            {
                packet = null;
                return false;
            }

            packet = new PacketHeader
            {
                PacketCode = BinaryPrimitives.ReadUInt32LittleEndian(source),
                Socket = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(4, 4)),
                SocketIdx = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(8, 2)),
                Ident = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(10, 2)),
                UserIndex = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(12, 4)),
                PackLength = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(16, 4))
            };
            return true;
        }

        public static PacketHeader Read(ReadOnlySpan<byte> source)
        {
            if (!TryRead(source, out PacketHeader packet))
            {
                throw new ArgumentException("网关协议头长度不足。", nameof(source));
            }
            return packet;
        }

        public void Write(Span<byte> destination)
        {
            if (destination.Length < PacketSize)
            {
                throw new ArgumentException("网关协议头目标缓冲区长度不足。", nameof(destination));
            }

            BinaryPrimitives.WriteUInt32LittleEndian(destination, PacketCode);
            BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(4, 4), Socket);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(8, 2), SocketIdx);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(10, 2), Ident);
            BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(12, 4), UserIndex);
            BinaryPrimitives.WriteInt32LittleEndian(destination.Slice(16, 4), PackLength);
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            PacketCode = reader.ReadUInt32();
            Socket = reader.ReadInt32();
            SocketIdx = reader.ReadUInt16();
            Ident = reader.ReadUInt16();
            UserIndex = reader.ReadInt32();
            PackLength = reader.ReadInt32();
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(PacketCode);
            writer.Write(Socket);
            writer.Write(SocketIdx);
            writer.Write(Ident);
            writer.Write(UserIndex);
            writer.Write(PackLength);
        }
    }

    public class ClientOutMessage : Packets
    {
        private PacketHeader MessageHeader;
        private ClientPacket DefaultMessage;

        public PacketHeader Header => MessageHeader;
        public ClientPacket Message => DefaultMessage;

        public ClientOutMessage()
        {
            MessageHeader = new PacketHeader();
            DefaultMessage = new ClientPacket();
        }

        public ClientOutMessage(PacketHeader messageHeader, ClientPacket defaultMessage)
        {
            MessageHeader = messageHeader;
            DefaultMessage = defaultMessage;
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            var totalLength = reader.ReadInt32();
            MessageHeader = PacketBinaryCodec.ReadPacket<PacketHeader>(reader);
            DefaultMessage = null;

            var bodyLength = Math.Max(0, totalLength - PacketHeader.PacketSize);
            if (bodyLength >= ClientPacket.PackSize)
            {
                DefaultMessage = PacketBinaryCodec.ReadPacket<ClientPacket>(reader);
                bodyLength -= ClientPacket.PackSize;
            }

            if (bodyLength > 0)
            {
                reader.ReadBytes(bodyLength);
            }
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            var nLen = MessageHeader.PackLength + 20;
            writer.Write(nLen);
            writer.Write(MessageHeader.GetBuffer());
            writer.Write(DefaultMessage.GetBuffer());
        }
    }
}
