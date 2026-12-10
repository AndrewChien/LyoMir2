using System;
using System.IO;
using SystemModule;

namespace LoginSvr.Packet
{
    internal class LoginPacket : Packets
    {
        public char PacketType;
        public int SocketId;
        public byte[] Body;

        public char StartChar;
        public char EndChar;

        public LoginPacket()
        {
            StartChar = '%';
            EndChar = '$';
            Body = Array.Empty<byte>();
        }

        public LoginPacket(byte[] buffer) : base(buffer)
        {
            ReadPacket(BinaryReader);
        }

        protected override void ReadPacket(BinaryReader reader)
        {
            StartChar = reader.ReadChar();
            PacketType = reader.ReadChar();
            SocketId = reader.ReadInt32();
            Body = Array.Empty<byte>();

            var remaining = reader.BaseStream.Length - reader.BaseStream.Position;
            if (remaining <= 0)
            {
                EndChar = '\0';
                return;
            }

            if (remaining == 1)
            {
                EndChar = reader.ReadChar();
                return;
            }

            var separator = reader.ReadChar();
            if (separator != '/')
            {
                EndChar = separator;
                if (reader.BaseStream.Position < reader.BaseStream.Length)
                {
                    reader.BaseStream.Seek(reader.BaseStream.Length, SeekOrigin.Begin);
                }

                return;
            }

            var bodyLength = (int)(reader.BaseStream.Length - reader.BaseStream.Position - 1);
            if (bodyLength > 0)
            {
                Body = reader.ReadBytes(bodyLength);
            }

            EndChar = reader.BaseStream.Position < reader.BaseStream.Length ? reader.ReadChar() : '\0';
        }

        protected override void WritePacket(BinaryWriter writer)
        {
            writer.Write(StartChar == '\0' ? '%' : StartChar);
            writer.Write(PacketType);
            writer.Write(SocketId);
            if (Body != null && Body.Length > 0)
            {
                writer.Write('/');
                writer.Write(Body);
            }

            writer.Write(EndChar == '\0' ? '$' : EndChar);
        }
    }
}
