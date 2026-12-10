using ProtoBuf;
using System;
using System.Buffers.Binary;
using System.IO;

namespace SystemModule
{
    [ProtoContract]
    public class RequestServerPacket : Packets
    {
        [ProtoMember(1)]
        public int? PacketLen
        {
            get => (Message?.Length ?? 0) + (Packet?.Length ?? 0) + (CheckKey?.Length ?? 0) + ByteSize;
            private set { }
        }

        [ProtoMember(2)]
        public int QueryId { get; set; }
        /// <summary>
        /// 消息头,需要自行解密
        /// </summary>
        [ProtoMember(3)]
        public byte[] Message { get; set; }
        /// <summary>
        /// 消息封包，需要自行调用解密
        /// </summary>
        [ProtoMember(4)]
        public byte[] Packet { get; set; }
        /// <summary>
        /// 已经解密，无需在解密
        /// </summary>
        [ProtoMember(5)]
        public byte[] CheckKey { get; set; }

        private const int ByteSize = 1 + 4 + 4 + 2 + 2 + 2 + 1;

        public RequestServerPacket()
        {

        }

        public static bool TryRead(ReadOnlySpan<byte> source, out RequestServerPacket packet)
        {
            packet = null;
            if (source.Length < ByteSize || source[0] != (byte)'#')
            {
                return false;
            }

            int offset = 1;
            int packetLength = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(offset, sizeof(int)));
            if (packetLength != source.Length)
            {
                return false;
            }
            offset += sizeof(int);
            int queryId = BinaryPrimitives.ReadInt32LittleEndian(source.Slice(offset, sizeof(int)));
            offset += sizeof(int);

            if (!TryReadField(source, ref offset, out ReadOnlySpan<byte> message)
                || !TryReadField(source, ref offset, out ReadOnlySpan<byte> payload)
                || !TryReadField(source, ref offset, out ReadOnlySpan<byte> encodedCheckKey)
                || offset != source.Length - 1
                || source[offset] != (byte)'!')
            {
                return false;
            }

            packet = new RequestServerPacket
            {
                QueryId = queryId,
                Message = message.IsEmpty ? Array.Empty<byte>() : message.ToArray(),
                Packet = payload.IsEmpty ? Array.Empty<byte>() : payload.ToArray(),
                CheckKey = encodedCheckKey.IsEmpty ? Array.Empty<byte>() : EDcode.DecodeBuff(encodedCheckKey)
            };
            return true;
        }

        public static RequestServerPacket Read(ReadOnlySpan<byte> source)
        {
            if (!TryRead(source, out RequestServerPacket packet))
            {
                throw new ArgumentException("数据库协议包长度或字段边界无效。", nameof(source));
            }
            return packet;
        }

        private static bool TryReadField(
            ReadOnlySpan<byte> source,
            ref int offset,
            out ReadOnlySpan<byte> field)
        {
            if (source.Length - offset < sizeof(ushort))
            {
                field = default;
                return false;
            }

            int length = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(offset, sizeof(ushort)));
            offset += sizeof(ushort);
            if (length > source.Length - offset)
            {
                field = default;
                return false;
            }

            field = source.Slice(offset, length);
            offset += length;
            return true;
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            reader.ReadByte();//#
            PacketLen = reader.ReadInt32();
            QueryId = reader.ReadInt32();
            var msgLen = reader.ReadUInt16();
            if (msgLen > 0)
            {
                Message = reader.ReadBytes(msgLen);
                Message = Message;
            }
            var packLen = reader.ReadUInt16();
            if (packLen > 0)
            {
                Packet = reader.ReadBytes(packLen);
                Packet = Packet;
            }
            else
            {
                Packet = Array.Empty<byte>();
            }
            var checkLen = reader.ReadUInt16();
            if (checkLen > 0)
            {
                CheckKey = reader.ReadBytes(checkLen);
                CheckKey = EDcode.DecodeBuff(CheckKey);
            }
            reader.ReadByte();//!
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write((byte)'#');
            writer.Write(PacketLen.Value);
            writer.Write(QueryId);
            writer.Write((ushort)Message.Length);
            writer.Write(Message, 0, Message.Length);
            writer.Write((ushort)Packet.Length);
            writer.Write(Packet, 0, Packet.Length);
            writer.Write((ushort)CheckKey.Length);
            writer.Write(CheckKey, 0, CheckKey.Length);
            writer.Write((byte)'!');
        }
    }

    [ProtoContract]
    public class LoadHumanRcdResponsePacket
    {
        [ProtoMember(1)]
        public string sChrName { get; set; }
        [ProtoMember(2)]
        public THumDataInfo HumDataInfo { get; set; }
    }
}
