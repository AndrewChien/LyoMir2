using System;

namespace SystemModule
{
    public class Misc
    {
        private const byte bySeed = 0xAC;
        private const byte byBase = 0x3C;

        public static string EncodeString(string Str)
        {
            var tempBuf = HUtil32.GetBytes(Str);
            var EncBuf = new byte[GetEncodeLength(Str.Length)];
            var buffLen = EncodeBuf(tempBuf, Str.Length, EncBuf);
            return HUtil32.GetString(EncBuf, 0, buffLen);
        }

        public static string DecodeString(string Str)
        {
            var tempBuf = HUtil32.GetBytes(Str);
            var buffLen = 0;
            var encBuf = DecodeBuf(tempBuf, Str.Length, ref buffLen);
            return HUtil32.GetString(encBuf, 0, buffLen);
        }

        public static int GetEncodeLength(int length)
        {
            if (length < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            var remainder = length % 3;
            return (length / 3 * 4) + (remainder == 0 ? 0 : remainder + 1);
        }

        public static int GetDecodeLength(int length)
        {
            if (length < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(length));
            }

            var result = length / 4 * 3;
            return result + ((length % 4) switch
            {
                2 => 1,
                3 => 2,
                _ => 0
            });
        }

        /// <summary>
        /// 加密Buffer
        /// </summary>
        /// <returns></returns>
        public static int EncodeBuf(byte[] Buf, int Len, byte[] DstBuf, int dstOffset = 0)
        {
            if (Buf == null) throw new ArgumentNullException(nameof(Buf));
            if (DstBuf == null) throw new ArgumentNullException(nameof(DstBuf));
            if ((uint)Len > (uint)Buf.Length) throw new ArgumentOutOfRangeException(nameof(Len));
            if ((uint)dstOffset > (uint)DstBuf.Length) throw new ArgumentOutOfRangeException(nameof(dstOffset));

            var encodedLength = GetEncodeLength(Len);
            if (DstBuf.Length - dstOffset < encodedLength)
            {
                throw new ArgumentException("目标缓冲区空间不足。", nameof(DstBuf));
            }

            return EncodeBuf(Buf.AsSpan(0, Len), DstBuf.AsSpan(dstOffset, encodedLength));
        }

        public static int EncodeBuf(ReadOnlySpan<byte> source, Span<byte> destination)
        {
            var encodedLength = GetEncodeLength(source.Length);
            if (destination.Length < encodedLength)
            {
                throw new ArgumentException("目标缓冲区空间不足。", nameof(destination));
            }

            var no = 2;
            byte remainder = 0;
            var dstPos = 0;
            for (var i = 0; i < source.Length; i++)
            {
                var c = (byte)(source[i] ^ bySeed);
                if (no == 6)
                {
                    destination[dstPos++] = (byte)((c & 0x3F) + byBase);
                    remainder = (byte)(remainder | ((c >> 2) & 0x30));
                    destination[dstPos++] = (byte)(remainder + byBase);
                    remainder = 0;
                }
                else
                {
                    var temp = (byte)(c >> 2);
                    destination[dstPos++] = (byte)(((temp & 0x3C) | (c & 0x3)) + byBase);
                    remainder = (byte)((remainder << 2) | (temp & 0x3));
                }
                no = no % 6 + 2;
            }
            if (no != 2)
            {
                destination[dstPos++] = (byte)(remainder + byBase);
            }
            return dstPos;
        }

        public static byte[] DecodeBuf(byte[] Buf, int Len, ref int decodeLen)
        {
            if (Buf == null) throw new ArgumentNullException(nameof(Buf));
            if ((uint)Len > (uint)Buf.Length) throw new ArgumentOutOfRangeException(nameof(Len));

            decodeLen = GetDecodeLength(Len);
            if (decodeLen == 0)
            {
                return Array.Empty<byte>();
            }

            var destination = new byte[decodeLen];
            DecodeBuf(Buf.AsSpan(0, Len), destination);
            return destination;
        }

        public static int DecodeBuf(ReadOnlySpan<byte> source, Span<byte> destination)
        {
            var decodeLength = GetDecodeLength(source.Length);
            if (destination.Length < decodeLength)
            {
                throw new ArgumentException("目标缓冲区空间不足。", nameof(destination));
            }

            byte temp;
            byte remainder;
            byte c;
            var cycles = source.Length / 4;
            var bytesLeft = source.Length % 4;
            var dstPos = 0;
            for (var i = 0; i < cycles; i++)
            {
                var cycleOffset = i * 4;
                remainder = (byte)(source[cycleOffset + 3] - byBase);
                temp = (byte)(source[cycleOffset] - byBase);
                c = (byte)(((temp << 2) & 0xF0) | (remainder & 0x0C) | (temp & 0x3));
                destination[dstPos++] = (byte)(c ^ bySeed);
                temp = (byte)(source[cycleOffset + 1] - byBase);
                c = (byte)(((temp << 2) & 0xF0) | ((remainder << 2) & 0x0C) | (temp & 0x3));
                destination[dstPos++] = (byte)(c ^ bySeed);
                temp = (byte)(source[cycleOffset + 2] - byBase);
                c = (byte)(temp | ((remainder << 2) & 0xC0));
                destination[dstPos++] = (byte)(c ^ bySeed);
            }
            if (bytesLeft == 2)
            {
                remainder = (byte)(source[^1] - byBase);
                temp = (byte)(source[^2] - byBase);
                c = (byte)(((temp << 2) & 0xF0) | ((remainder << 2) & 0x0C) | (temp & 0x3));
                destination[dstPos++] = (byte)(c ^ bySeed);
            }
            else if (bytesLeft == 3)
            {
                remainder = (byte)(source[^1] - byBase);
                temp = (byte)(source[^3] - byBase);
                c = (byte)(((temp << 2) & 0xF0) | (remainder & 0x0C) | (temp & 0x3));
                destination[dstPos++] = (byte)(c ^ bySeed);
                temp = (byte)(source[^2] - byBase);
                c = (byte)(((temp << 2) & 0xF0) | ((remainder << 2) & 0x0C) | (temp & 0x3));
                destination[dstPos++] = (byte)(c ^ bySeed);
            }
            return dstPos;
        }
    }
}