using System;
using System.Buffers;
using System.Text;
using SystemModule.Common;

namespace SystemModule
{
    public class EDcode
    {
        private const int BUFFERSIZE = 10000;
        private const int BinaryBufferSize = 49_152;
        private const int MaximumProtocolTextBytes = 64 * 1024;
        private const int MaximumPooledProtocolBytes = 128 * 1024;
        private const int MaximumEncodedDefaultPacketBytes = Grobal2.DEFBLOCKSIZE * 2;

        /// <summary>
        /// 解码客户端封包
        /// </summary>
        public static ClientPacket DecodePacket(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return DecodePacket(str.AsSpan());
        }

        /// <summary>
        /// 解码客户端封包
        /// </summary>
        public static ClientPacket DecodePacket(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return DecodePacket(data.AsSpan());
        }

        public static ClientPacket DecodePacket(ReadOnlySpan<byte> data)
        {
            return TryDecodePacket(data, out ClientPacket packet) ? packet : null;
        }

        public static ClientPacket DecodePacket(ReadOnlySpan<char> data)
        {
            return TryDecodePacket(data, out ClientPacket packet) ? packet : null;
        }

        public static bool TryDecodePacket(ReadOnlySpan<byte> data, out ClientPacket packet)
        {
            if (data.Length < Grobal2.DEFBLOCKSIZE)
            {
                packet = null;
                return false;
            }

            Span<byte> decoded = stackalloc byte[ClientPacket.PackSize];
            int written = Misc.DecodeBuf(data.Slice(0, Grobal2.DEFBLOCKSIZE), decoded);
            if (written != ClientPacket.PackSize)
            {
                packet = null;
                return false;
            }
            return ClientPacket.TryRead(decoded, out packet);
        }

        public static bool TryDecodePacket(ReadOnlySpan<char> data, out ClientPacket packet)
        {
            if (data.Length < Grobal2.DEFBLOCKSIZE)
            {
                packet = null;
                return false;
            }

            ReadOnlySpan<char> packetText = data.Slice(0, Grobal2.DEFBLOCKSIZE);
            Encoding encoding = GetProtocolEncoding();
            int byteCount = encoding.GetByteCount(packetText);
            if (byteCount != Grobal2.DEFBLOCKSIZE || byteCount > MaximumEncodedDefaultPacketBytes)
            {
                packet = null;
                return false;
            }

            Span<byte> encoded = stackalloc byte[MaximumEncodedDefaultPacketBytes];
            int written = encoding.GetBytes(packetText, encoded);
            return TryDecodePacket(encoded.Slice(0, written), out packet);
        }

        public static byte[] DecodeBuff(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return DecodeBuff(data.AsSpan());
        }

        public static byte[] DecodeBuff(ReadOnlySpan<byte> data)
        {
            int decodedLength = Misc.GetDecodeLength(data.Length);
            if (decodedLength == 0)
            {
                return Array.Empty<byte>();
            }

            var decoded = new byte[decodedLength];
            Misc.DecodeBuf(data, decoded);
            return decoded;
        }

        /// <summary>
        /// 解密字符串
        /// </summary>
        public static string DeCodeString(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            return DeCodeString(str.AsSpan());
        }

        public static string DeCodeString(ReadOnlySpan<char> str)
        {
            Encoding encoding = GetProtocolEncoding();
            int sourceLength = encoding.GetByteCount(str);
            if (sourceLength > MaximumProtocolTextBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(str));
            }

