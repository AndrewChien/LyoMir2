using System;
using System.IO;

namespace SystemModule
{
    public static class PacketBinaryCodec
    {
        public static string ReadFixedPascalString(BinaryReader reader, int totalSize)
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            if (totalSize <= 0)
            {
                return string.Empty;
            }

            var buffer = reader.ReadBytes(totalSize);
            if (buffer.Length == 0)
            {
                return string.Empty;
            }

            var byteCount = (int)buffer[0];
            var maxCount = Math.Max(0, buffer.Length - 1);
            if (byteCount > maxCount)
            {
                byteCount = maxCount;
            }

            return byteCount == 0
                ? string.Empty
                : HUtil32.GetString(buffer, 1, byteCount).TrimEnd('\0');
        }

        public static T ReadPacket<T>(BinaryReader reader) where T : Packets, new()
        {
            if (reader == null)
            {
                throw new ArgumentNullException(nameof(reader));
            }

            var size = GetPacketSize<T>();
            var buffer = reader.ReadBytes(size);
            if (buffer.Length != size)
            {
                throw new EndOfStreamException("读取协议包长度不足: expected=" + size + ", actual=" + buffer.Length);
            }

            var packet = Packets.ToPacket<T>(buffer);
            if (packet == null)
            {
                throw new InvalidDataException("协议包反序列化失败: " + typeof(T).FullName);
            }

            return packet;
        }

        public static int GetPacketSize<T>() where T : Packets, new()
        {
            return new T().GetBuffer().Length;
        }
    }
}
