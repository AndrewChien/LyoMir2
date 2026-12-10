using System;
using System.IO;
using SystemModule;

namespace LoginGate
{
    public class AccountPacket : Packets
    {
        private AccountPacktType PacketType;
        private int SocketId;
        private byte[] Buffer;

        public AccountPacktType PacketTypeValue => PacketType;
        public int SocketIdValue => SocketId;
        public byte[] BufferValue => Buffer ?? Array.Empty<byte>();

        public AccountPacket()
        {
            Buffer = Array.Empty<byte>();
        }

        public AccountPacket(AccountPacktType type, int socketId, byte[] buffer)
        {
            PacketType = type;
            SocketId = socketId;
            Buffer = buffer ?? Array.Empty<byte>();
        }

        public AccountPacket(AccountPacktType type, int socketId, string str)
        {
            PacketType = type;
            SocketId = socketId;
            if (!string.IsNullOrEmpty(str))
            {
                Buffer = HUtil32.GetBytes(str);
            }
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            var start = reader.ReadChar();
            if (start != '%')
            {
                throw new InvalidDataException("账号网关包起始标记不正确。");
            }

            PacketType = reader.ReadChar() switch
            {
                'A' => AccountPacktType.Data,
                'O' => AccountPacktType.Open,
                'X' => AccountPacktType.Leave,
                var value => throw new InvalidDataException("未知账号网关包类型: " + value)
            };
            SocketId = reader.ReadInt32();
            Buffer = Array.Empty<byte>();

            var remaining = reader.BaseStream.Length - reader.BaseStream.Position;
            if (remaining <= 0)
            {
                return;
            }

            if (remaining == 1)
            {
                var end = reader.ReadChar();
                if (end != '$')
                {
                    throw new InvalidDataException("账号网关包结束标记不正确。");
                }

                return;
            }

            var separator = reader.ReadChar();
            if (separator != '/')
            {
                throw new InvalidDataException("账号网关包正文分隔符不正确。");
            }

            var bodyLength = (int)(reader.BaseStream.Length - reader.BaseStream.Position - 1);
            if (bodyLength > 0)
            {
                Buffer = reader.ReadBytes(bodyLength);
            }

            var tail = reader.BaseStream.Position < reader.BaseStream.Length ? reader.ReadChar() : '\0';
            if (tail != '$')
            {
                throw new InvalidDataException("账号网关包结束标记不正确。");
            }
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write('%');
            switch (PacketType)
            {
                case AccountPacktType.Data:
                    writer.Write('A');
                    break;
                case AccountPacktType.Open:
                    writer.Write('O');
                    break;
                case AccountPacktType.Leave:
                    writer.Write('X');
                    break;
            }
            writer.Write(SocketId);
            if (Buffer != null && Buffer.Length > 0)
            {
                writer.Write('/');
                writer.Write(Buffer);
            }
            writer.Write('$');
        }
    }

    public enum AccountPacktType : byte
    {
        Data = 0,
        Open = 1,
        Leave = 2
    }
}
