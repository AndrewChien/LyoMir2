using ProtoBuf;
using System;
using System.Buffers.Binary;
using System.IO;

namespace SystemModule
{
    /// <summary>
    /// 客户端消息
    /// </summary>
    public class ClientPacket : Packets
    {
        public int UID;
        public ushort Cmd;
        public ushort X;
        public ushort Y;
        public ushort Direct;
        public int ID1;
        public ushort Cmd1;
        public int ID2;
        public ushort PosX;
        public ushort PosY;
        public ushort Cmd2;
        public ushort IDLo;
        public ushort Magic;
        public ushort IDHi;
        public int UID1;
        public ushort Cmd3;
        public byte b1;
        public byte b2;
        public byte b3;
        public byte b4;
        public int NID;
        public ushort Command;
        public ushort Pos;
        public ushort Dir;
        public ushort WID;
        public double Head;
        public ushort Cmd4;
        public ushort Zero1;
        public double Tail;
        public int Recog;
        public ushort Ident;
        public ushort Param;
        public ushort Tag;
        public ushort Series;

        public const int PackSize = 12;

        public static bool TryRead(ReadOnlySpan<byte> source, out ClientPacket packet)
        {
            if (source.Length < PackSize)
            {
                packet = null;
                return false;
            }

            packet = new ClientPacket
            {
                Recog = BinaryPrimitives.ReadInt32LittleEndian(source),
                Ident = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(4, 2)),
                Param = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(6, 2)),
                Tag = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(8, 2)),
                Series = BinaryPrimitives.ReadUInt16LittleEndian(source.Slice(10, 2))
            };
            packet.ApplyAliases();
            return true;
        }

        public static ClientPacket Read(ReadOnlySpan<byte> source)
        {
            if (!TryRead(source, out ClientPacket packet))
            {
                throw new ArgumentException("客户端协议包长度不足。", nameof(source));
            }
            return packet;
        }

        public void Write(Span<byte> destination)
        {
            if (destination.Length < PackSize)
            {
                throw new ArgumentException("客户端协议目标缓冲区长度不足。", nameof(destination));
            }

            BinaryPrimitives.WriteInt32LittleEndian(destination, Recog);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(4, 2), Ident);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(6, 2), Param);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(8, 2), Tag);
            BinaryPrimitives.WriteUInt16LittleEndian(destination.Slice(10, 2), Series);
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            Recog = reader.ReadInt32();
            Ident = reader.ReadUInt16();
            Param = reader.ReadUInt16();
            Tag = reader.ReadUInt16();
            Series = reader.ReadUInt16();

            ApplyAliases();
        }

        private void ApplyAliases()
        {
            Cmd = Ident;
            Cmd1 = Ident;
            Cmd2 = Ident;
            Cmd3 = Ident;
            Cmd4 = Ident;
            Command = Ident;

            UID = Recog;
            Head = Recog;
            NID = Recog;
            UID1 = Recog;
            PosX = (ushort)Recog;
            ID1 = Recog;

            X = Param;
            IDLo = Param;
            b1 = (byte)Param;
            Pos = Param;
            Zero1 = Param;

            Y = Tag;
            Dir = Tag;
            b3 = (byte)Tag;
            Magic = Tag;

            Direct = Series;
            WID = Series;
            IDHi = Series;
        }

        protected override void WritePacket(BinaryWriter writer)
        {
           writer.Write(Recog);
           writer.Write(Ident);
           writer.Write(Param);
           writer.Write(Tag);
           writer.Write(Series);
        }
    }

    /// <summary>
    /// 服务端消息
    /// </summary>
    [ProtoContract]
    public class ServerMessagePacket
    {
        [ProtoMember(1)] public int Recog { get; set; }
        [ProtoMember(2)] public ushort Ident { get; set; }
        [ProtoMember(3)] public ushort Param { get; set; }
        [ProtoMember(4)] public ushort Tag { get; set; }
        [ProtoMember(5)] public ushort Series { get; set; }

        public ServerMessagePacket()
        {
        }

        public ServerMessagePacket(int ident, int recog, int param, int tag, int series)
        {
            Recog = recog;
            Ident = (ushort)ident;
            Param = (ushort)param;
            Tag = (ushort)tag;
            Series = (ushort)series;
        }
    }

    public class CmdPacket
    {

    }
}