            byte[] source = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                sourceLength,
                MaximumProtocolTextBytes,
                nameof(str));
            try
            {
                if (!str.IsEmpty)
                {
                    encoding.GetBytes(str, source);
                }
                return DeCodeString(source.AsSpan(0, sourceLength));
            }
            finally
            {
                ReturnProtocolBytes(source, sourceLength);
            }
        }

        public static string DeCodeString(ReadOnlySpan<byte> source)
        {
            if (source.Length > MaximumProtocolTextBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(source));
            }

            var decodedLength = Misc.GetDecodeLength(source.Length);
            var decoded = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                decodedLength,
                MaximumPooledProtocolBytes,
                nameof(source));
            var written = 0;
            try
            {
                written = Misc.DecodeBuf(source, decoded.AsSpan(0, decodedLength));
                return GetProtocolEncoding().GetString(decoded, 0, written);
            }
            finally
            {
                ReturnProtocolBytes(decoded, decodedLength);
            }
        }

        public static byte[] DecodeBuffer(string strSrc)
        {
            if (strSrc == null) throw new ArgumentNullException(nameof(strSrc));
            return DecodeProtocolBuffer(strSrc.AsSpan());
        }

        public static byte[] DecodeBuffer(ReadOnlySpan<char> strSrc)
        {
            return DecodeProtocolBuffer(strSrc);
        }

        public static byte[] DecodeBuffer(string src, int size)
        {
            if (src == null) throw new ArgumentNullException(nameof(src));
            return DecodeProtocolBuffer(src.AsSpan());
        }

        /// <summary>
        /// 加密字符串
        /// </summary>
        /// <returns></returns>
        public static string EncodeString(string str)
        {
            if (str == null) throw new ArgumentNullException(nameof(str));
            var source = RentProtocolBytes(str, out var sourceLength);
            try
            {
                return EncodeToString(source.AsSpan(0, sourceLength));
            }
            finally
            {
                ReturnProtocolBytes(source, sourceLength);
            }
        }

        public static string EncodeBuffer<T>(T obj) where T : Packets, new()
        {
            if (obj == null) throw new ArgumentNullException(nameof(obj));
            var data = obj.GetBuffer();
            var buffSize = data.Length;
            if (buffSize <= 0 || buffSize >= BUFFERSIZE)
            {
                return string.Empty;
            }
            return EncodeToString(data);
        }

        /// <summary>
        /// 加密Byte数组
        /// </summary>
        /// <returns></returns>
        public static byte[] EncodeBuffer(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            return EncodeBuffer(data.AsSpan());
        }

        public static byte[] EncodeBuffer(ReadOnlySpan<byte> data)
        {
            var buffSize = data.Length;
            if (buffSize >= BinaryBufferSize) return Array.Empty<byte>();
            var encodedLength = Misc.GetEncodeLength(buffSize);
            if (encodedLength == 0) return Array.Empty<byte>();
            var encoded = new byte[encodedLength];
            Misc.EncodeBuf(data, encoded);
            return encoded;
        }

        /// <summary>
        /// 加密Byte数组
        /// </summary>
        public static string EncodeBuffer(byte[] data, int bufsize)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            if (bufsize >= BUFFERSIZE) return string.Empty;
            if ((uint)bufsize > (uint)data.Length) throw new ArgumentOutOfRangeException(nameof(bufsize));
            return EncodeToString(data.AsSpan(0, bufsize));
        }

        /// <summary>
        /// 加密消息
        /// </summary>
        /// <returns></returns>
        public static int EncodeMessage(byte[] msgBuf, ref byte[] encBuff)
        {
            if (msgBuf == null) throw new ArgumentNullException(nameof(msgBuf));
            return Misc.EncodeBuf(msgBuf, 12, encBuff);
        }

        /// <summary>
        /// 加密消息
        /// </summary>
        /// <returns></returns>
        public static string EncodeMessage(ClientPacket packet)
        {
            if (packet == null) throw new ArgumentNullException(nameof(packet));
            Span<byte> packetData = stackalloc byte[ClientPacket.PackSize];
            packet.Write(packetData);
            return EncodeToString(packetData);
        }

        private static byte[] DecodeProtocolBuffer(ReadOnlySpan<char> value)
        {
            Encoding encoding = GetProtocolEncoding();
            int sourceLength = encoding.GetByteCount(value);
            if (sourceLength > MaximumProtocolTextBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }

            byte[] source = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                sourceLength,
                MaximumProtocolTextBytes,
                nameof(value));
            try
            {
                if (!value.IsEmpty)
                {
                    encoding.GetBytes(value, source);
                }
                return DecodeBuff(source.AsSpan(0, sourceLength));
            }
            finally
            {
                ReturnProtocolBytes(source, sourceLength);
            }
        }

        private static string EncodeToString(ReadOnlySpan<byte> source)
        {
            var encodedLength = Misc.GetEncodeLength(source.Length);
            if (encodedLength == 0)
            {
                return string.Empty;
            }

            var encoded = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                encodedLength,
                MaximumPooledProtocolBytes,
                nameof(source));
            var written = 0;
            try
            {
                written = Misc.EncodeBuf(source, encoded.AsSpan(0, encodedLength));
                return GetProtocolEncoding().GetString(encoded, 0, written);
            }
            finally
            {
                ReturnProtocolBytes(encoded, encodedLength);
            }
        }

        private static byte[] RentProtocolBytes(string value, out int byteCount)
        {
            var encoding = GetProtocolEncoding();
            byteCount = encoding.GetByteCount(value);
            if (byteCount > MaximumProtocolTextBytes)
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
            var buffer = PooledByteBuffer.Rent(
                ArrayPool<byte>.Shared,
                byteCount,
                MaximumProtocolTextBytes,
                nameof(value));
            try
            {
                if (byteCount > 0)
                {
                    encoding.GetBytes(value, 0, value.Length, buffer, 0);
                }
                return buffer;
            }
            catch
            {
                ReturnProtocolBytes(buffer, byteCount);
                throw;
            }
        }

        private static void ReturnProtocolBytes(byte[] buffer, int usedLength)
        {
            PooledByteBuffer.ClearAndReturn(ArrayPool<byte>.Shared, buffer, usedLength);
        }

        private static Encoding GetProtocolEncoding()
        {
            return LegacyProtocolEncoding.Gb2312;
        }
    }
}
